using System.Collections.Generic;
using UnityEngine;
namespace RogueLike25D.GAS
{
    // Physical hurt bodies projected onto the ground. Art, triggers and nested actors are excluded.
    public static class CombatHurtVolume
    {
        private static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
        private static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        private static float Segment(Vector2 p,Vector2 a,Vector2 b)
        {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude)));}
        private static bool Owned(Collider c,AbilitySystemComponent a)=>c&&c.enabled&&!c.isTrigger&&c.gameObject.activeInHierarchy&&c.GetComponentInParent<AbilitySystemComponent>()==a;
        private static List<Vector2> Hull(List<Vector2> p)
        {
            p.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));var h=new List<Vector2>();
            foreach(var q in p){while(h.Count>=2&&Cross(h[h.Count-1]-h[h.Count-2],q-h[h.Count-1])<=0)h.RemoveAt(h.Count-1);h.Add(q);}int lower=h.Count;
            for(int i=p.Count-2;i>=0;i--){var q=p[i];while(h.Count>lower&&Cross(h[h.Count-1]-h[h.Count-2],q-h[h.Count-1])<=0)h.RemoveAt(h.Count-1);h.Add(q);}if(h.Count>1)h.RemoveAt(h.Count-1);return h;
        }
        private static float PolygonDistance(Vector2 p,List<Vector2> h)
        {
            if(h.Count==1)return Vector2.Distance(p,h[0]);bool inside=true;float d=float.PositiveInfinity;
            for(int i=0;i<h.Count;i++){var a=h[i];var b=h[(i+1)%h.Count];if(Cross(b-a,p-a)<-.0001f)inside=false;d=Mathf.Min(d,Segment(p,a,b));}return inside?0:d;
        }
        private static void Shape(Collider c,out List<Vector2> polygon,out float round)
        {
            polygon=new List<Vector2>();round=0;var t=c.transform;var s=t.lossyScale;s=new Vector3(Mathf.Abs(s.x),Mathf.Abs(s.y),Mathf.Abs(s.z));
            if(c is CharacterController cc){polygon.Add(Flat(t.TransformPoint(cc.center)));round=cc.radius*Mathf.Max(s.x,s.z);return;}
            if(c is SphereCollider sphere){polygon.Add(Flat(t.TransformPoint(sphere.center)));round=sphere.radius*Mathf.Max(s.x,Mathf.Max(s.y,s.z));return;}
            if(c is CapsuleCollider capsule)
            {
                Vector3 axis=capsule.direction==0?Vector3.right:capsule.direction==1?Vector3.up:Vector3.forward;
                float along=capsule.direction==0?s.x:capsule.direction==1?s.y:s.z;
                float across=capsule.direction==0?Mathf.Max(s.y,s.z):capsule.direction==1?Mathf.Max(s.x,s.z):Mathf.Max(s.x,s.y);
                round=capsule.radius*across;var centre=t.TransformPoint(capsule.center);var half=t.TransformDirection(axis)*Mathf.Max(0,capsule.height*along*.5f-round);
                polygon.Add(Flat(centre-half));polygon.Add(Flat(centre+half));return;
            }
            if(c is BoxCollider box){for(int i=0;i<8;i++)polygon.Add(Flat(t.TransformPoint(box.center+Vector3.Scale(box.size*.5f,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)))));}
            else if(c is MeshCollider mesh&&mesh.sharedMesh){foreach(var q in mesh.sharedMesh.vertices)polygon.Add(Flat(t.TransformPoint(q)));}
            else{var b=c.bounds;polygon.Add(Flat(b.min));polygon.Add(new Vector2(b.max.x,b.min.z));polygon.Add(Flat(b.max));polygon.Add(new Vector2(b.min.x,b.max.z));}
            polygon=Hull(polygon);
        }
        private static float Distance(Vector2 p,List<Vector2> h,float r)=>Mathf.Max(0,(h.Count==2?Segment(p,h[0],h[1]):PolygonDistance(p,h))-r);
        public static float DistanceXZ(AbilitySystemComponent actor,Vector3 point)
        {
            float d=float.PositiveInfinity;if(!actor)return d;
            foreach(var c in actor.GetComponentsInChildren<Collider>())if(Owned(c,actor)){Shape(c,out var h,out float r);d=Mathf.Min(d,Distance(Flat(point),h,r));}return d;
        }
        public static bool Circle(AbilitySystemComponent actor,Vector3 point,float radius)=>DistanceXZ(actor,point)<=radius+.0001f;
        public static Vector3 ClosestGroundPoint(AbilitySystemComponent actor,Vector3 point)
        {
            var centre=actor.transform.position;var cc=actor.GetComponent<CharacterController>();if(cc)centre=cc.transform.TransformPoint(cc.center);centre.y=point.y;
            var d=centre-point;return d.sqrMagnitude<.0001f?point:point+d.normalized*DistanceXZ(actor,point);
        }
        private static float SectorDistance(Vector2 p,Vector2 origin,Vector2 aim,float reach,float cosine)
        {
            var d=p-origin;if(d.sqrMagnitude<.000001f)return 0;float length=d.magnitude;
            if(Vector2.Dot(d/length,aim)>=cosine)return Mathf.Max(0,length-reach);
            float sine=Mathf.Sqrt(1-cosine*cosine);var side=new Vector2(-aim.y,aim.x);
            return Mathf.Min(Segment(p,origin,origin+(aim*cosine+side*sine)*reach),Segment(p,origin,origin+(aim*cosine-side*sine)*reach));
        }
        public static bool Sector(AbilitySystemComponent actor,Vector3 origin,Vector3 direction,float reach,float degrees)
        {
            if(!Circle(actor,origin,reach))return false;var o=Flat(origin);var aim=Flat(direction).normalized;float c=Mathf.Cos(degrees*.5f*Mathf.Deg2Rad);
            foreach(var body in actor.GetComponentsInChildren<Collider>())if(Owned(body,actor))
            {
                Shape(body,out var h,out float round);foreach(var q in h)if(SectorDistance(q,o,aim,reach,c)<=round+.0001f)return true;
                // Test the wedge boundary against the convex footprint, including wide compound boxes.
                for(int i=0;i<=64;i++){float a=(-degrees*.5f+degrees*i/64)*Mathf.Deg2Rad;var ray=new Vector2(aim.x*Mathf.Cos(a)-aim.y*Mathf.Sin(a),aim.x*Mathf.Sin(a)+aim.y*Mathf.Cos(a));
                    for(int j=0;j<=12;j++)if(Distance(o+ray*(reach*j/12),h,round)<.0001f)return true;}
            }return false;
        }
        public static bool ClearTerrain(Vector3 origin,Vector3 target)
        {
            origin.y=target.y=.85f;var d=target-origin;float length=d.magnitude;if(length<.001f)return true;
            foreach(var hit in Physics.RaycastAll(origin,d/length,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.collider.GetComponentInParent<AbilitySystemComponent>()&&!hit.collider.GetComponentInParent<GunnerBarrel>())return false;return true;
        }
        public static bool Visible(AbilitySystemComponent actor,Vector3 origin)=>ClearTerrain(origin,ClosestGroundPoint(actor,origin));
    }
}
