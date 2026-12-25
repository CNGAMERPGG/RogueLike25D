using System.Collections.Generic;using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class GunnerBarrelPreview:MonoBehaviour
    {
        private GunnerCombat gun;private readonly List<LineRenderer> lines=new List<LineRenderer>();private int used;
        private LineRenderer Line(int vertices)
        {
            if(used>=lines.Count){var l=InkCombatStyle.Line(transform,"Powder chain preview",InkUI.Gold,.04f,vertices);l.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");lines.Add(l);}var line=lines[used++];line.positionCount=vertices;line.gameObject.SetActive(true);return line;
        }
        private void Circle(Vector3 p,float r){var l=Line(65);for(int i=0;i<65;i++){float a=i*Mathf.PI/32;l.SetPosition(i,p+new Vector3(Mathf.Cos(a)*r,.06f,Mathf.Sin(a)*r));}}
        private void LateUpdate()
        {
            if(!gun)gun=GetComponent<GunnerCombat>();used=0;
            if(gun&&gun.Mode==3&&!CharacterSelection.IsOpen&&!VictoryScreen.IsOpen&&!PlayerProgression.ChoiceOpen)
            {
                bool valid=gun.PreviewBarrelPoint(out var p);Circle(p,gun.BlastRadius);lines[used-1].startColor=lines[used-1].endColor=valid?InkUI.Gold:InkUI.Rust;
                var pending=new Queue<(Vector3 point,float radius)>();pending.Enqueue((p,gun.BlastRadius));var seen=new HashSet<GunnerBarrel>();var barrels=FindObjectsByType<GunnerBarrel>();
                while(pending.Count>0){var source=pending.Dequeue();foreach(var b in barrels)if(b.Owner==gun&&!b.Exploded&&!seen.Contains(b)&&Vector3.Distance(source.point,b.transform.position)<=source.radius&&CombatHurtVolume.ClearTerrain(source.point,b.transform.position)){seen.Add(b);pending.Enqueue((b.transform.position,b.ExplosionRadius));var l=Line(2);l.SetPosition(0,source.point+Vector3.up*.08f);l.SetPosition(1,b.transform.position+Vector3.up*.08f);Circle(b.transform.position,b.ExplosionRadius);}}

            }
            for(int i=used;i<lines.Count;i++)lines[i].gameObject.SetActive(false);
        }
        private void OnDisable(){foreach(var line in lines)if(line)line.gameObject.SetActive(false);}
    }
}
