using UnityEngine;

public sealed partial class FortBaseSite
{
    string sharedJobName;
    int sharedWorkingCount, cannonWorkingCount;
    float cannonProgress;

    void TickConstruction(float dt)
    {
        // Existing structural crews keep their assignments; other builders may take roof work.
        AdvanceCannons(dt);
        if (sharedBusy) AdvanceJob(dt);
        if (!sharedBusy && HasAvailableBuilder()) ScheduleStructuralWork();

        if (!Busy && PlanComplete())
        {
            automatic = false;
            while (crew.Count > 0) ReleaseWorker(crew[crew.Count - 1]);
            JobName = "Build plan complete";
            WorkingCount = 0;
            Progress = 1;
            return;
        }
        RefreshBuildStatus();
    }

    void ScheduleStructuralWork()
    {
        if (IglooCount == 0 && PlannedIgloos > 0) { BuildIgloo(); return; }
        if (PlannedWalls && !HasWalls) { BuildWalls(); return; }
        if (IglooCount < PlannedIgloos) { BuildIgloo(); return; }
        if (PlannedHouse && !HasHouse) { BuildInterior(false); return; }
        if (PlannedWorkshop && !HasWorkshop) BuildInterior(true);
    }

    void RefreshBuildStatus()
    {
        WorkingCount = sharedWorkingCount + cannonWorkingCount;
        float structuralProgress = sharedBusy ? Mathf.Clamp01(workSeconds / requiredSeconds) : 0;
        int jobs = cannonJobs.Count + (sharedBusy ? 1 : 0);
        Progress = jobs == 0 ? 0 : (structuralProgress + cannonProgress * cannonJobs.Count) / jobs;
        JobName = sharedBusy
            ? sharedJobName + (cannonJobs.Count > 0 ? $" + {cannonJobs.Count} cannon jobs" : "")
            : cannonJobs.Count > 0 ? $"Upgrading {cannonJobs.Count} cannons independently" : "Waiting for a builder";
    }
}
