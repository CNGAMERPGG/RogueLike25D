using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace RogueLike25D.GAS
{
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
        {var r=Rect(parent,name,pos,size);r.gameObject.AddComponent<CanvasRenderer>();var g=r.gameObject.AddComponent<InkGraphic>();g.form=form;g.color=color;g.raycastTarget=false;return g;}
        public static RectTransform Frame(Transform parent,string name,Vector2 pos,Vector2 size,out InkGraphic border,bool round=false,float width=2)
        {
            border=Shape(parent,name,pos,size,Cream,round?InkGraphic.Form.Circle:InkGraphic.Form.Panel);
            Shape(border.transform,"Ink face",Vector2.zero,size-Vector2.one*width*2,Charcoal,round?InkGraphic.Form.Circle:InkGraphic.Form.Panel);
            return border.rectTransform;
        }
        public static Text Text(Transform parent,Font font,string value,int size,Vector2 pos,Vector2 dimensions,Color? color=null,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var r=Rect(parent,"Label",pos,dimensions);var t=r.gameObject.AddComponent<InkText>();t.font=font;t.fontSize=size;t.text=value;t.color=color??Cream;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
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
