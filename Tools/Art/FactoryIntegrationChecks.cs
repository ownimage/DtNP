// Copy to the isolated verification project's Assets/Editor; not a game dependency.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad] public static class FactoryIntegrationChecks
{
    const string Active="FactoryChecksActive",SceneIndex="FactoryChecksScene";
    static SnowmanEnemyGame game;static DarkElfIndustry elf;static TopHatSnowmanSpawns portals;
    static bool setup,done;static int steps,moved;static double start;
    static readonly string[] Scenes={"SantaExploration","NorthPoleBaseBuilding"};
    static FactoryIntegrationChecks(){EditorApplication.update+=Update;}
    public static void Run(){SessionState.SetBool(Active,true);SessionState.SetInt(SceneIndex,0);Next();}
    public static void BuildAndRun(){SnowmanFactoryImport.Build();Run();}
    static void Next(){setup=false;done=false;steps=moved=0;start=EditorApplication.timeSinceStartup;EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[SessionState.GetInt(SceneIndex,0)]+".unity");EditorApplication.EnterPlaymode();}
    static void Check(bool ok,string label){if(!ok)throw new Exception("FACTORY_CHECK_FAILED: "+label);Debug.Log("FACTORY_CHECK_PASS: "+label);}
    static void Move(GameObject o,Vector3 p){var c=o.GetComponent<CharacterController>();if(c!=null)c.enabled=false;o.transform.position=SnowmanEnemyGame.Ground(p)+Vector3.up*.08f;if(c!=null)c.enabled=true;Physics.SyncTransforms();}
    static void Set(object o,string p,object value)=>o.GetType().GetProperty(p).SetValue(o,value);
    static void RunPress(float dt)=>typeof(DarkElfIndustry).GetMethod("RunPress",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(elf,new object[]{dt});
    static Transform Find(Transform root,string name)=>root.GetComponentsInChildren<Transform>(true).First(t=>t.name==name);
    static void Update()
    {
        if(!SessionState.GetBool(Active,false))return;
        try
        {
            if(done&&!EditorApplication.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                int index=SessionState.GetInt(SceneIndex,0)+1;
                if(index<Scenes.Length){SessionState.SetInt(SceneIndex,index);Next();}
                else{SessionState.SetBool(Active,false);Debug.Log("FACTORY_INTEGRATION_ALL_OK");EditorApplication.Exit(0);}return;
            }
            if(!EditorApplication.isPlaying||EditorApplication.isPaused||Time.timeSinceLevelLoad<1)return;
            if(!setup)
            {
                game=SnowmanEnemyGame.Instance;elf=DarkElfIndustry.Instance;portals=TopHatSnowmanSpawns.Instance;
                Check(game!=null&&elf!=null&&portals!=null,"both producers initialized "+SceneManager.GetActiveScene().name);
                Check(game.AliveCount==0&&portals.AliveCount==0,"empty startup");
                elf.enabled=false;portals.enabled=false;game.MoveSpeed=0;game.TreeRegrowthSeconds=300;
                Move(game.Player.gameObject,new Vector3(0,0,-70));
                portals.PointCount=0;portals.PointCount=3; // Start timing at the explicit test boundary.
                portals.Tick(19);Check(portals.AliveCount==0,"portals wait full interval");portals.Tick(1);
                Check(portals.AliveCount==3,"three delayed portal outputs");
                foreach(var e in portals.GetComponentsInChildren<SnowmanEnemy>()){Check(e.GetComponent<TopHatAttack>()==null&&e.GetComponent<SnowmanPlayer>()!=null&&!e.GetComponent<SnowmanPlayer>().enabled&&e.Slot==-1,"portal carrot type, no input, independent slot");e.enabled=false;}
                var carrot=portals.GetComponentsInChildren<SnowmanEnemy>()[0];Move(carrot.gameObject,new Vector3(0,0,28));Move(game.Player.gameObject,new Vector3(0,0,22));
                typeof(SnowmanEnemy).GetField("nextShot",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(carrot,0f);
                Check(carrot.TryFire()&&carrot.ShotsFired==1,"portal snowman fires actual carrot projectile");
                Move(game.Player.gameObject,new Vector3(0,0,-70));
                game.EnemiesPaused=true;portals.Tick(100);Check(portals.AliveCount==3,"portal pause");game.EnemiesPaused=false;
                var victim=portals.GetComponentsInChildren<SnowmanEnemy>()[1];var health=victim.GetComponent<SnowmanTarget>();Check(health!=null,"portal snowman has health and health-bar component");
                for(int hit=0;hit<3;hit++)
                {
                    var shot=GameObject.CreatePrimitive(PrimitiveType.Sphere);UnityEngine.Object.DestroyImmediate(shot.GetComponent<Collider>());
                    var rocket=shot.AddComponent<SnowRocket>();typeof(SnowRocket).GetMethod("Explode",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rocket,new object[]{victim.transform.position+Vector3.up});
                    float remaining=(float)typeof(SnowmanTarget).GetField("health",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(health);
                    Check(Mathf.Abs(remaining-Mathf.Max(0,100-(hit+1)*40))<.01f,"actual bazooka impact damages portal snowman hit "+(hit+1));
                }
                Check((bool)typeof(SnowmanTarget).GetField("dead",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(health),"three bazooka hits defeat portal snowman");
                Check(NorthPoleGui.ScaleFor(1920,1080)==1&&NorthPoleGui.ScaleFor(3840,2160)==2,"1080p reference and 4K double-size overlays");
                Check(NorthPoleGui.ScaleFor(2560,1080)==1&&NorthPoleGui.ScaleFor(1280,720)>0,"ultrawide and small display scaling");
                game.gameObject.AddComponent<GuiScaleChecks>();

                portals.PopulationLimit=0;Check(portals.AliveCount==0,"portal cap removes only portal outputs");portals.PointCount=0;
                setup=true;
            }
            if(done)return;
            for(int k=0;k<200&&elf.SnowmenMade<3;k++)
            {
                int beforeCoal=elf.Coal,beforeMade=elf.SnowmenMade;
                elf.Tick(.05f);Physics.SyncTransforms();steps++;
                var machine=elf.Press!=null?elf.Press.GetComponentInChildren<SnowmanFactoryMachine>():null;if(machine!=null)machine.Tick(.05f);
                if(elf.SnowmenMade>moved)
                {
                    Check(beforeCoal>=2&&(elf.Coal-beforeCoal==-2||elf.Coal-beforeCoal==3),"each live output burns two coal (allow same-tick mining)");
                    var born=game.GetComponentsInChildren<SnowmanEnemy>().First(e=>e.FactoryExiting);
                    Check(Vector3.Distance(Vector3.ProjectOnPlane(born.transform.position-elf.Press.transform.position,Vector3.up),Vector3.zero)<.01f&&!born.CanFire(),"actual paid enemy starts inside without targeting");
                    var ram=Find(machine.transform,"Press_Ram");float rest=ram.localPosition.y;
                    machine.Tick(.75f);float raised=ram.localPosition.y;machine.Tick(.7f);Check(raised>rest+.3f&&ram.localPosition.y<rest-.7f,"top ram raises then makes full pressing stroke");
                    machine.Tick(1.5f);Check(born.FactoryExiting&&Vector3.Distance(Vector3.ProjectOnPlane(born.transform.position-elf.Press.transform.position,Vector3.up),Vector3.zero)<.01f,"snowman visible inside as doors open");
                    if(moved==0)Render("-inside");
                    game.EnemiesPaused=true;var held=born.transform.position;machine.Tick(1);Check(born.transform.position==held,"pause freezes walkout");game.EnemiesPaused=false;
                    var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=elf.Press.transform.position+new Vector3(0,1,-1.63f);obstacle.transform.localScale=Vector3.one;Physics.SyncTransforms();held=born.transform.position;machine.Tick(1);Check(born.transform.position==held,"occupied conveyor holds same paid enemy");UnityEngine.Object.DestroyImmediate(obstacle);Physics.SyncTransforms();
                    machine.Tick(1);Check(born.FactoryExiting&&born.transform.position.z<elf.Press.transform.position.z-1,"enemy advances along conveyor before AI");
                    if(moved==0)Render("-walkout");
                    machine.Tick(2.1f);Check(!born.FactoryExiting&&born.GetComponent<CharacterController>().enabled&&Vector3.Distance(born.transform.position,SnowmanEnemyGame.Ground(elf.Press.Output.position)+Vector3.up*.08f)<.01f,"same enemy hands off at outlet with live collision");
                    machine.Tick(2);Check(!machine.Busy,"doors close and next paid cycle unlocks");
                    foreach(var enemy in game.GetComponentsInChildren<SnowmanEnemy>())
                    {
                        if(enemy.transform.position.z>19){Move(enemy.gameObject,new Vector3(-7-moved*3,0,8));enemy.enabled=false;}
                    }
                    moved=elf.SnowmenMade;
                }
                if(steps>18000)throw new Exception("Industry timeout: "+elf.CurrentTask+" "+elf.Activity+" position "+elf.transform.position+" progress "+elf.Progress+" made "+elf.SnowmenMade);
            }
            if(elf.SnowmenMade<3)return;
            Check(elf.TreesCut==7&&elf.StoneMine.Complete&&elf.CoalMine.Complete&&elf.Press.Complete,"full paid seven-tree/two-mine/factory chain");
            Check(game.AliveCount==3&&elf.SnowmenMade==3,"three live paid factory outputs");
            Check(elf.Wood==0&&elf.Stone==0,"all seven trees and forty stone paid into buildings");
            foreach(var e in game.GetComponentsInChildren<SnowmanEnemy>())Check(e.GetComponent<TopHatAttack>()!=null&&e.GetComponent<TopHatAttack>().Hat.localScale.y>.1f&&e.Slot>=0,"press top hat type, visible hat and owned slot");
            VerifyFactory();VerifyHatAttack();Move(game.GetComponentsInChildren<SnowmanEnemy>()[0].gameObject,elf.Press.Output.position);Render();VerifyGates();
            Debug.Log("FACTORY_SCENE_OK "+SceneManager.GetActiveScene().name+" simulationSeconds="+steps*.05f+" history="+string.Join(" | ",elf.History));
            done=true;EditorApplication.ExitPlaymode();
        }
        catch(Exception ex){Debug.LogException(ex);SessionState.SetBool(Active,false);EditorApplication.Exit(1);}
    }
    static void VerifyFactory()
    {
        var press=elf.Press;var machine=press.GetComponentInChildren<SnowmanFactoryMachine>();Check(machine!=null&&machine.Cycle!=null,"native factory prefab and clip installed");
        machine.Tick(3); // Let the preceding successful output finish its closing tail.
        Check(!press.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Demo_Snowman_Output"),"no cosmetic duplicate enemy");
        Check(press.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Dispenser_Game_Hat_"))==3,"three actual game magazine hats");
        Check(press.GetComponentsInChildren<Transform>().Count(t=>t.name=="Domed panel rivet")>80,"riveted straps and panel borders authored");
        Check(Mathf.Abs(press.Output.localPosition.z+4.9f)<.001f&&press.Output.parent==press.transform,"fixed south output outside conveyor");
        Check(press.GetComponentsInChildren<Collider>().All(c=>c.enabled),"completed physical collision");
        var ram=Find(machine.transform,"Press_Ram");
        var cylinder=Find(machine.transform,"Compression platen").GetComponent<Renderer>();
        var roof=Find(machine.transform,"Domed pressure vessel roof").GetComponent<Renderer>();
        var deliveryPose=typeof(SnowmanFactoryMachine).GetMethod("DeliveryPose",BindingFlags.Instance|BindingFlags.NonPublic);
        float low=float.PositiveInfinity,high=float.NegativeInfinity;
        for(int i=0;i<=480;i++)
        {
            float t=i/60f;
            machine.Cycle.SampleAnimation(machine.gameObject,t);
            Check(cylinder.bounds.max.y>roof.bounds.max.y+.1f&&cylinder.bounds.min.y<roof.bounds.min.y-.01f,"baked cylinder spans entire roof "+i);
            deliveryPose.Invoke(machine,new object[]{t});
            Check(cylinder.bounds.max.y>roof.bounds.max.y+.1f&&cylinder.bounds.min.y<roof.bounds.min.y-.01f,"live cylinder spans entire roof "+i);
            low=Mathf.Min(low,ram.localPosition.y);high=Mathf.Max(high,ram.localPosition.y);
        }
        Check(Mathf.Abs(high-low-2)<.001f,"two-unit vertical ram throw");
        deliveryPose.Invoke(machine,new object[]{.8f});Render("-ram-raised");
        deliveryPose.Invoke(machine,new object[]{1.5f});Render("-ram-lowered");
        var rod=Find(machine.transform,"Connecting_Rod_Pivot");var pin=Find(machine.transform,"Eccentric crank pin");var axle=Find(machine.transform,"Fixed axle cap").GetComponent<Renderer>();
        for(int i=0;i<=60;i++)
        {
            machine.Cycle.SampleAnimation(machine.gameObject,i/30f);
            Check(Vector2.Distance(new Vector2(rod.position.x,rod.position.y),new Vector2(pin.position.x,pin.position.y))<.0001f,"native pin stays in crank eye "+i);
            var all=rod.GetComponentsInChildren<Renderer>();float front=all.Max(r=>r.bounds.max.z);
            Check(axle.bounds.min.z-front>.39f,"native rod clears axle "+i);
        }
        VerifySideDrive(machine);
        machine.SetProduction(.8f,true);machine.Tick(.1f);float pose=machine.PoseTime;game.EnemiesPaused=true;machine.Tick(2);Check(machine.PoseTime==pose,"factory animation pause");game.EnemiesPaused=false;
        Check(Quaternion.Angle(Find(machine.transform,"Door_L_Hinge").localRotation,Quaternion.identity)<.01f,"waiting machine keeps empty chamber closed");
        machine.SetProduction(.3f,true);machine.Tick(.1f);Check(machine.PoseTime!=pose,"factory animation resumes");
        machine.SetProduction(.9f,false);pose=machine.PoseTime;machine.Tick(1);Check(machine.PoseTime==pose,"unpowered mechanism holds");
    }
    static void VerifySideDrive(SnowmanFactoryMachine machine)
    {
        var slider=Find(machine.transform,"Vertical_Slider");var rod=Find(machine.transform,"Connecting_Rod_Pivot");
        var shaft=Find(machine.transform,"Upright drive shaft").GetComponent<Renderer>();
        var bushing=Find(machine.transform,"Open brass shaft bushing").GetComponent<Renderer>();
        var left=Find(machine.transform,"Door_L_Hinge");var right=Find(machine.transform,"Door_R_Hinge");
        Check(!machine.GetComponentsInChildren<Transform>().Any(t=>t.name.Contains("Horizontal guide")||t.name=="Horizontal_Slider"),"old horizontal doorway linkage removed");
        Check(Find(machine.transform,"Rear corner housing")!=null&&machine.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Corner fixing bolt"))==8,"bolted rear corner wing");
        string[] driveNames={"Flywheel","Eccentric crank","Fixed axle","Stationary axle","Wheel pedestal","Vertical guide","Upright guide","Brass sliding","Connecting rod","Rod big end","Rear corner","Corner mounting","Corner fixing","Upright drive","Side service","Bushing deck","Open brass","Upper drive","Upper cover","Rail mounting","Rail shoe"};
        var drive=machine.GetComponentsInChildren<MeshRenderer>().Where(r=>driveNames.Any(n=>r.name.StartsWith(n))).ToArray();
        var doors=left.GetComponentsInChildren<MeshRenderer>().Concat(right.GetComponentsInChildren<MeshRenderer>()).ToArray();
        var boxes=new System.Collections.Generic.Dictionary<Renderer,BoxCollider>();
        try
        {
            foreach(var r in drive.Concat(doors))
            {
                var box=r.gameObject.AddComponent<BoxCollider>();var b=r.GetComponent<MeshFilter>().sharedMesh.bounds;
                box.center=b.center;box.size=b.size;box.isTrigger=true;boxes[r]=box;
            }
            float low=float.PositiveInfinity,high=float.NegativeInfinity,maxEyeError=0;Vector3 first=Vector3.zero;
            for(int i=0;i<=120;i++)
            {
                machine.Cycle.SampleAnimation(machine.gameObject,i/60f);
                if(i==0)first=slider.position;
                Check(Vector2.Distance(new Vector2(first.x,first.z),new Vector2(slider.position.x,slider.position.z))<.0001f,"slider remains vertical "+i);
                float eyeError=Vector3.Distance(rod.TransformPoint(Vector3.left*1.35f),slider.position);maxEyeError=Mathf.Max(maxEyeError,eyeError);
                Check(eyeError<.002f,"rod upper eye follows vertical slider between baked keys "+i+" error="+eyeError);
                Check(shaft.bounds.min.y<bushing.bounds.min.y&&shaft.bounds.max.y>bushing.bounds.max.y,"shaft spans open service-deck bushing "+i);
                low=Mathf.Min(low,slider.position.y);high=Mathf.Max(high,slider.position.y);
                for(int a=0;a<=32;a++)
                {
                    float angle=a*1.65f*Mathf.Rad2Deg/32;
                    left.localRotation=Quaternion.Euler(0,angle,0);right.localRotation=Quaternion.Euler(0,-angle,0);
                    foreach(var door in doors)foreach(var part in drive)
                    {
                        if(!door.bounds.Intersects(part.bounds))continue;
                        Vector3 direction;float distance;
                        if(Physics.ComputePenetration(boxes[door],door.transform.position,door.transform.rotation,boxes[part],part.transform.position,part.transform.rotation,out direction,out distance)&&distance>.001f)
                            throw new Exception("FACTORY_CHECK_FAILED: door intersects "+part.name+" crank sample "+i+" door angle "+angle+" depth "+distance);
                    }
                }
            }
            Check(Mathf.Abs(high-low-.96f)<.001f,"side drive retains 0.96-unit vertical stroke");
            Debug.Log("SIDE_DRIVE_MAX_INTERPOLATED_EYE_ERROR="+maxEyeError);
            Check(true,"both complete door sweeps clear side drive at 121 crank poses and 33 door angles");
            machine.Cycle.SampleAnimation(machine.gameObject,.5f);left.localRotation=Quaternion.Euler(0,1.65f*Mathf.Rad2Deg,0);right.localRotation=Quaternion.Euler(0,-1.65f*Mathf.Rad2Deg,0);Render("-side-drive-open");
        }
        finally{foreach(var box in boxes.Values)UnityEngine.Object.DestroyImmediate(box);}
    }
    static void VerifyGates()
    {
        int coal=elf.Coal,count=elf.SnowmenMade;
        Set(elf,"Coal",0);RunPress(100);Check(elf.SnowmenMade==count&&elf.Coal==0,"no fuel no output");Set(elf,"Coal",coal);
        var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.transform.position=elf.Press.Output.position+Vector3.up;blocker.transform.localScale=new Vector3(2,3,2);Physics.SyncTransforms();RunPress(100);Check(elf.Coal==coal&&elf.SnowmenMade==count,"blocked output burns no coal");UnityEngine.Object.DestroyImmediate(blocker);Physics.SyncTransforms();
        game.EnemiesPaused=true;RunPress(100);Check(elf.Coal==coal&&elf.SnowmenMade==count,"paused paid production");game.EnemiesPaused=false;
        game.PopulationLimit=game.AliveCount;RunPress(100);Check(elf.Coal==coal&&elf.SnowmenMade==count,"full press cap no charge");
        portals.PopulationLimit=1;portals.PointCount=1;portals.Tick(20);Check(portals.AliveCount==1,"portal cap independent of full press");
        game.PopulationLimit=0;Check(game.AliveCount==0&&portals.AliveCount==1,"zero press cap retains portal enemies");RunPress(100);Check(elf.Coal==coal,"zero press cap no fuel burned");
        portals.PopulationLimit=0;game.PopulationLimit=14;Check(game.AliveCount==0,"raising press cap gives no free enemy");
    }
    static void VerifyHatAttack()
    {
        var actor=game.GetComponentsInChildren<SnowmanEnemy>()[0];var attack=actor.GetComponent<TopHatAttack>();
        Move(actor.gameObject,elf.Press.Output.position);Move(game.Player.gameObject,elf.Press.Output.position+Vector3.back*6);
        typeof(SnowmanEnemy).GetField("nextShot",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(actor,0f);
        Check(actor.TryFire()&&attack.Attacking,"paid top hat output enters hat windup");attack.Advance(1);
        Check(attack.Emissions==1&&!attack.Attacking&&attack.Hat.localScale.y>.1f,"paid top hat output launches hat and restores original");
        Move(game.Player.gameObject,elf.Press.transform.position+Vector3.right*6);
        game.Player.GetComponent<CharacterController>().Move(Vector3.left*8);Physics.SyncTransforms();
        Check(game.Player.transform.position.x>1.8f,"completed factory physically blocks Santa");Move(game.Player.gameObject,new Vector3(0,0,-70));
    }
    static void Render(string suffix="")
    {
        var machine=elf.Press.GetComponentInChildren<SnowmanFactoryMachine>();if(suffix=="")machine.Cycle.SampleAnimation(machine.gameObject,4.5f);
        var cam=Camera.main;cam.GetComponent<NorthPoleRtsCamera>().enabled=false;cam.orthographic=true;cam.orthographicSize=7;
        cam.transform.position=elf.Press.transform.position+new Vector3(-10,9,-14);cam.transform.LookAt(elf.Press.transform.position+Vector3.up*2.7f);
        RenderSettings.fog=false;ShaderUtil.allowAsyncCompilation=false;
        var rt=new RenderTexture(1100,950,24);cam.targetTexture=rt;for(int k=0;k<10;k++)cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1100,950,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1100,950),0,0);tex.Apply();
        Directory.CreateDirectory("Logs/FactoryChecks");
        File.WriteAllBytes("Logs/FactoryChecks/factory-"+SceneManager.GetActiveScene().name+suffix+".png",tex.EncodeToPNG());RenderTexture.active=null;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
    }
}

public class GuiScaleChecks : MonoBehaviour
{
    bool checkedGui;
    void OnGUI()
    {
        if(checkedGui)return;checkedGui=true;var before=GUI.matrix;
        using(var scope=NorthPoleGui.Begin())
        {
            if(Mathf.Abs(GUI.matrix.m00-NorthPoleGui.Scale)>.0001f)throw new Exception("GUI matrix scaling failed");
            var mouse=NorthPoleGui.Mouse;
            if(Vector2.Distance(mouse,new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/NorthPoleGui.Scale)>.01f)throw new Exception("UI pointer mapping failed");
        }
        if(GUI.matrix!=before)throw new Exception("GUI scope restoration failed");
        Debug.Log("GUI_SCALE_MATRIX_AND_POINTER_OK");
    }
}
