using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    public sealed class CombatEchoVisual:MonoBehaviour
    {
        private float age,waiting;private bool released;private SpriteRenderer[] sprites;
        public static CombatEchoVisual Spawn(AbilitySystemComponent owner,Vector3 point)
        {
            var root=new GameObject("Ash echo silhouette",typeof(SortingGroup));root.GetComponent<SortingGroup>().sortingOrder=Mathf.RoundToInt(-point.z*100)+1;var echo=root.AddComponent<CombatEchoVisual>();var parts=new System.Collections.Generic.List<SpriteRenderer>();Vector3 offset=point-owner.transform.position;
            foreach(var source in owner.GetComponentsInChildren<SpriteRenderer>()){if(!source.enabled||!source.sprite)continue;var child=new GameObject(source.name,typeof(SpriteRenderer));child.transform.SetParent(root.transform);child.transform.SetPositionAndRotation(source.transform.position+offset,source.transform.rotation);child.transform.localScale=source.transform.lossyScale;var sprite=child.GetComponent<SpriteRenderer>();sprite.sprite=source.sprite;sprite.sharedMaterial=source.sharedMaterial;sprite.sortingOrder=source.sortingOrder;sprite.flipX=source.flipX;sprite.flipY=source.flipY;sprite.color=new Color(.57f,.67f,.73f,.32f);parts.Add(sprite);}echo.sprites=parts.ToArray();return echo;
        }
        public void Release(){released=true;}
        private void Update(){if(PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;if(!released){waiting+=Time.deltaTime;if(waiting>=1)released=true;}if(released)age+=Time.deltaTime;foreach(var sprite in sprites)if(sprite)sprite.color=new Color(.57f,.67f,.73f,.32f*Mathf.Clamp01(1-age/.48f));if(age>=.48f)Destroy(gameObject);}
    }
}