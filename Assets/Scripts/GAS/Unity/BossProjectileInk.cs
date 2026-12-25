using UnityEngine;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(50)]public sealed class BossProjectileInk:MonoBehaviour
    {
        private LineRenderer edge,core,tail;private GASProjectile shot;private float age;
        public bool Visible=>core&&core.enabled;public bool Lance{get;private set;}
        private void Awake()
        {
            shot=GetComponent<GASProjectile>();Lance=shot&&shot.AbilityId==SpiderBossCombat.Ids[0];var body=GetComponent<MeshRenderer>();if(body)body.enabled=false;
            edge=InkCombatStyle.Line(transform,Lance?"Moon lance ink silhouette":"Moon crescent ink silhouette",InkCombatStyle.Ink,Lance?.14f:.13f,Lance?5:25);
            core=InkCombatStyle.Line(transform,Lance?"Ivory lance stroke":"Ivory crescent stroke",InkCombatStyle.Bone,Lance?.065f:.065f,Lance?5:25);
            tail=InkCombatStyle.Line(transform,"Blood ink projectile thread",new Color(.77f,.33f,.22f),Lance?.11f:.08f,4);
            foreach(var line in new[]{edge,core,tail}){line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.sortingOrder=15;}
            var trail=GetComponent<TrailRenderer>();if(trail){trail.startWidth=Lance?.19f:.14f;trail.time=Lance?.14f:.18f;trail.startColor=InkCombatStyle.Bone;}
        }
        private void LateUpdate()
        {
            if(!shot||shot.Disarmed)return;if(Time.timeScale>0&&!PlayerProgression.ChoiceOpen)age+=Time.deltaTime;var camera=Camera.main;var right=camera?camera.transform.right:Vector3.right;var up=camera?camera.transform.up:Vector3.up;var p=transform.position;
            if(Lance)
            {
                var d=shot.Direction;var side=Vector3.Cross(Vector3.up,d).normalized;
                var points=new[]{p+d*.4f,p-d*.1f+side*.14f,p-d*.6f,p-d*.1f-side*.14f,p+d*.4f};
                for(int i=0;i<5;i++){edge.SetPosition(i,points[i]);core.SetPosition(i,points[i]);}
            }
            else for(int i=0;i<25;i++)
            {
                float a=(-115+230*i/24f+age*75)*Mathf.Deg2Rad;float taper=Mathf.Sin(i/24f*Mathf.PI);float r=.19f+.055f*taper;
                var v=p+right*Mathf.Cos(a)*r+up*Mathf.Sin(a)*r;edge.SetPosition(i,v);core.SetPosition(i,v);
            }
            for(int i=0;i<4;i++)tail.SetPosition(i,p-shot.Direction*(i*(Lance?.22f:.14f)));
        }
    }
}
