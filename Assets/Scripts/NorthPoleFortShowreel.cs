using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// A staged outpost at an actual level clearing. Only demonstration actors advance.
internal sealed class NorthPoleFortShowreel
{
    const int FullHealth = 100;
    enum BuildJob { Igloo, Cannon, Walls, House, Workshop }
    static readonly BuildJob[] BuildOrder =
    {
        BuildJob.Igloo, BuildJob.Cannon, BuildJob.Walls,
        BuildJob.Igloo, BuildJob.Cannon,
        BuildJob.Igloo, BuildJob.Cannon,
        BuildJob.Igloo, BuildJob.Cannon,
        BuildJob.House, BuildJob.Workshop
    };

    // This single-actor demonstration stages one pass per extra barrel. Live crews upgrade independently.
    static int JobCount => BuildOrder.Length + 4 * (FortCannon.MaxLevel - 1);
    bool Upgrading => job >= BuildOrder.Length;
    int UpgradeIndex => (job - BuildOrder.Length) % 4;

    sealed class Attacker
    {
        public Transform Body, Carrot;
        public float ShotTime, NoseRestore, StopDistance, WalkTime;
        public int Health = FullHealth;
        public float Radius, Height;
    }

    sealed class Cannon
    {
        public FortCannon Gun;
        public float Cooldown;
    }

    sealed class Shell
    {
        public Transform Body;
        public Attacker Target;
    }

    readonly Transform stage;
    readonly SantaPlayer santa;
    readonly NorthPoleBaseKit kit;
    readonly GameObject snowmanPrefab;
    readonly Dictionary<Renderer,bool> hidden = new Dictionary<Renderer,bool>();
    readonly List<GameObject> igloos = new List<GameObject>();
    readonly List<Cannon> cannons = new List<Cannon>();
    readonly List<Attacker> attackers = new List<Attacker>();
    readonly List<SnowmanNose> carrots = new List<SnowmanNose>();
    readonly List<Shell> shells = new List<Shell>();
    readonly RaycastHit[] rayHits = new RaycastHit[64];
    readonly Collider santaTarget;
    readonly Transform santaVisual;
    static readonly float[] AttackLanes = { 135, 45, 225, 315 };
    const float AttackerGap=.16f;
    FortBaseSite site;
    ConstructionReveal reveal;
    float clock, spawnDelay, recoil, santaProtection;
    int santaHealth = FullHealth;
    int job, wave;
    bool presenting;
    public string Status { get; private set; }

    public NorthPoleFortShowreel(Transform stage, SantaPlayer santa,
        Transform santaVisual)
    {
        this.stage = stage;
        this.santa = santa;
        this.santaVisual = santaVisual;
        kit = Resources.Load<NorthPoleBaseKit>("NorthPoleBaseKit");
        snowmanPrefab = Resources.Load<GameObject>("Enemies/TexturedSnowman");
        var capsule = stage.gameObject.AddComponent<CapsuleCollider>();
        capsule.center = Vector3.up * 1.2f;
        capsule.height = 2.4f;
        capsule.radius = .52f;
        santaTarget = capsule;
        santaTarget.enabled = false;
    }

    void HideRenderers(Component root)
    {
        if (root == null) return;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (hidden.ContainsKey(renderer)) continue;
            hidden.Add(renderer, renderer.forceRenderingOff);
            renderer.forceRenderingOff = true;
        }
    }

    void BeginPresentation()
    {
        if (presenting) return;
        presenting = true;
        stage.gameObject.SetActive(true);
        HideRenderers(santa);
        HideRenderers(DarkElfIndustry.Instance);
        foreach (var structure in Object.FindObjectsByType<DarkElfStructure>()) HideRenderers(structure);
        foreach (var enemy in Object.FindObjectsByType<SnowmanEnemy>()) HideRenderers(enemy);
        foreach (var target in Object.FindObjectsByType<SnowmanTarget>()) HideRenderers(target);
        HideRenderers(TopHatSnowmanSpawns.Instance);
        HideRenderers(BaseBuildingGame.Instance);
        // Live bases no longer clear this demonstration plot at startup.
        foreach(var tree in HarvestableTree.Trees)
            if(tree!=null&&tree.ReservesGround(stage.position,BaseBuildingGame.FootprintRadius + 2))HideRenderers(tree);
        // Pending projectiles from the paused game should not hang in the shot.
        foreach (var projectile in Object.FindObjectsByType<SnowmanNose>()) HideRenderers(projectile);
        foreach (var projectile in Object.FindObjectsByType<SnowRocket>()) HideRenderers(projectile);
    }

    void ResetFort()
    {
        if (site != null)
        {
            site.gameObject.SetActive(false);
            Object.Destroy(site.gameObject);
        }
        var root = new GameObject("Igloo base demonstration");
        root.transform.SetParent(stage, false);
        site = root.AddComponent<FortBaseSite>();
        site.kit = kit;
        site.enabled = false;
        igloos.Clear(); cannons.Clear(); attackers.Clear(); carrots.Clear(); shells.Clear();
        reveal = null;
        clock = 0; job = 0; wave = 4; spawnDelay = 1.4f; recoil = 0;
        santaHealth = FullHealth; santaProtection = 0;
        santaVisual.localRotation = Quaternion.identity;
        Status = "Empty clearing";
    }

    public void PreparePortrait()
    {
        BeginPresentation();
        ResetFort();
        for (int i = 0; i < JobCount; i++)
        {
            BeginJob();
            FinishJob();
        }
    }

    public void Restart()
    {
        BeginPresentation();
        ResetFort();
        santaTarget.enabled = true;
    }

    public void Hide()
    {
        foreach (var pair in hidden)
            if (pair.Key != null) pair.Key.forceRenderingOff = pair.Value;
        hidden.Clear();
        presenting = false;
        if (santaTarget != null) santaTarget.enabled = false;
        if (stage != null) stage.gameObject.SetActive(false);
    }

    float JobSeconds => Upgrading ? .7f : BuildOrder[job] switch
    {
        BuildJob.Walls => 4,
        BuildJob.Cannon => 2.5f,
        _ => 3
    };

    void BeginJob()
    {
        GameObject model;
        if (Upgrading)
        {
            var gun = cannons[UpgradeIndex].Gun;
            model = gun.BeginUpgrade();
            Status = $"Roof {UpgradeIndex + 1}   /   Adding barrel {gun.Level + 1}";
        }
        else if (BuildOrder[job] == BuildJob.Walls)
        {
            model = site.CreateWalls();
            Status = "Building fort walls";
        }
        else if (BuildOrder[job] == BuildJob.House || BuildOrder[job] == BuildJob.Workshop)
        {
            bool workshop = BuildOrder[job] == BuildJob.Workshop;
            model = site.CreateInterior(workshop);
            Status = workshop ? "Building Santa's Workshop" : "Building Gingerbread House";
        }
        else if (BuildOrder[job] == BuildJob.Igloo)
        {
            int index = igloos.Count;
            model = site.CreateIgloo(index, index > 0);
            igloos.Add(model);
            Status = $"Building igloo {igloos.Count} / 4";
        }
        else
        {
            model = site.CreateCannon(igloos[cannons.Count]);
            Status = $"Installing roof cannon {cannons.Count + 1} / 4";
        }
        reveal = model.AddComponent<ConstructionReveal>();
        reveal.Begin(!Upgrading && BuildOrder[job] is BuildJob.Walls or BuildJob.House or BuildJob.Workshop);
    }

    void FinishJob()
    {
        reveal.Reveal(1);
        if (Upgrading) cannons[UpgradeIndex].Gun.FinishUpgrade();
        else if (BuildOrder[job] == BuildJob.Cannon)
            cannons.Add(new Cannon { Gun = reveal.GetComponent<FortCannon>() });
        reveal = null;
        clock = 0;
        job++;
        if (job == JobCount) Status = "Fully upgraded   /   4 cannons, 16 barrels";
    }

    public void Advance(float seconds)
    {
        float dt = Mathf.Clamp(seconds, 0, .1f);
        if (job < JobCount)
        {
            clock += dt;
            if (reveal == null && clock >= (job == 0 ? 1 : .2f))
            {
                BeginJob();
                clock = 0;
            }
            else if (reveal != null)
            {
                reveal.Reveal(clock / JobSeconds);
                if (reveal.Complete)
                {
                    FinishJob();
                    Physics.SyncTransforms();
                }
            }
        }

        recoil = Mathf.Max(0, recoil - dt);
        santaProtection = Mathf.Max(0, santaProtection - dt);
        if (santaHealth == 0 && santaProtection == 0) santaHealth = FullHealth;
        for (int i = carrots.Count - 1; i >= 0; i--)
        {
            if (carrots[i] == null) carrots.RemoveAt(i);
            else carrots[i].AdvanceFlight(dt);
        }
        santaVisual.localRotation = Quaternion.Euler(-8 * Mathf.Sin(Mathf.PI * recoil / .32f), 0, 0);

        spawnDelay -= dt;
        if (spawnDelay <= 0 && attackers.Count < 10 && snowmanPrefab != null)
        {
            spawnDelay = Spawn()?1.5f:.2f;
        }
        foreach (var attacker in attackers) AdvanceAttacker(attacker, dt);
        foreach (var cannon in cannons) AdvanceCannon(cannon, dt);
        for (int i = shells.Count - 1; i >= 0; i--) AdvanceShell(i, dt);
    }

    bool Spawn()
    {
        // Do not create another actor inside an occupied entrance to the demonstration.
        var source=snowmanPrefab.GetComponent<CharacterController>();
        float radius=Mathf.Max(.8f,source!=null?source.radius*snowmanPrefab.transform.localScale.x:.8f);
        float height=Mathf.Max(radius*2,source!=null?source.height*snowmanPrefab.transform.localScale.y:2.24f);
        var attacker=new Attacker { Radius=radius,Height=height,ShotTime=.7f };
        Vector3 position=default,radial=default;bool found=false;
        for(int attempt=0;attempt<12;attempt++)
        {
            int slot=(wave+attempt)%12;
            float angle=AttackLanes[slot%4]+(slot/4-1)*12;
            radial=Quaternion.Euler(0,angle,0)*Vector3.forward;
            position=stage.position+radial*(BaseBuildingGame.FootprintRadius + 1.5f);
            // Only the gate lane leads into the courtyard once the walls rise.
            attacker.StopDistance = angle == 135 ? 8.5f : FortBaseSite.Radius + 1.7f;
            if(!CanOccupy(attacker,position))continue;
            found=true;wave=slot+1;break;
        }
        if(!found)return false;
        var actor=Object.Instantiate(snowmanPrefab,position,Quaternion.LookRotation(-radial),site.transform);
        // Movement is explicitly advanced on unscaled time. Query only this set's solids,
        // so hidden, paused live-level actors cannot obstruct or be pushed by the preview.
        foreach(var collider in actor.GetComponentsInChildren<Collider>())collider.enabled=false;
        foreach(var input in actor.GetComponentsInChildren<SnowmanPlayer>())input.enabled=false;
        attacker.Body=actor.transform;
        foreach(var part in actor.GetComponentsInChildren<Transform>(true))
            if(part.name=="Carrot nose"){attacker.Carrot=part;break;}
        attackers.Add(attacker);return true;
    }
    bool CanOccupy(Attacker actor,Vector3 point)
    {
        foreach(var other in attackers)
        {
            if(other==actor||other.Health<=0||other.Body==null)continue;
            float clearance=actor.Radius+other.Radius+AttackerGap;
            if(Vector3.ProjectOnPlane(point-other.Body.position,Vector3.up).sqrMagnitude<clearance*clearance)return false;
        }
        foreach(var solid in Physics.OverlapCapsule(point+Vector3.up*actor.Radius,
            point+Vector3.up*(actor.Height-actor.Radius),actor.Radius,~0,QueryTriggerInteraction.Ignore))
        {
            if(!solid.transform.IsChildOf(site.transform))continue;
            bool character=false;
            foreach(var other in attackers)if(other.Body!=null&&solid.transform.IsChildOf(other.Body)){character=true;break;}
            if(!character)return false;
        }
        return true;
    }
    void MoveAttacker(Attacker actor,Vector3 direction,float distance)
    {
        // Small, collision-checked steps prevent tunnelling even at the maximum preview dt.
        while(distance>.0001f)
        {
            float step=Mathf.Min(.06f,distance);distance-=step;
            Vector3 next=actor.Body.position+direction*step;
            if(CanOccupy(actor,next)){actor.Body.position=next;continue;}
            Vector3 tangent=Vector3.Cross(Vector3.up,direction);
            bool moved=false;
            for(int side=0;side<2;side++)
            {
                next=actor.Body.position+(direction*.25f+tangent*(side==0?1:-1)).normalized*step;
                if(!CanOccupy(actor,next))continue;
                actor.Body.position=next;moved=true;break;
            }
            if(!moved)break;
        }
    }

    bool Blocked(Vector3 from, Vector3 to, Transform ignore)
    {
        var offset = to - from;
        int count = Physics.RaycastNonAlloc(from, offset.normalized, rayHits, offset.magnitude, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = rayHits[i].transform;
            if (hit != null && hit.IsChildOf(site.transform) && (ignore == null || !hit.IsChildOf(ignore))) return true;
        }
        return false;
    }

    void AdvanceAttacker(Attacker attacker, float dt)
    {
        var towards = stage.position - attacker.Body.position;
        float stop = attacker.StopDistance;
        if (towards.magnitude > stop + .02f)
        {
            attacker.WalkTime += dt;
            MoveAttacker(attacker,towards.normalized,Mathf.Min(2.1f*dt,towards.magnitude-stop));
            attacker.Body.rotation = Quaternion.LookRotation(towards) * Quaternion.Euler(0,0,Mathf.Sin(attacker.WalkTime * 14) * 4);
        }
        else attacker.Body.rotation = Quaternion.LookRotation(towards);

        var carrot = attacker.Carrot;
        if (carrot == null) return;
        if (!carrot.gameObject.activeSelf && (attacker.NoseRestore -= dt) <= 0)
            carrot.gameObject.SetActive(true);
        attacker.ShotTime -= dt;
        if (attacker.ShotTime > 0 || !carrot.gameObject.activeSelf) return;
        Vector3 target = stage.position + Vector3.up * 1.2f;
        Vector3 delta = target - carrot.position;
        if (delta.sqrMagnitude > 100 || Blocked(carrot.position, target, null)) return;
        var shot = SnowmanEnemy.CreateCarrotShot(carrot, delta.normalized);
        shot.transform.SetParent(site.transform, true);
        shot.LaunchForShowreel(delta, santaTarget, false, HitSanta);
        carrots.Add(shot);
        carrot.gameObject.SetActive(false);
        attacker.NoseRestore = .65f;
        attacker.ShotTime = 2.8f;
    }

    void HitSanta()
    {
        if (santaProtection > 0) return;
        santaHealth = Mathf.Max(0, santaHealth - 2);
        santaProtection = santaHealth == 0 ? 3 : 1;
        recoil = .32f;
    }

    public void DrawHealthBars(Camera camera)
    {
        DrawHealthBar(camera, stage.position + Vector3.up * 2.8f, santaHealth, 68,
            new Color(.2f, .85f, .3f));
        foreach (var attacker in attackers)
            DrawHealthBar(camera, attacker.Body.position + Vector3.up * 2.8f, attacker.Health, 56,
                SnowmanTarget.HealthBarColor((float)attacker.Health / FullHealth));
    }

    static void DrawHealthBar(Camera camera, Vector3 anchor, int health, float width, Color colour)
    {
        Vector3 point = NorthPoleGui.WorldToScreenPoint(camera, anchor);
        float y = NorthPoleGui.Height - point.y;
        if (point.z <= 0 || y < NorthPoleShowreels.ToolbarHeight || y > NorthPoleGui.Height - 9 ||
            point.x < width * .5f || point.x > NorthPoleGui.Width - width * .5f) return;

        var rect = new Rect(point.x - width * .5f, y, width, 9);
        var previous = GUI.color;
        GUI.color = new Color(.08f, .1f, .14f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = colour;
        GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (width - 2) * Mathf.Clamp01((float)health / FullHealth), 7),
            Texture2D.whiteTexture);
        GUI.color = previous;
    }

    void AdvanceCannon(Cannon cannon, float dt)
    {
        cannon.Gun.AnimateVolley(dt);
        cannon.Cooldown -= dt;
        Attacker best = null;
        float range = 22 * 22;
        Vector3 aim = default;
        foreach (var attacker in attackers)
        {
            Vector3 spot = attacker.Body.position + Vector3.up * 1.1f;
            float distance = (spot - cannon.Gun.transform.position).sqrMagnitude;
            if (distance >= range || Blocked(cannon.Gun.muzzle.position, spot, cannon.Gun.transform.parent)) continue;
            best = attacker;
            range = distance;
            aim = spot;
        }
        if (best == null || !cannon.Gun.AimAt(aim,dt) || cannon.Cooldown > 0) return;
        for (int i = 0; i < cannon.Gun.Level; i++)
        {
            var origin = cannon.Gun.Origin(i);
            var shot = cannon.Gun.CreateShot(origin).transform;
            shot.SetParent(site.transform, true);
            shells.Add(new Shell { Body = shot, Target = best });
        }
        cannon.Cooldown = FortCannon.CycleSeconds;
    }

    void AdvanceShell(int index, float dt)
    {
        var shell = shells[index];
        if (shell.Target.Health > 0)
        {
            Vector3 aim = shell.Target.Body.position + Vector3.up * 1.1f;
            shell.Body.position = Vector3.MoveTowards(shell.Body.position, aim, 22 * dt);
            if ((shell.Body.position - aim).sqrMagnitude > .01f) return;
            shell.Target.Health -= 40;
            if (shell.Target.Health <= 0)
            {
                attackers.Remove(shell.Target);
                Object.Destroy(shell.Target.Body.gameObject);
            }
        }
        Object.Destroy(shell.Body.gameObject);
        shells.RemoveAt(index);
    }
}
