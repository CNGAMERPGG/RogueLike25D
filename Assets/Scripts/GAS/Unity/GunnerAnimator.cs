using UnityEngine;using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(85)]public sealed class GunnerAnimator:MonoBehaviour
    {
        private GunnerCombat combat;private SpriteRenderer sprite;private Transform visual;private SortingGroup sorting;private Vector3 previous;private float gait;private bool preview;private GunnerArtLibrary[] libraries=new GunnerArtLibrary[3];
        public int Facing{get;private set;}public bool Mirrored{get;private set;}public int Pose{get;private set;}public SpriteRenderer MainSprite=>sprite;public GunnerArtLibrary Library=>libraries[Mathf.Clamp(combat.Mode-1,0,2)];
        private void Awake(){combat=GetComponent<GunnerCombat>();for(int i=0;i<3;i++)libraries[i]=Resources.Load<GunnerArtLibrary>("Characters/Gunner/"+new[]{"MG","SG","Barrel"}[i]+"/ArtLibrary");visual=new GameObject("G1 gunner paper",typeof(SpriteRenderer),typeof(SortingGroup)).transform;visual.SetParent(transform,false);sprite=visual.GetComponent<SpriteRenderer>();sorting=visual.GetComponent<SortingGroup>();sprite.shadowCastingMode=ShadowCastingMode.Off;previous=transform.position;}
        public void Preview(int mode,int facing,bool mirrored,int pose){preview=true;combat.Select(mode);Facing=facing;Mirrored=mirrored;Pose=pose;Display();}
        public void ClearPreview(){preview=false;}
        private void Display(){if(!Library||!Library.IsReady)return;sprite.sharedMaterial=Library.material;sprite.sprite=Library.poses[Mathf.Clamp(Pose,0,3)*5+Mathf.Clamp(Facing,0,4)];sprite.flipX=Mirrored;if(Camera.main)visual.rotation=Camera.main.transform.rotation;sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);}
        private void LateUpdate()
        {
            var delta=transform.position-previous;delta.y=0;previous=transform.position;var actor=combat.Actor;if(!actor||actor.Model==null)return;
            if(!preview&&Time.deltaTime>0&&!PlayerProgression.ChoiceOpen&&!CharacterSelection.IsOpen){bool moving=delta.sqrMagnitude>.000001f;var direction=combat.PoseLeft>0?combat.Aim:moving?delta:combat.Aim;SootPaperAnimator.ResolveFacing(new Vector2(direction.x,direction.z),out int face,out bool mirror);Facing=face;Mirrored=mirror;gait+=delta.magnitude*2;var mag=combat.Mode==1?combat.Machine:combat.Shotgun;Pose=combat.Mode<3&&mag.Reloading?3:combat.PoseLeft>0?2:moving&&Mathf.Repeat(gait,1)>.5f?1:0;}
            Display();if(Camera.main&&combat.PoseLeft>0)visual.rotation=Camera.main.transform.rotation*Quaternion.Euler(0,0,combat.Mode==2?-3:1);
        }
    }
}
