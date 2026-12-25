using UnityEngine;using UnityEngine.Rendering;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(85)]public sealed class GunnerAnimator:MonoBehaviour
    {
        private GunnerCombat combat;private PlayerController25D movement;private SpriteRenderer sprite;private Transform visual;private SortingGroup sorting;private bool preview,facingSet;private float facingYaw;private readonly GunnerGait gait=new GunnerGait();private readonly GunnerArtLibrary[] libraries=new GunnerArtLibrary[3];
        public int Facing{get;private set;}public bool Mirrored{get;private set;}public int Pose{get;private set;}public int WalkFrame=>gait.Frame;public SpriteRenderer MainSprite=>sprite;public GunnerArtLibrary Library=>libraries[Mathf.Clamp(combat.Mode-1,0,2)];
        private void Awake(){combat=GetComponent<GunnerCombat>();movement=GetComponent<PlayerController25D>();for(int i=0;i<3;i++)libraries[i]=Resources.Load<GunnerArtLibrary>("Characters/Gunner/"+new[]{"MG","SG","Barrel"}[i]+"/ArtLibrary");visual=new GameObject("G1 gunner paper",typeof(SpriteRenderer),typeof(SortingGroup)).transform;visual.SetParent(transform,false);sprite=visual.GetComponent<SpriteRenderer>();sorting=visual.GetComponent<SortingGroup>();sprite.shadowCastingMode=ShadowCastingMode.Off;}
        public void Preview(int mode,int facing,bool mirrored,int pose){preview=true;combat.Select(mode);Facing=facing;Mirrored=mirrored;Pose=pose;Display();}
        public void ClearPreview(){preview=false;facingSet=false;gait.Reset();}
        private void Display(){if(!Library||!Library.IsReady)return;sprite.sharedMaterial=Library.material;sprite.sprite=Library.poses[Mathf.Clamp(Pose,0,3)*5+Mathf.Clamp(Facing,0,4)];sprite.flipX=Mirrored;if(Camera.main)visual.rotation=Camera.main.transform.rotation;sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);}
        private void StableFacing(Vector3 direction)
        {
            if(direction.sqrMagnitude<.001f)return;float yaw=Mathf.Atan2(direction.x,-direction.z)*Mathf.Rad2Deg;if(facingSet&&Mathf.Abs(Mathf.DeltaAngle(facingYaw,yaw))<28)return;
            SootPaperAnimator.ResolveFacing(new Vector2(direction.x,direction.z),out int face,out bool mirror);Facing=face;Mirrored=mirror;facingYaw=face==0?0:face==4?180:(mirror?-1:1)*face*45;facingSet=true;
        }
        private void LateUpdate()
        {
            var actor=combat.Actor;if(!actor||actor.Model==null)return;
            if(!preview&&Time.deltaTime>0&&!PlayerProgression.ChoiceOpen&&!CharacterSelection.IsOpen)
            {
                var delta=movement&&movement.enabled?movement.LocomotionDelta:Vector3.zero;gait.Advance(delta.magnitude/Mathf.Max(.001f,Time.deltaTime),Time.deltaTime);StableFacing(combat.Mode<3||combat.PoseLeft>0||!gait.Moving?combat.Aim:delta);
                var mag=combat.Mode==1?combat.Machine:combat.Shotgun;Pose=combat.Mode<3&&mag.Reloading?3:gait.Moving?gait.Frame:combat.PoseLeft>0?2:0;
            }
            Display();if(preview)return;var recoil=GetComponent<GunnerRecoil>();float kick=recoil?recoil.Fraction:0;visual.localPosition=Camera.main?-Camera.main.transform.right*(kick*.07f):Vector3.zero;
            if(Camera.main)visual.rotation=Camera.main.transform.rotation*Quaternion.Euler(0,0,-7*kick+(combat.PoseLeft>0&&combat.Mode==1?.5f:0));
        }
    }
}
