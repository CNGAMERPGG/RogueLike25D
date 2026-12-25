using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class WarriorTornado:MonoBehaviour
    {
        private AbilitySystemComponent owner;private Vector3 direction;private float damage,travel,age;
        private Material material;private readonly LineRenderer[] rings=new LineRenderer[3];
        private readonly HashSet<AbilitySystemComponent> hit=new HashSet<AbilitySystemComponent>();
        public static WarriorTornado Spawn(AbilitySystemComponent owner,Vector3 direction,float damage,Vector3? originOverride=null)
        {
            direction.y=0;direction=direction.sqrMagnitude>.0001f?direction.normalized:Vector3.forward;
            var root=new GameObject("Third-cut whirlwind");root.transform.position=(originOverride??owner.transform.position)+direction*.4f;
            var wind=root.AddComponent<WarriorTornado>();wind.owner=owner;wind.direction=direction;wind.damage=damage;
            wind.material=new Material(Resources.Load<Material>("Gameplay/InkDryBrush"));
            for(int j=0;j<3;j++){var part=new GameObject("Wind spiral "+j,typeof(LineRenderer));part.transform.SetParent(root.transform,false);var line=part.GetComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=49;line.widthMultiplier=.075f;line.numCapVertices=2;line.numCornerVertices=2;line.sharedMaterial=wind.material;line.startColor=j==0?InkCombatStyle.Ink:j==1?InkCombatStyle.Bone:InkCombatStyle.Dust;var end=line.startColor;end.a=0;line.endColor=end;line.widthCurve=new AnimationCurve(new Keyframe(0,.1f),new Keyframe(.35f,1),new Keyframe(1,.2f));wind.rings[j]=line;}
            return wind;
        }
        private bool Valid(AbilitySystemComponent victim)=>victim&&victim.gameObject.activeInHierarchy&&victim!=owner&&victim.isPlayer!=owner.isPlayer&&victim.Model!=null&&!victim.Model.Tags.Has("State.Dead");
        private bool Entry(AbilitySystemComponent victim,float step,out float distance)
        {
            var delta=victim.transform.position-transform.position;delta.y=0;float along=Vector3.Dot(delta,direction);
            return WhirlwindContact.TryEntry(along,Mathf.Max(0,delta.sqrMagnitude-along*along),step,.95f,out distance);
        }
        private void Update()
        {
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            if(!owner||owner.Model==null||owner.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}
            age+=Time.deltaTime;float step=Mathf.Min(7-travel,9*Time.deltaTime);bool blocked=false;
            foreach(var wall in Physics.RaycastAll(transform.position+Vector3.up*.8f,direction,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(wall.collider&&!wall.collider.GetComponentInParent<AbilitySystemComponent>()){step=Mathf.Min(step,wall.distance);blocked=true;}
            var actors=AbilitySystemComponent.Actors.ToArray();AbilitySystemComponent blocker=null;
            foreach(var victim in actors)
            {
                if(!Valid(victim)||!victim.Model.Tags.Has("State.BlockWhirlwind"))continue;
                if(Entry(victim,step,out float contact)&&(!blocker||contact<step)){step=contact;blocker=victim;blocked=true;}
            }
            foreach(var victim in actors)
            {
                if(!Valid(victim)||hit.Contains(victim)||!Entry(victim,step,out _))continue;
                hit.Add(victim);WarriorDamage.Deal(owner,victim,damage,owner.GetComponent<WarriorCombatController>()?.SkillCrit??false);
                WarriorAirborne.Apply(victim,.85f);
            }
            transform.position+=direction*step;travel+=step;
            for(int j=0;j<3;j++)for(int i=0;i<=48;i++){float u=(float)i/48,a=u*Mathf.PI*3+age*18+j*2.094f;float r=.18f+u*.5f;rings[j].SetPosition(i,new Vector3(Mathf.Cos(a)*r,u*1.5f+.1f,Mathf.Sin(a)*r));}
            if(blocked||travel>=6.99f)Destroy(gameObject);
        }
        private void OnDestroy(){if(material)Destroy(material);}
    }
}
