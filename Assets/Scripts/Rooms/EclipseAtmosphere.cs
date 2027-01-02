using System.Collections.Generic;
using UnityEngine;

namespace RogueLike25D.Rooms
{
    // The back layer sits below the platform. The veil sits over the stonework
    // but underneath props and the runner. Both use world-space sampling.
    internal sealed class EclipseAtmosphere
    {
        static readonly int GridId=Shader.PropertyToID("_Grid");
        static readonly int Strength=Shader.PropertyToID("_Strength");
        static readonly int Travel=Shader.PropertyToID("_Travel");
        static readonly int Trails=Shader.PropertyToID("_Trails");
        readonly Material abyss, veil;
        readonly Vector4[] marks=new Vector4[6];
        int current;
        bool custom;
        public Vector4 Settings { get; private set; }

        public EclipseAtmosphere(Transform parent,List<Object> owned)
        {
            var shader=Resources.Load<Shader>("EclipseRoom/Atmosphere");
            var quad=new Mesh {
                vertices=new Vector3[] { new(-110000,-48000),new(-110000,48000),new(110000,48000),new(110000,-48000) },
                triangles=new[]{0,1,2,0,2,3}
            };
            owned.Add(quad);
            Material Layer(string label,int order)
            {
                var obj=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(parent,false);
                obj.GetComponent<MeshFilter>().sharedMesh=quad;
                var renderer=obj.GetComponent<MeshRenderer>();
                var mat=new Material(shader);
                owned.Add(mat);
                renderer.sharedMaterial=mat;
                renderer.sortingOrder=order;
                return mat;
            }
            abyss=Layer("Distant vault",-300);
            abyss.EnableKeyword("ABYSS");
            veil=Layer("Moonlight and dust",-125);
            ClearTrails();
        }

        public void Configure(EclipseLayout source)
        {
            custom=source.Custom;
            Fog(default,default,default,default);
            Settings=source.Environment;
            var g=source.Grid;
            var size=new Vector4(g.Columns*EclipseGrid.Dy,g.Rows*EclipseGrid.Dy,
                EclipseGrid.Dy/EclipseGrid.Dx,g.Height*.5f);
            abyss.SetVector(Strength,Settings);
            veil.SetVector(Strength,Settings);
            veil.SetVector(GridId,size);
        }

        public void Fog(Vector4 room,Vector4 next,Vector4 from,Vector4 to)
        {
            veil.SetVector("_Hall",room);
            veil.SetVector("_Next",next);
            veil.SetVector("_From",from);
            veil.SetVector("_To",to);
        }

        public float Brightness(Vector2 delta,int phase)
        {
            float near=Mathf.Clamp01(1-delta.magnitude/270);
            return Settings.y*(.29f+.08f*Mathf.Sin(Time.time*2+phase)+near*.52f);
        }

        public void ClearTrails()
        {
            for(int i=0;i<marks.Length;i++) marks[i].z=-5;
            current=0;
        }

        public void Tick(Vector2 feet,int foot)
        {
            if (Settings.w>0 && foot>=0)
            {
                marks[current]=new Vector4(feet.x+(foot==0 ? 10 : -10),feet.y,Time.time,current);
                current=(current+1)%marks.Length;
            }
            veil.SetVectorArray(Trails,marks);
            var travel=new Vector4(feet.x,feet.y,custom ? 1 : 0);
            abyss.SetVector(Travel,travel);
            veil.SetVector(Travel,travel);
        }
    }
}
