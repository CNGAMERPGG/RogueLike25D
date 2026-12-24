using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(200)]
    public sealed class WoodlandProp:MonoBehaviour
    {
        public WoodlandLibrary library;public int definitionIndex;
        [SerializeField] private Transform billboard;
        [SerializeField] private SpriteRenderer artwork;
        [SerializeField] private SortingGroup sorting;
        private MaterialPropertyBlock properties;private Camera view;
        public float Fade{get;private set;}=1;
        public WoodlandDefinition Definition=>library.props[definitionIndex];
        public SpriteRenderer Artwork=>artwork;
        public void Configure(WoodlandLibrary data,int index)
        {
            library=data;definitionIndex=index;var definition=Definition;
            gameObject.name=definition.id;gameObject.layer=data.obstacleLayer;
            sorting=GetComponent<SortingGroup>();if(!sorting)sorting=gameObject.AddComponent<SortingGroup>();sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);
            if(!billboard){billboard=new GameObject("Illustrated prop",typeof(SpriteRenderer)).transform;billboard.SetParent(transform,false);}
            billboard.localRotation=Quaternion.Euler(55,0,0);
            artwork=billboard.GetComponent<SpriteRenderer>();artwork.sprite=definition.sprite;artwork.sharedMaterial=definition.material;
            artwork.shadowCastingMode=ShadowCastingMode.Off;artwork.receiveShadows=false;
            if(definition.solid)
            {
                var collider=GetComponent<CapsuleCollider>();if(!collider)collider=gameObject.AddComponent<CapsuleCollider>();
                collider.radius=definition.radius;collider.height=Mathf.Max(definition.blockerHeight,definition.radius*2);
                collider.center=Vector3.up*(collider.height*0.5f);
            }
            if(!transform.Find("Contact shadow"))
            {
                var shadow=new GameObject("Contact shadow",typeof(MeshFilter),typeof(MeshRenderer));shadow.transform.SetParent(transform,false);
                shadow.transform.localPosition=new Vector3(0,0.006f,0.12f);
                shadow.transform.localScale=new Vector3(Mathf.Max(0.4f,definition.sprite.bounds.size.x*0.8f),1,definition.canopy?0.7f:Mathf.Max(0.3f,definition.height*0.4f));
                shadow.GetComponent<MeshFilter>().sharedMesh=data.shadowMesh;
                var renderer=shadow.GetComponent<MeshRenderer>();renderer.sharedMaterial=data.shadow;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            properties=new MaterialPropertyBlock();ApplyFade(1);
        }
        public void SetMirrored(bool value){if(artwork)artwork.flipX=value;}
        private void ApplyFade(float fade)
        {
            Fade=fade;if(!artwork)return;if(properties==null)properties=new MaterialPropertyBlock();
            artwork.GetPropertyBlock(properties);properties.SetFloat("_Fade",fade);artwork.SetPropertyBlock(properties);
        }
        private void LateUpdate()
        {
            if(!artwork||!library)return;if(!view)view=Camera.main;
            if(view)billboard.rotation=view.transform.rotation;
            sorting.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);
            float target=1;var environment=WoodlandEnvironment.Current;
            if(Definition.canopy&&view&&environment&&environment.Player)
            {
                var player=environment.Player.position;var root=view.WorldToViewportPoint(transform.position);
                var point=view.WorldToViewportPoint(player);point.y+=1.0f/(2*view.orthographicSize);
                float width=artwork.sprite.bounds.size.x*transform.lossyScale.x/(2*view.orthographicSize*view.aspect);
                float height=Definition.height*transform.lossyScale.y/(2*view.orthographicSize);
                if(player.z>transform.position.z+0.12f&&Mathf.Abs(point.x-root.x)<width*0.48f&&point.y>root.y+height*0.18f&&point.y<root.y+height)target=0.3f;
            }
            float value=Mathf.MoveTowards(Fade,target,Time.deltaTime*4.5f);if(Mathf.Abs(value-Fade)>0.0001f)ApplyFade(value);
        }
    }
}
