using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // A locked-angle, painted set. The height of each vertex changes its
    // camera depth but never its location in the painting. All figures,
    // shadows, blade trails and hit tests stay in metres on the XZ floor.
    internal sealed class FossilRim : IDisposable
    {
        internal const float Pitch = 30, BodyRadius = .42f;
        const float Width = 1672, Height = 941, Ppm = 50;
        const float HalfX = Width / (2*Ppm), HalfY = Height / (2*Ppm);
        static readonly float SinPitch = Sin(Pitch*Deg2Rad), CosPitch = Cos(Pitch*Deg2Rad);
        internal static readonly Vector3 Spawn = Floor(815,611);
        internal readonly CragBounds Bounds;
        readonly GameObject root;
        readonly Mesh relief;
        readonly Material pigment;
        readonly Vector4[] figures = new Vector4[13];
        static readonly int Figures = Shader.PropertyToID("_Figures");
        static readonly int Count = Shader.PropertyToID("_Count");

        // (u, v) are pixels down from the top-left of the unscaled source.
        internal static Vector3 Floor(float u, float v, float height=0) =>
            new Vector3(u/Ppm-HalfX, height, (HalfY-v/Ppm-height*CosPitch)/SinPitch);

        static readonly Vector3[] Posts = {
            Spawn + new Vector3(1.42f,0,1.46f), Floor(569,506), Floor(1110,503),
            Floor(1090,305), Floor(568,340), Floor(828,205),
            Floor(349,372), Floor(1250,362), Floor(446,586),
            Floor(1200,606), Floor(730,688), Floor(961,682)
        };

        internal static Vector3 Post(int index) => Posts[index];
        internal static Vector3 Enemy(int index) => index == 0 ? Spawn + new Vector3(2.95f,0,3.15f)
            : index == 1 ? Floor(607,535) : Floor(826,244);

        internal FossilRim(Transform parent)
        {
            Vector3[] edge = {
                Floor(85,468), Floor(226,336), Floor(332,245), Floor(460,196), Floor(682,146),
                Floor(964,137), Floor(1110,175), Floor(1348,261), Floor(1490,328),
                Floor(1525,408), Floor(1418,537), Floor(1278,637), Floor(1120,708),
                Floor(980,760), Floor(808,751), Floor(410,635), Floor(230,575), Floor(104,520)
            };
            Vector3[] rocks = { Floor(828,426), Floor(328,486), Floor(1300,468), Floor(470,247) };
            Bounds = new CragBounds(edge, rocks, new[]{2.48f,.72f,.73f,.72f});

            root = new GameObject("枯骨断崖 · Fossil Rim");
            root.transform.SetParent(parent,false);
            var atlas = Resources.Load<Texture2D>("Dojo3D/FossilRim");
            var shader = Resources.Load<Shader>("Dojo3D/FossilPaint");
            if (!atlas || !shader || atlas.width!=Width || atlas.height!=Height)
                throw new InvalidOperationException("Fossil Rim needs the original 1672 x 941 painting and its URP shader.");
            pigment = new Material(shader) { name = "Fossil Rim · painted relief", mainTexture = atlas };
            relief = MakeRelief();
            root.AddComponent<MeshFilter>().sharedMesh = relief;
            var surface = root.AddComponent<MeshRenderer>();
            surface.sharedMaterial = pigment;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        internal void Show(bool enabled) => root.SetActive(enabled);

        static Mesh MakeRelief()
        {
            var points = new List<Vector3>();
            var tex = new List<Vector2>();
            var indices = new List<int>();
            void Point(float u,float v,float h)
            {
                points.Add(Floor(u,v,h));
                tex.Add(new Vector2(u/Width,1-v/Height));
            }
            // The floor is below the contact shadows. Foreground facets write
            // their own depth so a swipe behind a boulder can't paint over it.
            Point(0,0,-.035f); Point(Width,0,-.035f);
            Point(Width,Height,-.035f); Point(0,Height,-.035f);
            indices.AddRange(new[]{0,1,2,0,2,3});
            void Ridge(float u,float v,float top,params (int x,int y,float h)[] contour)
            {
                int k = points.Count;
                Point(u,v,top);
                for(int i=0;i<contour.Length;i++)
                {
                    var p=contour[i];
                    Point(p.x,p.y,p.h);
                    indices.Add(k); indices.Add(k+1+i); indices.Add(k+1+(i+1)%contour.Length);
                }
            }
            Ridge(822,409,1.66f,
                (691,454,.01f),(714,427,.36f),(717,405,.9f),(731,383,1.27f),
                (750,381,1.32f),(765,390,1.19f),(785,337,2.03f),(826,318,2.42f),
                (861,334,2.12f),(876,357,1.79f),(903,357,1.86f),(945,383,1.32f),
                (960,437,.35f),(978,449,.02f),(942,463,.03f),(892,486,.02f),
                (840,481,.02f),(796,499,.01f),(764,479,.01f),(718,465,.01f));
            Ridge(325,479,.56f,(291,494,.02f),(304,460,.7f),(325,453,.91f),
                (344,462,.68f),(358,488,.24f),(342,505,.02f),(307,504,.02f));
            Ridge(464,234,.57f,(422,251,.02f),(440,220,.65f),(462,210,.88f),
                (485,216,.72f),(502,244,.15f),(474,254,.02f),(442,257,.02f));
            Ridge(1302,464,.57f,(1266,478,.02f),(1280,447,.60f),(1300,436,.92f),
                (1320,444,.69f),(1336,470,.19f),(1314,482,.02f),(1284,485,.02f));
            var mesh = new Mesh { name = "Fossil Rim · floor and rock faces" };
            mesh.SetVertices(points);
            mesh.SetUVs(0,tex);
            mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Vector4 Focus(Vector3 pos)
        {
            // Project a small reveal around figures behind the rock face.
            return new Vector4(pos.x, pos.z*SinPitch + (pos.y+1)*CosPitch, pos.z, 0);
        }

        internal void Frame(Camera view, Vector3 hero, DojoTargets targets, float k, ref Vector3 focus)
        {
            // A normal 16:9 window sees the complete arena. Only pan on the
            // cropped axis on unusually wide or narrow displays.
            view.orthographicSize = Min(HalfY,HalfX / view.aspect);
            float span = view.orthographicSize;
            float dx = Max(0,HalfX-span*view.aspect), dy = Max(0,HalfY-span);
            var center = new Vector3(Clamp(hero.x,-dx,dx),0,Clamp(hero.z,-dy/SinPitch,dy/SinPitch));
            focus = Vector3.Lerp(focus,center,k);
            focus.x = Clamp(focus.x,-dx,dx);
            focus.z = Clamp(focus.z,-dy/SinPitch,dy/SinPitch);
            var offset = hero-focus;
            float limitX = span*view.aspect*.82f;
            focus.x += offset.x - Clamp(offset.x,-limitX,limitX);
            focus.x = Clamp(focus.x,-dx,dx);
            float y = Vector3.Dot(hero-focus,view.transform.up);
            focus.y += (y-Clamp(y,-span*.78f,span*.64f))/CosPitch;
            view.transform.position = focus-view.transform.forward*30;
            figures[0] = Focus(hero);
            for (int i=0; i<targets.Count; i++)
                figures[i+1] = Focus(targets.Center(i)-Vector3.up*1.13f);
            pigment.SetVectorArray(Figures,figures);
            pigment.SetInteger(Count,1+targets.Count);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(relief);
            UnityEngine.Object.Destroy(pigment);
            UnityEngine.Object.Destroy(root);
        }
    }
}
