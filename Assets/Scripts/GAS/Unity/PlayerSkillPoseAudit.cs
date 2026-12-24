using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class PlayerSkillPoseAudit
    {
        [Serializable] private sealed class Report
        {
            public bool passed;public int directions,poses,phases,motionStates,samples;
            public float maxPrimaryGripGap,maxOffhandGap,maxShoulderDrift,maxNeckDrift,maxOrbitStep;
            public string[] failures;
        }
        private static float Gap(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.y-b.y).magnitude;
        public static void Run(List<PlayerCombatAnimator> actors,Vector3[] directions,Action<bool,string> check,string output)
        {
            var report=new Report{directions=8,poses=12,phases=25,motionStates=2};var failures=new List<string>();
            var poses=(PlayerActionPose[])Enum.GetValues(typeof(PlayerActionPose));
            var camera=Camera.main;
            for(int direction=0;direction<actors.Count;direction++)
            {
                var actor=actors[direction];var paper=actor.GetComponentInChildren<SootPaperAnimator>();
                bool grips=true,attachments=true,depth=true,orbit=true,finite=true,armShape=true;string worst="";
                foreach(var pose in poses)for(int moving=0;moving<2;moving++)
                {
                    Vector3 previous=Vector3.zero;
                    for(int frame=0;frame<25;frame++)
                    {
                        float phase=frame/24f;
                        var sampleFacing=directions[direction];
                        if(pose==PlayerActionPose.Ultimate)sampleFacing=Quaternion.AngleAxis(phase*420,Vector3.up)*sampleFacing;
                        if(pose==PlayerActionPose.DashLand)sampleFacing=Quaternion.AngleAxis(phase*360,Vector3.up)*sampleFacing;
                        SootPaperAnimator.ResolveFacing(new Vector2(sampleFacing.x,sampleFacing.z),out int face,out bool mirror);paper.SetDirection(face,mirror);
                        actor.SetPreview(PlayerActionPose.None,phase,directions[direction],moving==1);
                        var torso=actor.Bone(1);
                        var shoulder3=torso.InverseTransformPoint(actor.Bone(3).position);var shoulder4=torso.InverseTransformPoint(actor.Bone(4).position);
                        var collar=torso.InverseTransformPoint(actor.Bone(5).position);var scarf=torso.InverseTransformPoint(actor.Bone(8).position);
                        actor.SetPreview(pose,phase,directions[direction],moving==1);report.samples++;
                        float primary=actor.PrimaryGripError;report.maxPrimaryGripGap=Mathf.Max(report.maxPrimaryGripGap,primary);
                        bool two=pose==PlayerActionPose.Charge||pose==PlayerActionPose.ChargedRelease;
                        float offhand=two?actor.OffhandGripError:0;report.maxOffhandGap=Mathf.Max(report.maxOffhandGap,offhand);
                        if(primary>0.001f||offhand>0.012f){grips=false;worst=pose+" phase "+phase+" grip "+offhand;}
                        float shoulder=Mathf.Max(Gap(shoulder3,torso.InverseTransformPoint(actor.Bone(3).position)),Gap(shoulder4,torso.InverseTransformPoint(actor.Bone(4).position)));
                        float neck=Mathf.Max(Gap(collar,torso.InverseTransformPoint(actor.Bone(5).position)),Gap(scarf,torso.InverseTransformPoint(actor.Bone(8).position)));
                        report.maxShoulderDrift=Mathf.Max(report.maxShoulderDrift,shoulder);report.maxNeckDrift=Mathf.Max(report.maxNeckDrift,neck);
                        float tolerance=two||pose==PlayerActionPose.Ultimate?0.002f:0.09f;
                        if(shoulder>tolerance||neck>0.002f){attachments=false;worst=pose+" phase "+phase+" shoulder "+shoulder+" neck "+neck;}
                        var blade=actor.BladeRenderer;var head=actor.Bone(0).GetComponent<SpriteRenderer>();var hand=actor.Bone(4).GetComponent<SpriteRenderer>();
                        if(blade.sortingOrder>=head.sortingOrder||blade.transform.localPosition.z<=actor.Bone(0).localPosition.z||
                            blade.sortingOrder>=hand.sortingOrder||Mathf.Abs(blade.transform.localPosition.z+blade.sortingOrder*0.002f)>0.0001f)depth=false;
                        for(int bone=0;bone<9;bone++)
                        {
                            var transform=actor.Bone(bone);var position=transform.localPosition;var scale=transform.localScale;
                            if(float.IsNaN(position.x+position.y+scale.x+scale.y)||float.IsInfinity(position.x+position.y+scale.x+scale.y))finite=false;
                            if((bone==3||bone==4)&&(scale.y<0.49f||scale.y>1.251f))armShape=false;
                        }
                        if(pose==PlayerActionPose.Ultimate||pose==PlayerActionPose.DashLand)
                        {
                            float angle=pose==PlayerActionPose.Ultimate?phase*420:phase*360;
                            var facing=Quaternion.AngleAxis(angle,Vector3.up)*directions[direction].normalized;
                            var projected=camera.transform.right*Vector3.Dot(facing,camera.transform.right)+camera.transform.up*Vector3.Dot(facing,camera.transform.up);
                            var bladeAxis=blade.transform.TransformVector(Vector3.up).normalized;
                            if(Vector3.Dot(projected.normalized,bladeAxis)<0.995f){orbit=false;worst=pose+" phase "+phase+" axis dot "+Vector3.Dot(projected.normalized,bladeAxis);}
                            var point=actor.Palm(4);point=new Vector3(Vector3.Dot(point,camera.transform.right),Vector3.Dot(point,camera.transform.up),0);
                            if(frame>0){float step=Vector3.Distance(point,previous);report.maxOrbitStep=Mathf.Max(report.maxOrbitStep,step);if(step>0.25f){orbit=false;worst=pose+" phase "+phase+" grip step "+step;}}
                            previous=point;
                        }
                    }
                }
                Action<bool,string> record=(passed,message)=>{check(passed,message+" direction "+direction);if(!passed)failures.Add(message+" direction "+direction+" "+worst);};
                record(grips,"all skill phases keep palms attached to sword grip");
                record(attachments,"turning torso carries shoulders collar and scarf without detachment");
                record(depth,"weapon stays below head and palm with matching depth and draw order");
                record(orbit,"spinning grip stays continuous and sword follows the same world rotation");
                record(finite,"all sampled skill bones remain finite");
                record(armShape,"two-hand solving avoids over-stretched arm sprites");
            }
            report.passed=failures.Count==0;report.failures=failures.ToArray();
            File.WriteAllText(Path.Combine(output,"pose-audit-result.json"),JsonUtility.ToJson(report,true));
        }
    }
}
