using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace RogueLike25D.GAS
{
    // Native UI geometry keeps borders and clocks crisp at any window size.
    public sealed class InkGraphic : MaskableGraphic
    {
        public enum Form { Panel, Circle, Ring, Sector, Diamond }
        public Form form;
        private float amount=1;
        public float thickness=3;
        public float Fraction {get=>amount;set{value=Mathf.Clamp01(value);if(Mathf.Abs(amount-value)>0.0001f){amount=value;SetVerticesDirty();}}}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;var c=r.center;
            if(form==Form.Panel||form==Form.Diamond)
            {
                float bx=Mathf.Min(.3f,12/Mathf.Max(.001f,r.width)),by=Mathf.Min(.3f,12/Mathf.Max(.001f,r.height));
                Vector2[] points=form==Form.Diamond?new[]{new Vector2(0,1),new Vector2(1,0),new Vector2(0,-1),new Vector2(-1,0)}:
                    new[]{new Vector2(-1+bx,1),new Vector2(1-bx,1),new Vector2(1,1-by),new Vector2(1,-1+by),new Vector2(1-bx,-1),new Vector2(-1+bx,-1),new Vector2(-1,-1+by),new Vector2(-1,1-by)};
                vh.AddVert(c,color,Vector2.zero);
                foreach(var p in points)vh.AddVert(c+Vector2.Scale(p,r.size*.5f),color,Vector2.zero);
                for(int i=0;i<points.Length;i++)vh.AddTriangle(0,i+1,(i+1)%points.Length+1);
                return;
            }
            if(amount<=0)return;
            float rx=r.width*.5f,ry=r.height*.5f;
            int steps=Mathf.Max(1,Mathf.CeilToInt(96*amount));
            bool ring=form==Form.Ring;
            for(int i=0;i<=steps;i++)
            {
                float angle=(90-360*amount*i/steps)*Mathf.Deg2Rad;var p=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                vh.AddVert(c+new Vector2(p.x*rx,p.y*ry),color,Vector2.zero);
                vh.AddVert(ring?c+new Vector2(p.x*Mathf.Max(0,rx-thickness),p.y*Mathf.Max(0,ry-thickness)):c,color,Vector2.zero);
                if(i>0){int n=i*2;vh.AddTriangle(n-2,n,n+1);vh.AddTriangle(n-2,n+1,n-1);}
            }
        }
    }
    public sealed class InkFocus : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
    {
        public InkGraphic border;public bool selected;private bool hover,focus;
        public void OnPointerEnter(PointerEventData e){hover=true;Refresh();}
        public void OnPointerExit(PointerEventData e){hover=false;Refresh();}
        public void OnSelect(BaseEventData e){focus=true;Refresh();}
        public void OnDeselect(BaseEventData e){focus=false;Refresh();}
        public void Refresh(){if(border)border.color=selected||hover||focus?InkUI.Gold:InkUI.Cream;}
        private void OnDisable(){hover=focus=false;Refresh();}
    }
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class InkUI
    {
        public static readonly Color Cream=new Color(.91f,.83f,.66f),Gold=new Color(1,.75f,.28f),Charcoal=new Color(.105f,.088f,.076f,.98f),Rust=new Color(.72f,.32f,.22f),Muted=new Color(.67f,.61f,.50f);
        private static Sprite[] icons;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){icons=null;}
        public static Sprite Icon(int index)
        {
            if(icons==null)
            {
                var t=Resources.Load<Texture2D>("HUD/warrior-ui-atlas");if(!t)return null;
                icons=new Sprite[25];float w=t.width/5f,h=t.height/5f;
                for(int i=0;i<25;i++)icons[i]=Sprite.Create(t,new Rect((i%5)*w,(4-i/5)*h,w,h),new Vector2(.5f,.5f),100);
            }
            return icons[Mathf.Clamp(index,0,24)];
        }
        public static Canvas Canvas(Transform parent,string name,int order,out RectTransform root)
        {
            root=Rect(parent,name,Vector2.zero,new Vector2(1440,900));root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.sizeDelta=Vector2.zero;
            var canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;canvas.sortingLayerName="HUD";canvas.sortingOrder=order;
            var scale=root.gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1440,900);scale.matchWidthOrHeight=.5f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            if(!Object.FindAnyObjectByType<EventSystem>()){var e=new GameObject("UI Event System",typeof(EventSystem));e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            return canvas;
        }
        public static RectTransform Rect(Transform parent,string name,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        public static RectTransform Anchor(RectTransform r,Vector2 anchor){r.anchorMin=r.anchorMax=anchor;return r;}
        public static InkGraphic Shape(Transform parent,string name,Vector2 pos,Vector2 size,Color color,InkGraphic.Form form=InkGraphic.Form.Panel)
        {var r=Rect(parent,name,pos,size);var g=r.gameObject.AddComponent<InkGraphic>();g.form=form;g.color=color;g.raycastTarget=false;return g;}
        public static RectTransform Frame(Transform parent,string name,Vector2 pos,Vector2 size,out InkGraphic border,bool round=false,float width=2)
        {
            border=Shape(parent,name,pos,size,Cream,round?InkGraphic.Form.Circle:InkGraphic.Form.Panel);
            Shape(border.transform,"Ink face",Vector2.zero,size-Vector2.one*width*2,Charcoal,round?InkGraphic.Form.Circle:InkGraphic.Form.Panel);
            return border.rectTransform;
        }
        public static Text Text(Transform parent,Font font,string value,int size,Vector2 pos,Vector2 dimensions,Color? color=null,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var r=Rect(parent,"Label",pos,dimensions);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=value;t.color=color??Cream;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
        }
        public static Image Picture(Transform parent,int index,Vector2 pos,Vector2 size)
        {var r=Rect(parent,"Icon "+index,pos,size);var i=r.gameObject.AddComponent<Image>();i.sprite=Icon(index);i.preserveAspect=true;i.raycastTarget=false;return i;}
        public static Button Button(RectTransform panel,InkGraphic border)
        {
            border.raycastTarget=true;var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=border;b.transition=Selectable.Transition.None;var f=panel.gameObject.AddComponent<InkFocus>();f.border=border;
            return b;
        }
        public static Font Font()=>UnityEngine.Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Arial"},22);
    }
}
