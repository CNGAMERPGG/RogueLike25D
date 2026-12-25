using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class GunnerInkFX:MonoBehaviour
    {
        private LineRenderer[] lines;private float age,life,radius;private Vector3 point,aim;private int kind;
        public static void Flash(Vector3 point,Vector3 aim,float scale=1){Create(point,.6f*scale,.12f,0,aim);}
        public static void Blast(Vector3 point,float radius){Create(point,radius,.45f,1,Vector3.forward);GameAudio.Play(CombatSound.Ultimate,point,.3f);}
        public static void FallingShell(Vector3 point){Create(point,1,.4f,3,Vector3.down);}
        public static void Zone(Vector3 point,float radius,float life){Create(point,radius,life,2,Vector3.forward);}
        public static void Cone(Vector3 point,Vector3 aim,float radius,float degrees){Create(point,radius,.24f,4,aim);var fx=latest;fx.degrees=degrees;}
        private static GunnerInkFX latest;private float degrees;
        private static void Create(Vector3 point,float radius,float life,int kind,Vector3 aim)
        {
            var fx=new GameObject("Gunner "+(kind==0?"muzzle":kind==1?"powder blast":"shell warning")).AddComponent<GunnerInkFX>();latest=fx;fx.point=point;fx.radius=radius;fx.life=life;fx.kind=kind;fx.aim=aim;fx.lines=new LineRenderer[kind==1?10:2];for(int i=0;i<fx.lines.Length;i++){var l=InkCombatStyle.Line(fx.transform,"Ink and bone",i%2==0?InkCombatStyle.Ink:kind==2?InkUI.Rust:InkCombatStyle.Bone,i%2==0?.13f:.07f,kind==3?2:kind==0?5:kind==1&&i>1?3:65);l.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");fx.lines[i]=l;}
        }
        private void Update()
        {
            if(Time.deltaTime<=0||PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;float t=Mathf.Clamp01(age/life);
            for(int j=0;j<lines.Length;j++){var l=lines[j];Color col=j%2==0?InkCombatStyle.Ink:kind==2?InkUI.Rust:InkCombatStyle.Bone;col.a=kind==2?.65f:1-t;l.startColor=l.endColor=col;
                for(int i=0;i<l.positionCount;i++){Vector3 v;if(kind==0){var side=Vector3.Cross(Vector3.up,aim);Vector3[] p={point,point+aim*radius*.6f+side*.12f,point+aim*radius,point+aim*radius*.6f-side*.12f,point};v=p[i];}
                else if(kind==3){v=point+new Vector3(0,7,-3)*(1-t)+new Vector3(0,.65f,-.27f)*i;}
                else if(kind==4){float angle=(-degrees*.5f+degrees*i/(l.positionCount-1))*Mathf.Deg2Rad;var d=Quaternion.AngleAxis(angle*Mathf.Rad2Deg,Vector3.up)*aim;v=point+d*radius*Mathf.Lerp(.25f,1,t)+Vector3.up*(.08f+j*.01f);}
                else if(j<2){float a=i/64f*Mathf.PI*2;float r=radius*(kind==2?1:Mathf.Lerp(.2f,1,t));v=point+new Vector3(Mathf.Cos(a)*r,.06f+j*.01f,Mathf.Sin(a)*r);}
                else{float a=(j-2)*Mathf.PI/4;float r=radius*(.25f+i*.3f)*Mathf.Lerp(.5f,1,t);v=point+new Vector3(Mathf.Cos(a)*r,.1f+Mathf.Sin(t*Mathf.PI)*i*.3f,Mathf.Sin(a)*r);}l.SetPosition(i,v);}}
            if(age>=life)Destroy(gameObject);
        }
    }
}
