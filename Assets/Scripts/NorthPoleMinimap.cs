using UnityEngine;

// A terrain overview with live markers avoids rendering the whole forest twice.
public sealed class NorthPoleMinimap : MonoBehaviour
{
    public static NorthPoleMinimap Instance { get; private set; }
    NorthPoleRtsCamera controller;
    Texture2D terrain;
    SnowmanTarget[] enemies=new SnowmanTarget[0];
    float nextRefresh;
    public bool Visible { get; private set; } = true;
    public int EnemyMarkerCount { get; private set; }
    public Rect Panel
    {
        get
        {
            // Leave the lower-left construction panel clear at normal Game-view sizes.
            float side=Mathf.Clamp(NorthPoleGui.Height-504,80,220);
            return new Rect(16,NorthPoleMenuUI.Active?12:112,side+20,side+92);
        }
    }
    public Rect Map => new Rect(Panel.x+10,Panel.y+28,Panel.width-20,Panel.width-20);
    public Rect Controls => new Rect(Visible?Panel.xMax+8:16,112,164,190);
    internal void ToggleVisible() { Visible = !Visible; }
    public static bool PointerOverPanel()
    {
        if(Instance==null)return false;
        Vector2 mouse=NorthPoleGui.Pointer;
        return (!NorthPoleMenuUI.Active&&Instance.Controls.Contains(mouse))||(Instance.Visible&&Instance.Panel.Contains(mouse));
    }
    public static Vector2 WorldToMap(Vector3 point) => new Vector2(point.x/NorthPoleLandscape.Size+.5f,.5f-point.z/NorthPoleLandscape.Size);
    public static Vector3 MapToWorld(Vector2 point) => new Vector3((Mathf.Clamp01(point.x)-.5f)*NorthPoleLandscape.Size,0,(.5f-Mathf.Clamp01(point.y))*NorthPoleLandscape.Size);
    public void Configure(NorthPoleRtsCamera cameraController)
    {
        Instance=this;controller=cameraController;
        terrain=new Texture2D(128,128,TextureFormat.RGBA32,false){name="North Pole overview",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        var pixels=new Color[128*128];
        for(int y=0;y<128;y++)for(int x=0;x<128;x++)
        {
            float h=NorthPoleLandscape.Height((x/127f-.5f)*NorthPoleLandscape.Size,(y/127f-.5f)*NorthPoleLandscape.Size);
            pixels[y*128+x]=Color.Lerp(new Color(.45f,.62f,.7f),new Color(.88f,.96f,1),Mathf.InverseLerp(-5,5,h));
        }
        terrain.SetPixels(pixels);terrain.Apply(false,true);
    }
    void Update()
    {
        if (NorthPoleHome.IsPaused) return;
        if(NorthPoleInput.Pressed(UnityEngine.InputSystem.Key.M))Visible=!Visible;
        if(Time.time<nextRefresh)return;
        nextRefresh=Time.time+.15f;enemies=FindObjectsByType<SnowmanTarget>();EnemyMarkerCount=enemies.Length;
    }
    static void Fill(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
    static bool ClipEdge(float p,float q,ref float from,ref float to)
    {
        if(Mathf.Abs(p)<.00001f)return q>=0;
        float t=q/p;
        if(p<0){if(t>to)return false;from=Mathf.Max(from,t);}
        else {if(t<from)return false;to=Mathf.Min(to,t);}
        return true;
    }
    void Line(Vector2 a,Vector2 b,Color color,float width=1)
    {
        Vector2 d=b-a;float from=0,to=1;
        float inset=width*.5f;
        if(!ClipEdge(-d.x,a.x-inset,ref from,ref to)||!ClipEdge(d.x,Map.width-inset-a.x,ref from,ref to)
            ||!ClipEdge(-d.y,a.y-inset,ref from,ref to)||!ClipEdge(d.y,Map.height-inset-a.y,ref from,ref to))return;
        b=a+d*to;a+=d*from;d=b-a;
        // Draw outside BeginGroup, composing in logical coordinates before the
        // shared UI scale. RotateAroundPivot mixes scaled/unscaled clip origins.
        var matrix=GUI.matrix;
        GUI.matrix=matrix*Matrix4x4.TRS(a+Map.position,Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);
        Fill(new Rect(0,-width*.5f,d.magnitude,width),color);GUI.matrix=matrix;
    }
    void MapFill(Rect rect,Color color)
    {
        float left=Mathf.Max(0,rect.xMin),top=Mathf.Max(0,rect.yMin);
        float right=Mathf.Min(Map.width,rect.xMax),bottom=Mathf.Min(Map.height,rect.yMax);
        if(right>left&&bottom>top)Fill(new Rect(Map.x+left,Map.y+top,right-left,bottom-top),color);
    }
    Vector2 Pixel(Vector3 point){Vector2 uv=WorldToMap(point);return new Vector2(uv.x*Map.width,uv.y*Map.height);}
    void Marker(Vector3 point,Color color,float size)
    {
        Vector2 p=Pixel(point);Fill(new Rect(p.x-size/2-1,p.y-size/2-1,size+2,size+2),new Color(.035f,.065f,.1f));
        Fill(new Rect(p.x-size/2,p.y-size/2,size,size),color);
    }
    public Vector2 CameraMapPosition => WorldToMap(transform.position);
    public bool TryViewportMapPoint(Vector2 viewport, out Vector2 point)
    {
        var ray=GetComponent<Camera>().ViewportPointToRay(viewport);
        // Orthographic bottom-corner origins can fall below the focus plane at
        // wide zoom/shallow pitch. Project the full line, including behind its
        // near-plane origin, so the overview outline does not disappear.
        if(Mathf.Abs(ray.direction.y)>.0001f)
        {
            float distance=(controller.Focus.y-ray.origin.y)/ray.direction.y;
            point=WorldToMap(ray.GetPoint(distance));return true;
        }
        point=default;return false;
    }
    public Vector2 CameraMapHeading => TryViewportMapPoint(new Vector2(.5f,1),out var top)
        ? (top-CameraMapPosition).normalized : Vector2.zero;
    void DrawCameraDirection()
    {
        if(!TryViewportMapPoint(new Vector2(.5f,1),out var top))return;
        Vector2 start=Vector2.Scale(CameraMapPosition,Map.size),end=Vector2.Scale(top,Map.size);
        Vector2 direction=(end-start).normalized;
        if(direction.sqrMagnitude<.001f)return;
        Vector2 side=new Vector2(-direction.y,direction.x);
        float arrowLength=Mathf.Min(7,Vector2.Distance(start,end)*.4f);
        Color color=new Color(.15f,1,1),shadow=new Color(.02f,.08f,.12f,.95f);
        Line(start,end,shadow,4);Line(start,end,color,2);
        Line(end,end-direction*arrowLength+side*arrowLength*.57f,shadow,4);Line(end,end-direction*arrowLength-side*arrowLength*.57f,shadow,4);
        Line(end,end-direction*arrowLength+side*arrowLength*.57f,color,2);Line(end,end-direction*arrowLength-side*arrowLength*.57f,color,2);
        // A hollow camera box remains distinct from the arrowhead and actor dots.
        MapFill(new Rect(start.x-8,start.y-8,16,16),shadow);
        MapFill(new Rect(start.x-6,start.y-6,12,12),color);
        MapFill(new Rect(start.x-4,start.y-4,8,8),shadow);
    }
    void DrawFootprint()
    {
        Vector2[] uv={new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)};
        var points=new Vector2[4];
        for(int i=0;i<4;i++)
        {
            if(!TryViewportMapPoint(uv[i],out var point))return;
            points[i]=Vector2.Scale(point,Map.size);
        }
        // Dark edging keeps the screen boundary legible against snow and grid lines.
        for(int i=0;i<4;i++)Line(points[i],points[(i+1)%4],new Color(.02f,.06f,.1f,.95f),6);
        for(int i=0;i<4;i++)Line(points[i],points[(i+1)%4],Color.white,2.5f);
    }
    void OnGUI()
    {
        if (NorthPoleHome.LocalInputBlocked) return;
        using var guiScale=NorthPoleGui.Begin();
        if(controller==null||terrain==null)return;
        if (!NorthPoleMenuUI.Active)
        {
        Fill(Controls,new Color(.035f,.075f,.11f,.95f));
        float x=Controls.x+8,y=Controls.y+8,width=Controls.width-16;
        if(GUI.Button(new Rect(x,y,width,28),"Follow me"))controller.FollowLocalCommander();
        bool wasEnabled=GUI.enabled;
        GUI.enabled=wasEnabled&&DarkElfIndustry.Instance!=null;
        if(GUI.Button(new Rect(x,y+32,width,28),"Follow opponent"))controller.FollowOpponent();
        GUI.enabled=wasEnabled;
        GUI.Label(new Rect(x,y+62,width,20),controller.FollowingSanta?"Following Santa":controller.FollowingEvilDwarf?"Following Evil Dwarf":"Free camera");
        if(GUI.Button(new Rect(x,y+82,36,30),"+"))controller.SetZoom(controller.Zoom-4);
        controller.SetZoom(GUI.HorizontalSlider(new Rect(x+42,y+90,width-84,18),controller.Zoom,NorthPoleRtsCamera.MinimumZoom,NorthPoleRtsCamera.MaximumZoom));
        if(GUI.Button(new Rect(x+width-36,y+82,36,30),"-"))controller.SetZoom(controller.Zoom+4);
        if(GUI.Button(new Rect(x,y+116,width,24),Visible?"Hide minimap  [M]":"Show minimap  [M]"))Visible=!Visible;
        if(GUI.Button(new Rect(x,y+146,width,32),controller.TouchOrbits?"Touch drag: Orbit":"Touch drag: Move"))
            controller.TouchOrbits=!controller.TouchOrbits;
        }
        if(!Visible)return;
        Fill(Panel,new Color(.035f,.075f,.11f,.95f));
        GUI.Label(new Rect(Panel.x+10,Panel.y+4,Panel.width-20,22),"NORTH POLE     N ↑");
        GUI.BeginGroup(Map);GUI.DrawTexture(new Rect(0,0,Map.width,Map.height),terrain);
        for(int i=1;i<5;i++)
        {
            float u=i/5f;Fill(new Rect(u*Map.width,0,1,Map.height),new Color(.25f,.4f,.48f,.35f));
            Fill(new Rect(0,u*Map.height,Map.width,1),new Color(.25f,.4f,.48f,.35f));
        }
        var game=SnowmanEnemyGame.Instance;
        if(NorthPoleNetwork.IsClient)
        {
            foreach(var marker in NorthPoleNetwork.Markers)
            {
                var color=marker.owner==NorthPoleNetwork.LocalSlot?new Color(.2f,1,.35f):new Color(1,.25f,.4f);
                Marker(marker.position,color,marker.kind==3?7:marker.kind==2?4:3);
            }
        }
        if(game!=null&&game.SpawnPoints!=null)foreach(var spawn in game.SpawnPoints)if(spawn!=null)Marker(spawn.position,new Color(.1f,.8f,1),3);
        var hats=TopHatSnowmanSpawns.Instance;
        if(hats!=null)foreach(var point in hats.Points)if(point!=null)Marker(point.position,new Color(1,.4f,.05f),4);
        foreach(var enemy in enemies)if(enemy!=null&&enemy.gameObject.activeInHierarchy)Marker(enemy.transform.position,new Color(1,.15f,.13f),3);
        var elf=DarkElfIndustry.Instance;
        if(elf!=null)Marker(elf.transform.position,new Color(.8f,.25f,1),5);
        var bases=BaseBuildingGame.Instance;
        if(bases!=null&&bases.Sites!=null)foreach(var site in bases.Sites)
        {
            Marker(site.transform.position,new Color(1,.72f,.1f),7);
            if(site.IglooCount>0)Marker(site.transform.position,new Color(.1f,.85f,1),3);
        }
        if(controller.Target!=null)Marker(controller.Target.position,new Color(.2f,1,.35f),5);
        if(NorthPoleNetwork.InMatch)
            foreach(var team in NorthPoleTeam.Players)
                if(team!=null && team.Commander!=null)Marker(team.Commander.position,team.IsLocal?new Color(.2f,1,.35f):new Color(1,.25f,.4f),6);
        GUI.EndGroup();
        DrawFootprint();
        DrawCameraDirection();
        var style=new GUIStyle(GUI.skin.label){fontSize=11};
        GUI.Label(new Rect(Panel.x+8,Map.yMax+2,Panel.width-16,16),"Green Santa  •  Gold bases",style);
        GUI.Label(new Rect(Panel.x+8,Map.yMax+16,Panel.width-16,16),"Purple elf / Red foes",style);
        GUI.Label(new Rect(Panel.x+8,Map.yMax+30,Panel.width-16,16),"Blue press / Orange portals",style);
        GUI.Label(new Rect(Panel.x+8,Map.yMax+44,Panel.width-16,16),"Cyan box → screen top centre",style);
        var e=Event.current;
        if(e.type==EventType.MouseDown&&e.button==0&&Map.Contains(e.mousePosition))
        {
            Vector2 uv=(e.mousePosition-Map.position)/Map.size;
            controller.LookAtWorld(MapToWorld(uv));e.Use();
        }
    }
    void OnDestroy(){if(Instance==this)Instance=null;if(terrain!=null)Destroy(terrain);}
}
