using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class ProjectileCutBurst:MonoBehaviour
    {
        private float age;private readonly LineRenderer[] strokes=new LineRenderer[3];
        public static void Spawn(Vector3 point)
        {
            var go=new GameObject("Paper projectile cut");go.transform.position=point;var fx=go.AddComponent<ProjectileCutBurst>();var camera=Camera.main;if(camera)go.transform.rotation=camera.transform.rotation;
            for(int i=0;i<3;i++){var line=InkCombatStyle.Line(go.transform,"Cut scratch",i==0?InkCombatStyle.Ink:InkCombatStyle.Bone,i==0?.07f:.035f,2,true);float a=i*1.25f+.3f;var v=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.23f;line.SetPosition(0,-v);line.SetPosition(1,v);fx.strokes[i]=line;}
        }
        private void Update(){if(PlayerProgression.ChoiceOpen)return;age+=Time.deltaTime;foreach(var line in strokes)if(line){var c=line.startColor;c.a=Mathf.Clamp01(1-age/.18f);line.startColor=line.endColor=c;}if(age>=.18f)Destroy(gameObject);}
    }
}