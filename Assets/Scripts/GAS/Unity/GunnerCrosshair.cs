using UnityEngine;using UnityEngine.InputSystem;
namespace RogueLike25D.GAS
{
    public sealed class GunnerCrosshair:MonoBehaviour
    {
        private GunnerCombat gun;private RectTransform root,circle;private Canvas canvas;private InkGraphic ring;private bool cursorBefore;
        private void Awake(){gun=GetComponent<GunnerCombat>();cursorBefore=Cursor.visible;canvas=InkUI.Canvas(transform,"Gunner reticle",350,out root);ring=InkUI.Shape(root,"Actual spread circle",Vector2.zero,new Vector2(16,16),InkUI.Cream,InkGraphic.Form.Ring);ring.thickness=1.5f;circle=ring.rectTransform;InkUI.Shape(circle,"Aim centre",Vector2.zero,new Vector2(3,3),InkUI.Rust,InkGraphic.Form.Circle);}
        private void LateUpdate()
        {
            bool visible=gun&&gun.Mode==1&&Application.isFocused&&!gun.Blocked&&Mouse.current!=null&&!GASHud.PointerOverHud();circle.gameObject.SetActive(visible);Cursor.visible=visible?false:cursorBefore;
            if(!visible)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(root,Mouse.current.position.ReadValue(),canvas.worldCamera,out var p);circle.anchoredPosition=p;circle.sizeDelta=Vector2.one*gun.SpreadRadius*2;ring.color=gun.Braced?InkUI.Gold:InkUI.Cream;
        }
        private void OnDestroy(){Cursor.visible=cursorBefore;if(root)Destroy(root.gameObject);}
        private void OnDisable(){Cursor.visible=cursorBefore;}
    }
}
