using UnityEngine;
namespace RogueLike25D.GAS
{
    // Functional anchor/blockout; final appearance is intentionally chosen from concept art later.
    public sealed class BossEncounter:MonoBehaviour
    {
        public AbilitySystemComponent Actor{get;private set;}public Vector3 Center{get;private set;}public bool Defeated=>Actor&&Actor.Model!=null&&Actor.Model.Tags.Has("State.Dead");
        private Material ownedBody;private WoodlandEnvironment world;private bool wasStreaming;private readonly LineRenderer[] bands=new LineRenderer[5];private LineRenderer health;private float age;
        public void Initialize(AbilitySystemComponent actor,Vector3 center)
        {
            Actor=actor;Center=center;ownedBody=GetComponent<Renderer>().sharedMaterial;world=WoodlandEnvironment.Current;if(world){wasStreaming=world.streaming;world.streaming=false;foreach(var prop in world.GetComponentsInChildren<WoodlandProp>())if(Vector3.Distance(prop.transform.position,center)<3.2f)prop.gameObject.SetActive(false);}
            gameObject.AddComponent<BossArenaController>().Initialize(this);for(int i=0;i<5;i++)bands[i]=Line("Unselected boss silhouette",73,i==0?.17f:.055f);health=Line("Boss health",2,.11f);
        }
        private LineRenderer Line(string label,int count,float width){var go=new GameObject(label,typeof(LineRenderer));go.transform.SetParent(transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.positionCount=count;line.widthMultiplier=width;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return line;}
        private void LateUpdate()
        {
            if(!Actor||Actor.Model==null)return;age+=Time.deltaTime;var camera=Camera.main;var right=camera?camera.transform.right:Vector3.right;var up=camera?camera.transform.up:Vector3.up;float fade=Defeated?0:1;
            for(int band=0;band<5;band++){var line=bands[band];var color=band==0?new Color(.12f,.105f,.09f,fade):new Color(.67f,.61f,.45f,fade*.8f);line.startColor=line.endColor=color;for(int i=0;i<73;i++){float angle=i/72f*Mathf.PI*2;var p=Center+up*1.65f+right*(Mathf.Cos(angle)*(1.05f-band*.09f)+Mathf.Sin(angle*3+age*.6f)*.08f)+up*Mathf.Sin(angle)*(1.55f-band*.1f);line.SetPosition(i,p);}}
            health.startColor=health.endColor=new Color(.65f,.25f,.17f,fade);float hp=Actor.Model.Attributes.Get("Health")/Actor.Model.Attributes.Get("MaxHealth");health.SetPosition(0,Center+up*3.65f-right*1.7f);health.SetPosition(1,Center+up*3.65f+right*Mathf.Lerp(-1.7f,1.7f,hp));
        }
        public void RestoreWorldStreaming(){if(world)world.streaming=wasStreaming;}private void OnDestroy(){if(world)world.streaming=wasStreaming;if(ownedBody)Destroy(ownedBody);}
    }
}