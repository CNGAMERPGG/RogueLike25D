using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    public sealed class CombatEchoVisual:MonoBehaviour
    {
        public const float TravelSeconds=.32f, WindupSeconds=.22f;
        private float age,waiting,transit;private bool released;private SpriteRenderer[] sprites;
        private AbilitySystemComponent owner;private Vector3 start,destination;private SortingGroup group;
        public bool Arrived=>transit>=TravelSeconds;
        public bool Released=>released;
        public Vector3 Destination=>destination;
        public static CombatEchoVisual Spawn(AbilitySystemComponent owner,Vector3 point)
        {
            var root=new GameObject("Ash echo silhouette",typeof(SortingGroup));root.transform.position=point;
            var echo=root.AddComponent<CombatEchoVisual>();echo.owner=owner;echo.group=root.GetComponent<SortingGroup>();echo.group.sortingOrder=Mathf.RoundToInt(-point.z*100)+1;
            echo.start=echo.destination=point;echo.transit=TravelSeconds;
            var parts=new System.Collections.Generic.List<SpriteRenderer>();Vector3 offset=point-owner.transform.position;
            foreach(var source in owner.GetComponentsInChildren<SpriteRenderer>())
            {
                if(!source.enabled||!source.sprite)continue;
                var child=new GameObject(source.name,typeof(SpriteRenderer));child.transform.SetParent(root.transform);
                child.transform.SetPositionAndRotation(source.transform.position+offset,source.transform.rotation);child.transform.localScale=source.transform.lossyScale;
                var sprite=child.GetComponent<SpriteRenderer>();sprite.sprite=source.sprite;sprite.sharedMaterial=source.sharedMaterial;sprite.sortingOrder=source.sortingOrder;sprite.flipX=source.flipX;sprite.flipY=source.flipY;sprite.color=new Color(.57f,.67f,.73f,.52f);parts.Add(sprite);
            }
            echo.sprites=parts.ToArray();return echo;
        }
        public void MoveTo(Vector3 point){start=transform.position;destination=point;transit=0;}
        public void Release(){released=true;age=0;}
        private void Update()
        {
            if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            if(!owner||!owner.gameObject.activeInHierarchy||owner.Model==null||owner.Model.Tags.Has("State.Dead")){Destroy(gameObject);return;}
            if(!released)
            {
                waiting+=Time.deltaTime;if(waiting>=2){Destroy(gameObject);return;}
                transit=Mathf.Min(TravelSeconds,transit+Time.deltaTime);
                transform.position=Vector3.Lerp(start,destination,Mathf.SmoothStep(0,1,transit/TravelSeconds));
                group.sortingOrder=Mathf.RoundToInt(-transform.position.z*100)+1;
            }
            else age+=Time.deltaTime;
            foreach(var sprite in sprites)if(sprite)sprite.color=new Color(.57f,.67f,.73f,.52f*Mathf.Clamp01(1-age/.48f));
            if(age>=.48f)Destroy(gameObject);
        }
    }
}
