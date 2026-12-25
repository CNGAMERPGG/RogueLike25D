using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class BossAssaultInk:MonoBehaviour
    {
        public AbilitySystemComponent Owner{get;private set;}public int Pattern{get;private set;}public bool Visible=>lines!=null&&lines[0]&&lines[0].enabled;
        private LineRenderer[] lines;private float age,fade=-1;private Vector3 center,aim;
        public static BossAssaultInk Spawn(AbilitySystemComponent owner,int pattern,Vector3 point,Vector3 direction)
        {
            var fx=new GameObject("Spider sustained ink ritual "+pattern).AddComponent<BossAssaultInk>();fx.Owner=owner;fx.Pattern=pattern;fx.center=point;fx.aim=direction;fx.lines=new LineRenderer[8];
            for(int i=0;i<8;i++){fx.lines[i]=InkCombatStyle.Line(fx.transform,"Charcoal ivory ritual strand "+i,i%3==0?InkCombatStyle.Ink:i%3==1?InkCombatStyle.Bone:new Color(.72f,.28f,.18f),i%3==0?.23f:.11f,49);fx.lines[i].sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");}return fx;
        }
        public void Finish(){if(fade<0)fade=0;}
        private void Update()
        {
            if(!Owner||Owner.Model==null||Owner.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}if(Time.deltaTime<=0||Time.timeScale<=0||PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;if(fade>=0)fade+=Time.deltaTime;float opacity=fade<0?1:Mathf.Clamp01(1-fade/.35f);
            for(int j=0;j<lines.Length;j++)
            {
                var color=j%3==0?InkCombatStyle.Ink:j%3==1?InkCombatStyle.Bone:new Color(.72f,.28f,.18f);color.a=opacity*(j<3?.72f:.48f);lines[j].startColor=lines[j].endColor=color;
                for(int i=0;i<49;i++)
                {
                    float t=i/48f;Vector3 p;
                    if(j<3){float a=t*Mathf.PI*2;float r=2.6f+j*.24f+Mathf.Sin(age*4+a*8)*.1f;p=center+new Vector3(Mathf.Cos(a)*r,.08f,Mathf.Sin(a)*r);}
                    else if(Pattern==0){float turn=(j-5)*16+Mathf.Sin(age*2.4f)*28;var d=Quaternion.AngleAxis(turn,Vector3.up)*aim;float flow=Mathf.Repeat(age*2+j*.13f,1);float r=1.5f+t*(1.5f+flow*3);p=center+d*r+Vector3.up*(.1f+Mathf.Sin(t*Mathf.PI)*.12f);}
                    else if(Pattern==1){float r=2.5f+Mathf.Repeat(age*1.8f+(j-3)*.35f,2);float a=(-145+290*t+j*17+age*22)*Mathf.Deg2Rad;p=center+new Vector3(Mathf.Cos(a)*r,.1f,Mathf.Sin(a)*r);}
                    else if(Pattern==2){float a=(j-3)*Mathf.PI*2/5;float r=1.7f+t*(3+Mathf.Sin(age*2+j)*.4f);p=center+new Vector3(Mathf.Cos(a)*r,.08f+Mathf.Sin(t*Mathf.PI)*1.1f,Mathf.Sin(a)*r);}
                    else{float a=(-120+240*t+age*100+(j-3)*3)*Mathf.Deg2Rad;float r=7+(j-3)*.28f;p=center+new Vector3(Mathf.Cos(a)*r,.12f,Mathf.Sin(a)*r);}
                    lines[j].SetPosition(i,p);
                }
            }
            if(fade>.35f)Destroy(gameObject);
        }
    }
}
