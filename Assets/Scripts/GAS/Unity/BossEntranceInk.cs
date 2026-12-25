using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class BossEntranceInk:MonoBehaviour
    {
        private readonly LineRenderer[] circles=new LineRenderer[3],rays=new LineRenderer[12];private Vector3 center;private float age,fade=-1;
        public static BossEntranceInk Spawn(Vector3 point)
        {
            var fx=new GameObject("Eclipse arrival ink iris").AddComponent<BossEntranceInk>();fx.center=point;
            for(int i=0;i<3;i++)fx.circles[i]=fx.Line("Arrival moon ring",i==0?InkCombatStyle.Ink:i==1?InkCombatStyle.Bone:new Color(.67f,.28f,.18f),i==0?.24f:.12f,97);
            for(int i=0;i<12;i++)fx.rays[i]=fx.Line("Torn eclipse spoke",i%2==0?InkCombatStyle.Ink:InkCombatStyle.Bone,.14f,5);return fx;
        }
        private LineRenderer Line(string name,Color color,float width,int count){var l=InkCombatStyle.Line(transform,name,color,width,count);l.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");return l;}
        public void Finish(){fade=0;}
        private void Update()
        {
            if(Time.deltaTime<=0||Time.timeScale<=0||PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;if(fade>=0)fade+=Time.deltaTime;float opacity=fade<0?1:Mathf.Clamp01(1-fade/.65f),radius=Mathf.Lerp(2,17,Mathf.SmoothStep(0,1,Mathf.Clamp01(age/3.1f)));
            for(int j=0;j<3;j++){var color=j==0?InkCombatStyle.Ink:j==1?InkCombatStyle.Bone:new Color(.67f,.28f,.18f);color.a=opacity*(j==0?.78f:.7f);circles[j].startColor=circles[j].endColor=color;for(int i=0;i<=96;i++){float a=i/96f*Mathf.PI*2;float r=radius+j*.32f+Mathf.Sin(a*12+age)*.08f;circles[j].SetPosition(i,center+new Vector3(Mathf.Cos(a)*r,.08f+j*.01f,Mathf.Sin(a)*r));}}
            for(int j=0;j<12;j++){var color=j%2==0?InkCombatStyle.Ink:InkCombatStyle.Bone;color.a=opacity*.75f;rays[j].startColor=rays[j].endColor=color;float a=j*Mathf.PI/6+age*.07f;for(int i=0;i<5;i++){float r=radius*(.75f+i*.09f);rays[j].SetPosition(i,center+new Vector3(Mathf.Cos(a+i*.012f)*r,.1f,Mathf.Sin(a+i*.012f)*r));}}
            if(fade>.65f)Destroy(gameObject);
        }
    }
}
