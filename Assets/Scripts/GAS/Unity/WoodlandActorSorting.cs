using UnityEngine;
using UnityEngine.Rendering;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(180)]
    public sealed class WoodlandActorSorting:MonoBehaviour
    {
        private SortingGroup group;
        private void Awake()
        {
            var paper=GetComponentInChildren<SootPaperAnimator>();
            if(!paper)return;group=paper.GetComponent<SortingGroup>();if(!group)group=paper.gameObject.AddComponent<SortingGroup>();
        }
        private void LateUpdate(){if(group)group.sortingOrder=-Mathf.RoundToInt(transform.position.z*100);}
    }
}
