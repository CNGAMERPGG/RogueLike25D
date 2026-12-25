using System;
using System.Collections;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public static class WardenPacingVerification
    {
        public static IEnumerator Run(AbilitySystemComponent player,WaveEnemy warden,Action<bool,string> check,Action<string> capture)
        {
            var actor=warden.actor;var paper=warden.GetComponent<WardenPaperAnimator>();var agent=warden.GetComponent<EncirclementAgent>();agent.enabled=false;
            int oldRate=Application.targetFrameRate,oldSync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            var body=actor.GetComponent<CharacterController>();body.enabled=false;actor.transform.position=new Vector3(4,warden.transform.localScale.y,-1);body.enabled=true;
            yield return new WaitForSecondsRealtime(.35f);int facing=paper.FacingIndex;bool mirror=paper.Mirrored;var heading=agent.InwardDirection;var side=Vector3.Cross(Vector3.up,heading);var start=actor.transform.position;float walked=0,t=0;int changes=0,last=paper.WalkFrame,sample=0;bool stable=true;
            while(t<4.6f)
            {
                float seconds=Time.deltaTime;t+=seconds;walked+=.28f*seconds;body.enabled=false;actor.transform.position=start+heading*walked+side*((sample++%2==0?1:-1)*.0002f);body.enabled=true;yield return new WaitForEndOfFrame();
                if(paper.WalkFrame!=last)changes++;last=paper.WalkFrame;stable&=facing==paper.FacingIndex&&mirror==paper.Mirrored;
            }
            check(changes>=1&&changes<=3,"real walking holds each foot pose for over a second instead of flickering");check(stable,"tiny collision jitter cannot flip the warden formation facing");capture("warden-slow-walk.png");float phase=paper.GaitPhase;Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);check(Mathf.Abs(paper.GaitPhase-phase)<.00001f,"paused game freezes the actual warden gait phase");Time.timeScale=1;
            yield return new WaitForSecondsRealtime(.35f);check(!paper.IsMoving&&paper.WalkFrame==0,"stopping settles the warden into idle after a short grace period");Application.targetFrameRate=oldRate;QualitySettings.vSyncCount=oldSync;
        }
    }
}