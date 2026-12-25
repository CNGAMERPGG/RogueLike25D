using System.Collections.Generic;
using UnityEngine;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ExperienceOrb:MonoBehaviour
    {
        private static readonly List<ExperienceOrb> active=new List<ExperienceOrb>();
        public static IReadOnlyList<ExperienceOrb> Active=>active;
        public int Value{get;private set;}
        public bool Collected{get;private set;}public int GrantedValue{get;private set;}
        private float age,phase;
        private Vector3 landing;
        private Mesh mesh;
        private Material fallbackMaterial;
        private const float MagnetRadius=4f,PickupRadius=0.42f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOrbs(){active.Clear();}
        public static ExperienceOrb Spawn(Vector3 point,int value)
        {
            if(value<=0)return null;
            var item=new GameObject("Experience +"+value);
            var orb=item.AddComponent<ExperienceOrb>();orb.Value=value;
            Vector2 scatter=Random.insideUnitCircle;if(scatter.sqrMagnitude<0.01f)scatter=Vector2.right;
            scatter=scatter.normalized*Random.Range(0.45f,0.65f);
            orb.landing=new Vector3(point.x+scatter.x,0.22f,point.z+scatter.y);
            item.transform.position=orb.landing+Vector3.up*0.4f;orb.phase=Random.value*6.28f;
            orb.BuildVisual();active.Add(orb);return orb;
        }
        private void BuildVisual()
        {
            var gem=new GameObject("XP crystal",typeof(MeshFilter),typeof(MeshRenderer));gem.transform.SetParent(transform,false);gem.transform.localScale=Vector3.one*0.14f;
            mesh=new Mesh{name="Experience crystal"};
            mesh.vertices=new[]{Vector3.up*1.5f,Vector3.right,Vector3.forward,Vector3.left,Vector3.back,Vector3.down};
            mesh.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};mesh.RecalculateNormals();
            gem.GetComponent<MeshFilter>().sharedMesh=mesh;
            var material=Resources.Load<Material>("Gameplay/ExperienceOrb");
            if(!material){fallbackMaterial=GASVisuals.Material(new Color(0.28f,1,0.63f));material=fallbackMaterial;}
            gem.GetComponent<MeshRenderer>().sharedMaterial=material;
            var ring=new GameObject("XP halo",typeof(LineRenderer));ring.transform.SetParent(transform,false);
            var line=ring.GetComponent<LineRenderer>();line.useWorldSpace=false;line.sharedMaterial=material;line.widthMultiplier=0.014f;line.positionCount=25;
            for(int i=0;i<=24;i++){float a=i*Mathf.PI*2/24;line.SetPosition(i,new Vector3(Mathf.Cos(a)*0.2f,-0.12f,Mathf.Sin(a)*0.2f));}
        }
        private void Update()
        {
            if(Collected||PlayerProgression.ChoiceOpen)return;
            age+=Time.deltaTime;
            var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer&&a.Model!=null&&!a.Model.Tags.Has("State.Dead"));
            var receiver=player?player.GetComponent<PlayerProgression>():null;
            float distance=player?Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(player.transform.position.x,player.transform.position.z)):float.PositiveInfinity;
            if(age>0.3f&&receiver&&distance<MagnetRadius)
            {
                transform.position=Vector3.MoveTowards(transform.position,player.transform.position+Vector3.up*0.4f,(5+age*2)*Time.deltaTime);
                TryCollect(receiver);
            }
            else
            {
                float drop=Mathf.Max(0,1-age/0.3f);
                transform.position=landing+Vector3.up*(drop*drop*0.4f+Mathf.Sin(age*3+phase)*0.045f);
            }
            transform.Rotate(0,110*Time.deltaTime,0,Space.World);
        }
        public bool TryCollect(PlayerProgression receiver)
        {
            if(Collected||!receiver||age<0.3f||PlayerProgression.ChoiceOpen)return false;
            var delta=receiver.transform.position-transform.position;delta.y=0;
            if(delta.sqrMagnitude>PickupRadius*PickupRadius)return false;
            var actor=receiver.GetComponent<AbilitySystemComponent>();
            if(actor.Model==null||actor.Model.Tags.Has("State.Dead"))return false;
            Collected=true;
            if(!receiver.TryAddLootExperience(Value,out int granted)){Collected=false;return false;}GrantedValue=granted;
            if(GrantedValue>0)GASVisuals.Text(receiver.transform.position+Vector3.up*2.2f,"+"+GrantedValue+" XP",new Color(0.35f,1,0.65f));
            gameObject.SetActive(false);Destroy(gameObject);return true;
        }
        private void OnDestroy(){active.Remove(this);if(mesh)Destroy(mesh);if(fallbackMaterial)Destroy(fallbackMaterial);}
    }
}
