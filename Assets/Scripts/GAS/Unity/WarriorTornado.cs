using System.Collections.Generic;
using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WarriorTornado:MonoBehaviour
    {
        private AbilitySystemComponent owner;private Vector3 direction;private float damage,travel,age;
        private Material material;private readonly LineRenderer[] rings=new LineRenderer[3];
        private readonly HashSet<AbilitySystemComponent> hit=new HashSet<AbilitySystemComponent>();
        public static WarriorTornado Spawn(AbilitySystemComponent owner,Vector3 direction,float damage,Vector3? originOverride=null)
        {
            var root=new GameObject("Third-cut whirlwind");root.transform.position=(originOverride??owner.transform.position)+direction*0.4f;
            var wind=root.AddComponent<WarriorTornado>();wind.owner=owner;wind.direction=direction;wind.damage=damage;
            wind.material=new Material(Resources.Load<Material>("Gameplay/InkDryBrush"));
            for(int j=0;j<3;j++){var part=new GameObject("Wind spiral "+j,typeof(LineRenderer));part.transform.SetParent(root.transform,false);var line=part.GetComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=49;line.widthMultiplier=.075f;line.numCapVertices=2;line.numCornerVertices=2;line.sharedMaterial=wind.material;line.startColor=j==0?InkCombatStyle.Ink:j==1?InkCombatStyle.Bone:InkCombatStyle.Dust;var end=line.startColor;end.a=0;line.endColor=end;line.widthCurve=new AnimationCurve(new Keyframe(0,.1f),new Keyframe(.35f,1),new Keyframe(1,.2f));wind.rings[j]=line;}
            return wind;
        }
        private void Update()
        {
            if(PlayerProgression.ChoiceOpen)return;
            if(!owner||owner.Model==null||owner.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}
            age+=Time.deltaTime;float step=Mathf.Min(7-travel,9*Time.deltaTime);
            foreach(var wall in Physics.RaycastAll(transform.position+Vector3.up*0.8f,direction,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(wall.collider&&!wall.collider.GetComponentInParent<AbilitySystemComponent>())step=Mathf.Min(step,wall.distance);
            foreach(var victim in AbilitySystemComponent.Actors.ToArray())
            {
                if(!victim||victim==owner||victim.isPlayer==owner.isPlayer||victim.Model==null||victim.Model.Tags.Has("State.Dead")||hit.Contains(victim))continue;
                var delta=victim.transform.position-transform.position;delta.y=0;float along=Mathf.Clamp(Vector3.Dot(delta,direction),0,step);
                if((delta-direction*along).sqrMagnitude>0.95f*0.95f)continue;
                hit.Add(victim);WarriorDamage.Deal(owner,victim,damage,owner.GetComponent<WarriorCombatController>()?.SkillCrit??false);WarriorAirborne.Apply(victim,0.85f);
            }
            transform.position+=direction*step;travel+=step;
            for(int j=0;j<3;j++)for(int i=0;i<=48;i++){float u=(float)i/48,a=u*Mathf.PI*3+age*18+j*2.094f;float r=0.18f+u*0.5f;rings[j].SetPosition(i,new Vector3(Mathf.Cos(a)*r,u*1.5f+0.1f,Mathf.Sin(a)*r));}
            if(travel>=6.99f||step<0.00001f&&Time.deltaTime>0)Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
