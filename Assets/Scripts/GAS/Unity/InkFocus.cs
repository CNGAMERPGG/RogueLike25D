using UnityEngine;
using UnityEngine.EventSystems;
namespace RogueLike25D.GAS
{
    public sealed class InkFocus : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
    {
        public InkGraphic border;public Color baseColor=InkUI.Cream,activeColor=InkUI.Gold;public bool selected;private bool hover,focus;
        public void OnPointerEnter(PointerEventData e){hover=true;Refresh();}
        public void OnPointerExit(PointerEventData e){hover=false;Refresh();}
        public void OnSelect(BaseEventData e){focus=true;Refresh();}
        public void OnDeselect(BaseEventData e){focus=false;Refresh();}
        public void Refresh(){if(border)border.color=selected||hover||focus?activeColor:baseColor;}
        private void OnDisable(){hover=focus=false;Refresh();}
    }
}
