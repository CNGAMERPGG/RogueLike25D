using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class BossSilkWebInk:MonoBehaviour
    {
        private LineRenderer[] rings=new LineRenderer[3],spokes=new LineRenderer[8];private Vector3 point;private float radius,delay,age;
        public static void Attach(Transform parent,Vector3 center,float reach,float warning)
        {
            var fx=new GameObject("Layered spider silk sigil").AddComponent<BossSilkWebInk>();fx.transform.SetParent(parent,false);fx.point=center;fx.radius=reach;fx.delay=warning;
            for(int i=0;i<3;i++){fx.rings[i]=InkCombatStyle.Line(fx.transform,"Web concentric thread",i==2?InkCombatStyle.Ink:InkCombatStyle.Bone,i==2?.19f:.085f,65);fx.rings[i].sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");}
            for(int i=0;i<8;i++){fx.spokes[i]=InkCombatStyle.Line(fx.transform,"Web radial needle",new Color(.78f,.30f,.17f),.09f,3);fx.spokes[i].sharedMaterial=fx.rings[0].sharedMaterial;}
        }
        private void Update()
        {
            if(Time.deltaTime<=0||Time.timeScale<=0||PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;bool burst=age>=delay;float pulse=burst?1:.4f+.4f*Mathf.Clamp01(age/Mathf.Max(.01f,delay));
            for(int j=0;j<3;j++){var color=j==2?InkCombatStyle.Ink:InkCombatStyle.Bone;color.a=pulse;rings[j].startColor=rings[j].endColor=color;for(int i=0;i<65;i++){float a=i/64f*Mathf.PI*2;float r=radius*(j==2?1:(j+1)*.3f)*(1+Mathf.Sin(a*8)*.035f);rings[j].SetPosition(i,point+new Vector3(Mathf.Cos(a)*r,.075f+j*.01f,Mathf.Sin(a)*r));}}
            for(int j=0;j<8;j++){float a=j*Mathf.PI/4;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));for(int i=0;i<3;i++)spokes[j].SetPosition(i,point+d*radius*(.2f+i*.4f)+Vector3.up*(burst&&i==1?.9f*Mathf.Clamp01(1-(age-delay)/.35f):.09f));}
        }
    }
}
