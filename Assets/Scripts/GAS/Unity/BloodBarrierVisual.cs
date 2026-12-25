using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [RequireComponent(typeof(AbilitySystemComponent))]
    [DefaultExecutionOrder(65)]
    public sealed class BloodBarrierVisual:MonoBehaviour
    {
        private Mesh shellMesh;private MeshRenderer shell;private Material shellMaterial;private AbilitySystemComponent actor;private PlayerProgression progression;private Transform inkRoot;
        private LineRenderer outline,blood,paper,foot;private readonly LineRenderer[] strokes=new LineRenderer[4],shards=new LineRenderer[8];
        private LineRenderer[] allLines;private float previousShield,age,pulse,breakAge=1;private bool previouslyOwned;
        public bool Visible=>blood&&blood.enabled;public bool BreakVisible=>shards[0]&&shards[0].enabled;public float HitPulse=>pulse;public float AnimationTime=>age;public float Radius{get;private set;}public int Impacts{get;private set;}public int Breaks{get;private set;}
        private static Color Red=>new Color(.86f,.22f,.17f);
        private void Awake()
        {
            actor=GetComponent<AbilitySystemComponent>();progression=GetComponent<PlayerProgression>();inkRoot=new GameObject("Blood barrier dry ink").transform;inkRoot.SetParent(transform,false);
            var shellObject=new GameObject("Closed blood paper shell",typeof(MeshFilter),typeof(MeshRenderer));shellObject.transform.SetParent(inkRoot,false);shell=shellObject.GetComponent<MeshRenderer>();shellMesh=new Mesh{name="Blood shield silhouette"};shellMesh.vertices=new[]{new Vector3(-1,-1,0),new Vector3(1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0)};shellMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};shellMesh.triangles=new[]{0,2,1,2,3,1};shellMesh.RecalculateBounds();shellObject.GetComponent<MeshFilter>().sharedMesh=shellMesh;shellMaterial=new Material(Resources.Load<Shader>("Gameplay/BloodBarrier"));shell.sharedMaterial=shellMaterial;shell.sortingOrder=11;shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;shell.receiveShadows=false;outline=InkCombatStyle.Line(inkRoot,"Blood barrier charcoal edge",InkCombatStyle.Ink,.115f,97);blood=InkCombatStyle.Line(inkRoot,"Blood barrier red rim",Red,.068f,97);paper=InkCombatStyle.Line(inkRoot,"Blood barrier torn highlight",InkCombatStyle.Bone,.023f,97);foot=InkCombatStyle.Line(inkRoot,"Blood barrier contact seal",Red,.04f,65);
            for(int i=0;i<strokes.Length;i++)strokes[i]=InkCombatStyle.Line(inkRoot,"Blood barrier orbit "+i,i%2==0?Red:InkCombatStyle.Bone,.055f,17);
            for(int i=0;i<shards.Length;i++)shards[i]=InkCombatStyle.Line(inkRoot,"Blood barrier torn shard "+i,i%2==0?Red:InkCombatStyle.Bone,.06f,3);
            allLines=inkRoot.GetComponentsInChildren<LineRenderer>();foreach(var line in allLines){line.sortingOrder=12;line.widthCurve=new AnimationCurve(new Keyframe(0,.3f),new Keyframe(.18f,1),new Keyframe(.82f,.85f),new Keyframe(1,.2f));}Hide();
        }
        public bool ClosedShellVisible=>shell&&shell.enabled;private void Hide(){if(shell)shell.enabled=false;if(allLines==null)return;foreach(var line in allLines)if(line)line.enabled=false;}
        private static void Tint(LineRenderer line,Color color,float opacity){color.a=opacity;line.startColor=line.endColor=color;}
        private void LateUpdate()
        {
            if(!actor||actor.Model==null){Hide();return;}if(!progression)progression=GetComponent<PlayerProgression>();
            bool alive=!actor.Model.Tags.Has("State.Dead"),owned=progression&&progression.Book!=null&&progression.Book.Has(SpecialCard.BloodBarrier);float shield=actor.Model.Attributes.Get("Shield");
            if(!alive||!owned){Hide();previousShield=0;previouslyOwned=owned;breakAge=1;pulse=0;return;}
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            age+=Time.deltaTime;pulse=Mathf.Max(0,pulse-Time.deltaTime*4);breakAge+=Time.deltaTime;
            if(previouslyOwned&&previousShield>shield+.01f){pulse=1;Impacts++;if(shield<=.001f){breakAge=0;Breaks++;}}
            else if(shield>previousShield+.01f){pulse=Mathf.Max(pulse,.65f);breakAge=1;}
            previousShield=shield;previouslyOwned=owned;
            bool active=shield>.001f;shell.enabled=active;outline.enabled=blood.enabled=paper.enabled=foot.enabled=active;foreach(var line in strokes)line.enabled=active;
            float scale=Mathf.Max(.1f,transform.lossyScale.y),fraction=Mathf.Clamp01(shield/Mathf.Max(1,actor.Model.Attributes.Get("MaxHealth")*.3f));Radius=(.63f+.055f*fraction+.035f*pulse)*scale;
            var camera=Camera.main;var right=camera?camera.transform.right:Vector3.right;var up=camera?camera.transform.up:Vector3.up;var facing=camera?-camera.transform.forward:Vector3.back;var center=transform.position+up*(1.04f*scale)+facing*.06f;
            if(active)
            {
                shell.transform.SetPositionAndRotation(center,camera?camera.transform.rotation:Quaternion.identity);shell.transform.localScale=new Vector3(Radius*1.12f/Mathf.Max(.001f,transform.lossyScale.x),1.1f*scale/Mathf.Max(.001f,transform.lossyScale.y),1);shellMaterial.SetFloat("_Phase",age);shellMaterial.SetFloat("_Pulse",pulse);float opacity=.75f+.12f*Mathf.Sin(age*3)+pulse*.13f;outline.widthMultiplier=(.19f+.05f*pulse)*scale;blood.widthMultiplier=(.135f+.035f*pulse)*scale;paper.widthMultiplier=.042f*scale;foot.widthMultiplier=.065f*scale;
                Tint(outline,InkCombatStyle.Ink,.88f);Tint(blood,Red,opacity);Tint(paper,InkCombatStyle.Bone,.63f+.3f*pulse);Tint(foot,Red,.72f);
                for(int i=0;i<97;i++){float a=i/96f*Mathf.PI*2;float rough=1+.012f*Mathf.Sin(a*17+age*1.1f);var q=center+right*(Mathf.Cos(a)*Radius*rough)+up*(Mathf.Sin(a)*1.04f*scale*rough);outline.SetPosition(i,q);blood.SetPosition(i,q+facing*.006f);paper.SetPosition(i,q+facing*.012f+right*.015f*scale);}
                for(int i=0;i<65;i++){float a=i/64f*Mathf.PI*2;foot.SetPosition(i,transform.position+Vector3.up*.055f+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.59f*scale));}
                for(int j=0;j<strokes.Length;j++){var line=strokes[j];line.widthMultiplier=(j%2==0?.08f:.035f)*scale;Tint(line,j%2==0?Red:InkCombatStyle.Bone,.8f);for(int i=0;i<17;i++){float a=j*Mathf.PI*.5f+age*.5f+i/16f*.45f;line.SetPosition(i,center+right*(Mathf.Cos(a)*Radius*1.13f)+up*(Mathf.Sin(a)*1.12f*scale)+facing*.018f);}}
            }
            bool breaking=breakAge<.4f;for(int j=0;j<shards.Length;j++){var line=shards[j];line.enabled=breaking;if(!breaking)continue;float a=j*Mathf.PI*.25f;var direction=right*Mathf.Cos(a)+up*Mathf.Sin(a);var tangent=right*-Mathf.Sin(a)+up*Mathf.Cos(a);var p=center+direction*(.7f+breakAge*1.6f)*scale;line.widthMultiplier=.06f*scale;Tint(line,j%2==0?Red:InkCombatStyle.Bone,1-breakAge/.4f);line.SetPosition(0,p-tangent*.11f*scale);line.SetPosition(1,p+direction*.04f*scale);line.SetPosition(2,p+tangent*.1f*scale);}
        }
        private void OnDisable(){Hide();previousShield=0;previouslyOwned=false;breakAge=1;pulse=0;}
        private void OnDestroy(){if(shellMesh)Destroy(shellMesh);if(shellMaterial)Destroy(shellMaterial);if(inkRoot)Destroy(inkRoot.gameObject);}
    }
}