using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Original generic clips target the supplied skeleton directly; no Humanoid
// retargeting or edits to the imported Evil Dwarf source prefab are required.
public static class DarkElfIndustryAssets
{
    const string Root="Assets/Characters/EvilDwarf/DarkElfAnimations";
    public const string Prefab="Assets/Resources/Enemies/DarkElf.prefab";
    // Calibrated from the supplied axe's two blade edges and shaft surfaces.
    // Its head is skewed in the source pose, so a nominal 90-degree wrist turn
    // still presents part of the broad face to the forward/downward stroke.
    static readonly Quaternion AxeCuttingGrip=Quaternion.FromToRotation(new Vector3(.440208f,-.080352f,-.894293f),Vector3.left);
    [MenuItem("Tools/Defend the North Pole/Build Dark Elf Industry Assets")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
        Directory.CreateDirectory(Root);AssetDatabase.Refresh();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(EvilDwarfImport.PrefabPath);
        if(source==null)throw new InvalidOperationException("Import Evil Dwarf first.");
        var actor=UnityEngine.Object.Instantiate(source);actor.name="Dark Elf";
        try
        {
            // The replacement has a full named left arm/leg. Old Extra_* paths
            // silently leave that side unanimated, so reject an outdated import.
            foreach(string name in new[]{"LeftUpLeg","LeftLeg","LeftArm","LeftForeArm","RightUpLeg","RightLeg","RightArm","RightForeArm"})
                if(Array.Find(actor.GetComponentsInChildren<Transform>(),t=>t.name=="mixamorig:"+name)==null)
                    throw new InvalidOperationException("Import Raw Images/Evil Dwarf.glb with Import Evil Dwarf before rebuilding the gameplay assets. Missing joint: "+name);
            var idle=MakeClip(actor,"DarkElfIdle",0,1.6f);
            var run=MakeClip(actor,"DarkElfRun",1,.55f);
            var build=MakeClip(actor,"DarkElfBuildMine",2,.85f);
            string controllerPath=Root+"/DarkElf.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            // This command owns the generated controller. Preserve its GUID.
            foreach(var layer in controller.layers)
                foreach(var state in layer.stateMachine.states)layer.stateMachine.RemoveState(state.state);
            foreach(var p in controller.parameters)controller.RemoveParameter(p);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);controller.AddParameter("Working",AnimatorControllerParameterType.Bool);
            var machine=controller.layers[0].stateMachine;
            var idleState=machine.AddState("Idle");idleState.motion=idle;machine.defaultState=idleState;
            var runState=machine.AddState("Running");runState.motion=run;
            var workState=machine.AddState("Building and mining");workState.motion=build;
            Transition(idleState,runState,"Speed",AnimatorConditionMode.Greater,.1f);
            Transition(runState,idleState,"Speed",AnimatorConditionMode.Less,.1f);
            var work=machine.AddAnyStateTransition(workState);work.hasExitTime=false;work.duration=.1f;work.canTransitionToSelf=false;work.AddCondition(AnimatorConditionMode.If,0,"Working");
            var toIdle=Transition(workState,idleState,"Working",AnimatorConditionMode.IfNot,0);toIdle.AddCondition(AnimatorConditionMode.Less,.1f,"Speed");
            var toRun=Transition(workState,runState,"Working",AnimatorConditionMode.IfNot,0);toRun.AddCondition(AnimatorConditionMode.Greater,.1f,"Speed");
            string avatarPath=Root+"/DarkElfGenericAvatar.asset";
            var avatar=AvatarBuilder.BuildGenericAvatar(actor,"");avatar.name="Dark Elf generic rig";
            if(!avatar.isValid)throw new InvalidOperationException("Generic avatar failed");
            var existing=AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
            if(existing==null)AssetDatabase.CreateAsset(avatar,avatarPath);else{EditorUtility.CopySerialized(avatar,existing);UnityEngine.Object.DestroyImmediate(avatar);avatar=existing;}
            var animator=actor.AddComponent<Animator>();animator.avatar=avatar;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var body=actor.AddComponent<CharacterController>();body.center=new Vector3(0,.9f,0);body.height=1.8f;body.radius=.38f;body.stepOffset=.3f;body.minMoveDistance=0;
            actor.AddComponent<DarkElfIndustry>();
            PrefabUtility.SaveAsPrefabAsset(actor,Prefab);EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            Debug.Log("DARK_ELF_ASSETS_COMPLETE: generic Idle, Running and Building/mining clips with source rig preserved.");
        }
        finally{UnityEngine.Object.DestroyImmediate(actor);}
    }
    static AnimatorStateTransition Transition(AnimatorState from,AnimatorState to,string parameter,AnimatorConditionMode mode,float threshold)
    {
        var transition=from.AddTransition(to);transition.hasExitTime=false;transition.duration=.1f;transition.AddCondition(mode,threshold,parameter);return transition;
    }
    static AnimationClip MakeClip(GameObject actor,string name,int mode,float length)
    {
        string path=Root+"/"+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null){clip=new AnimationClip{name=name,frameRate=30};AssetDatabase.CreateAsset(clip,path);}else clip.ClearCurves();
        foreach(var bone in actor.GetComponentsInChildren<Transform>())
        {
            if(!bone.name.StartsWith("mixamorig:"))continue;
            var curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
            Quaternion rest=bone.localRotation;Quaternion parent=bone.parent.rotation;
            for(int sample=0;sample<=32;sample++)
            {
                float t=sample/32f,cycle=t*Mathf.PI*2,swing=Mathf.Sin(cycle),bend=Mathf.Max(0,swing);
                float angle=0;var axis=Vector3.right;
                if(mode==1)
                {
                    if(bone.name=="mixamorig:RightUpLeg")angle=swing*30;
                    if(bone.name=="mixamorig:LeftUpLeg")angle=-swing*30;
                    if(bone.name=="mixamorig:RightLeg")angle=bend*40;
                    if(bone.name=="mixamorig:LeftLeg")angle=Mathf.Max(0,-swing)*40;
                    if(bone.name=="mixamorig:RightArm")angle=-swing*15;
                    if(bone.name=="mixamorig:RightForeArm")angle=-10+bend*15;
                    if(bone.name=="mixamorig:LeftArm")angle=swing*8;
                    if(bone.name=="mixamorig:LeftForeArm")angle=Mathf.Max(0,-swing)*5;
                    if(bone.name=="mixamorig:Spine2"){axis=Vector3.up;angle=swing*4;}
                }
                else if(mode==2)
                {
                    if(bone.name=="mixamorig:RightArm")angle=swing*50;
                    if(bone.name=="mixamorig:RightForeArm")angle=swing*65;
                    if(bone.name=="mixamorig:Spine2")angle=5+swing*5;
                    if(bone.name=="mixamorig:Head")angle=-swing*3;
                }
                else if(bone.name=="mixamorig:Spine2")angle=swing*1.2f;
                Quaternion q=Quaternion.Inverse(parent)*Quaternion.AngleAxis(angle,axis)*parent*rest;
                if(mode==2&&bone.name=="mixamorig:RightHand")q=Quaternion.Inverse(parent)*AxeCuttingGrip*parent*rest;
                curves[0].AddKey(t*length,q.x);curves[1].AddKey(t*length,q.y);curves[2].AddKey(t*length,q.z);curves[3].AddKey(t*length,q.w);
            }
            string bonePath=AnimationUtility.CalculateTransformPath(bone,actor.transform);
            string[] components={"x","y","z","w"};
            for(int i=0;i<4;i++)clip.SetCurve(bonePath,typeof(Transform),"localRotation."+components[i],curves[i]);
        }
        clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);return clip;
    }
}
