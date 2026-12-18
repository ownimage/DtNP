using System.Collections.Generic;
using UnityEngine;

public sealed partial class FortBaseSite
{
    sealed class CannonJob
    {
        public int Index;
        public ElfBuilder Worker;
        public ConstructionReveal Reveal;
        public float Seconds;
    }
    readonly List<CannonJob> cannonJobs = new();
    const float CannonStepSeconds = 6;
    Vector3 CannonStation(int index)
    {
        var point=igloos[index].transform.position;
        return point+(transform.position-point).normalized*3.8f;
    }
    CannonJob JobFor(int index) => cannonJobs.Find(job=>job.Index==index);
    bool HasCannonJob(ElfBuilder worker) => cannonJobs.Exists(job=>job.Worker==worker);
    int CannonTarget(int index) => Mathf.Max(1,plannedLevels[index]);
    void AssignCannon(CannonJob job, ElfBuilder worker)
    {
        job.Worker=worker;
        worker.GoTo(CannonStation(job.Index),igloos[job.Index].transform.position);
    }
    void BeginCannonStep(CannonJob job)
    {
        var gun=cannons[job.Index];
        var model=gun==null ? CreateCannon(igloos[job.Index]) : gun.BeginUpgrade();
        if(model==null)return;
        model.name=$"Igloo {job.Index+1} cannon L{CannonLevel(job.Index)+1}";
        job.Reveal=model.AddComponent<ConstructionReveal>();
        job.Reveal.Begin();
        job.Seconds=0;
    }
    void AdvanceCannons(float dt)
    {
        // Fill interrupted jobs first, preserving their construction progress.
        foreach(var job in cannonJobs)
        {
            if(job.Worker!=null)continue;
            ElfBuilder nearest=null;float best=float.PositiveInfinity;
            foreach(var worker in crew)
            {
                if(HasCannonJob(worker) || (sharedBusy && sentToStation.Contains(worker)))continue;
                float d=(worker.transform.position-CannonStation(job.Index)).sqrMagnitude;
                if(d<best){best=d;nearest=worker;}
            }
            if(nearest!=null)AssignCannon(job,nearest);
        }
        // Each free builder takes a different nearby cannon, rather than joining a crew on one barrel.
        foreach(var worker in crew)
        {
            if(HasCannonJob(worker) || (sharedBusy && sentToStation.Contains(worker)))continue;
            int index=-1;float best=float.PositiveInfinity;
            for(int i=0;i<Mathf.Min(IglooCount,PlannedCannons);i++)
            {
                if(CannonLevel(i)>=CannonTarget(i)||JobFor(i)!=null)continue;
                float d=(worker.transform.position-CannonStation(i)).sqrMagnitude;
                if(d<best){best=d;index=i;}
            }
            if(index<0)continue;
            var job=new CannonJob{Index=index};cannonJobs.Add(job);AssignCannon(job,worker);
        }
        cannonWorkingCount=0;float progress=0;
        for(int i=cannonJobs.Count-1;i>=0;i--)
        {
            var job=cannonJobs[i];var worker=job.Worker;
            if(job.Reveal==null && worker!=null)BeginCannonStep(job);
            if(worker!=null && worker.OnSite && worker.Arrived && job.Reveal!=null)
            {
                worker.SetWorking(true);cannonWorkingCount++;
                job.Seconds+=dt;
                job.Reveal.Reveal(Mathf.Clamp01(job.Seconds/CannonStepSeconds));
                if(job.Seconds>=CannonStepSeconds)
                {
                    if(cannons[job.Index]==null)
                    {
                        cannons[job.Index]=job.Reveal.GetComponent<FortCannon>();
                        cannons[job.Index].Activate();CannonCount++;
                    }
                    else cannons[job.Index].FinishUpgrade();
                    job.Reveal=null;job.Seconds=0;
                    // Keep the same station and worker through every level up to the current target.
                    bool complete=CannonLevel(job.Index)>=CannonTarget(job.Index);
                    if(complete){cannonJobs.RemoveAt(i);worker.SetWorking(false);}
                    if(worker.RequestedRole!=HelperRole.Builder)ReleaseWorker(worker);
                    else if(!complete)BeginCannonStep(job);
                }
            }
            progress+=job.Seconds/CannonStepSeconds;
        }
        cannonProgress=cannonJobs.Count==0 ? 1 : Mathf.Clamp01(progress/cannonJobs.Count);
    }
}
