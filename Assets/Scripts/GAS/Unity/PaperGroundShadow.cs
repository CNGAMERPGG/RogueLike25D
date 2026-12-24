using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    // Reprojects the actual animated cutout parts along the scene's directional light.
    // No duplicate animator, collision shape or stretched oval is used.
    [DefaultExecutionOrder(150)]
    public sealed class PaperGroundShadow:MonoBehaviour
    {
        private sealed class Part {public SpriteRenderer source;public MeshRenderer renderer;public MeshFilter filter;}
        private readonly List<Part> parts=new List<Part>();private readonly Dictionary<Sprite,Mesh> meshes=new Dictionary<Sprite,Mesh>();
        private Material material;private MaterialPropertyBlock properties;private Light sun;private AbilitySystemComponent actor;private float refresh;
        public Vector3 LightDirection{get;private set;}
        public float GroundY{get;private set;}
        public int VisibleParts{get;private set;}
        public float Opacity{get;private set;}
        public static Vector3 Project(Vector3 point,float ground,Vector3 direction)
        {float h=Mathf.Max(0,point.y-ground);return new Vector3(point.x-direction.x*h/direction.y,ground+.024f,point.z-direction.z*h/direction.y);}
        private void Start()
        {
            actor=GetComponent<AbilitySystemComponent>();var template=Resources.Load<Material>("Gameplay/PaperGroundShadow");
            if(!template){enabled=false;return;}material=new Material(template);properties=new MaterialPropertyBlock();Discover();
        }
        private void Discover()
        {
            sun=RenderSettings.sun;
            if(!sun)foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional&&light.enabled){sun=light;break;}
            foreach(var source in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if(parts.Exists(p=>p.source==source))continue;
                var go=new GameObject("Projected ground shadow",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(source.transform,false);
                var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                parts.Add(new Part{source=source,filter=go.GetComponent<MeshFilter>(),renderer=renderer});
            }
        }
        private void LateUpdate()
        {
            if(!material)return;if((refresh-=Time.unscaledDeltaTime)<=0){refresh=1;Discover();}
            bool alive=actor&&actor.Model!=null&&!actor.Model.Tags.Has("State.Dead");
            bool lit=sun&&sun.enabled&&sun.gameObject.activeInHierarchy&&sun.type==LightType.Directional&&sun.intensity>.01f;
            var direction=lit?sun.transform.forward:Vector3.down;direction.y=Mathf.Min(-.22f,direction.y);direction.Normalize();LightDirection=direction;
            GroundY=transform.position.y;
            float nearest=float.PositiveInfinity;
            foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up*2,Vector3.down,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {if(!hit.collider||hit.collider.GetComponentInParent<AbilitySystemComponent>()||hit.normal.y<.75f||hit.distance>=nearest)continue;nearest=hit.distance;GroundY=hit.point.y;}
            Opacity=lit?Mathf.Clamp(.16f+.12f*sun.intensity,.16f,.34f)*sun.shadowStrength:0;VisibleParts=0;
            foreach(var part in parts)
            {
                if(!part.source||!part.renderer)continue;var source=part.source;bool show=alive&&lit&&Opacity>.001f&&source.enabled&&source.gameObject.activeInHierarchy&&source.sprite;
                part.renderer.enabled=show;if(!show)continue;VisibleParts++;
                if(!meshes.TryGetValue(source.sprite,out var mesh))
                {
                    var sprite=source.sprite;var v=sprite.vertices;var verts=new Vector3[v.Length];for(int i=0;i<v.Length;i++)verts[i]=v[i];
                    var triangle=sprite.triangles;var indices=new int[triangle.Length];for(int i=0;i<indices.Length;i++)indices[i]=triangle[i];
                    mesh=new Mesh{name="Ground shadow sprite "+sprite.name};mesh.vertices=verts;mesh.uv=sprite.uv;mesh.triangles=indices;mesh.bounds=new Bounds(Vector3.zero,Vector3.one*20);meshes.Add(sprite,mesh);
                }
                part.filter.sharedMesh=mesh;properties.Clear();properties.SetTexture("_MainTex",source.sprite.texture);
                properties.SetVector("_LightDirection",direction);properties.SetFloat("_GroundY",GroundY);properties.SetFloat("_Opacity",Opacity*source.color.a);
                properties.SetVector("_Flip",new Vector4(source.flipX?-1:1,source.flipY?-1:1,0,0));part.renderer.SetPropertyBlock(properties);
            }
        }
        private void OnDisable(){foreach(var part in parts)if(part.renderer)part.renderer.enabled=false;}
        private void OnDestroy(){foreach(var part in parts)if(part.renderer)Destroy(part.renderer.gameObject);foreach(var mesh in meshes.Values)if(mesh)Destroy(mesh);if(material)Destroy(material);}
    }
}