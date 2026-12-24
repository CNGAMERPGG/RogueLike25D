using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(100)]
    public sealed class UpgradeSelectionUI:MonoBehaviour
    {
        private Canvas canvas;private GameObject overlay;private Font font;
        private Text heading,subtitle,slots;
        private readonly Button[] buttons=new Button[3];
        private readonly Text[] labels=new Text[3],kinds=new Text[3],levels=new Text[3],descriptions=new Text[3];
        private bool openBefore;
        public bool Visible=>overlay&&overlay.activeSelf;
        public Button GetButton(int index)=>buttons[index];
        private void Awake()
        {
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","Arial"},20);
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;canvas.sortingOrder=200;
            var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1440,900);scale.matchWidthOrHeight=0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if(!FindAnyObjectByType<EventSystem>()){var events=new GameObject("UI Event System",typeof(EventSystem));events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();}
            var backdrop=Box("Upgrade backdrop",transform,new Color(0.015f,0.025f,0.035f,0.9f));backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;overlay=backdrop.gameObject;
            var window=Box("Upgrade window",backdrop,new Color(0.05f,0.07f,0.09f));window.sizeDelta=new Vector2(1080,570);
            heading=Label(window,"强化选择",32,Color.white,new Vector2(0,231),new Vector2(980,48));
            subtitle=Label(window,"",17,new Color(0.7f,0.8f,0.85f),new Vector2(0,184),new Vector2(980,38));
            for(int i=0;i<3;i++)
            {
                var card=Box("Choice "+i,window,new Color(0.10f,0.14f,0.18f));card.sizeDelta=new Vector2(320,302);card.anchoredPosition=new Vector2((i-1)*338,-2);
                var button=card.gameObject.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();buttons[i]=button;
                kinds[i]=Label(card,"",16,new Color(0.4f,0.85f,1),new Vector2(0,118),new Vector2(290,30));
                labels[i]=Label(card,"",28,Color.white,new Vector2(0,73),new Vector2(296,45));
                levels[i]=Label(card,"",20,new Color(1,0.8f,0.35f),new Vector2(0,28),new Vector2(290,34));
                descriptions[i]=Label(card,"",18,new Color(0.78f,0.86f,0.9f),new Vector2(0,-39),new Vector2(288,100));
                Label(card,(i+1)+"  选择强化",17,Color.white,new Vector2(0,-119),new Vector2(290,30));
                int index=i;button.onClick.AddListener(()=>Select(index));
            }
            slots=Label(window,"",14,new Color(0.65f,0.74f,0.8f),new Vector2(0,-198),new Vector2(1000,64));
            Label(window,"鼠标点击卡片，或按 1 / 2 / 3 选择；满槽后仅升级已经持有的路线",14,new Color(0.5f,0.64f,0.72f),new Vector2(0,-255),new Vector2(1020,30));
            overlay.SetActive(false);
        }
        private static RectTransform Box(string name,Transform parent,Color color)
        {
            var item=new GameObject(name,typeof(RectTransform),typeof(Image));item.transform.SetParent(parent,false);
            var r=item.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(0.5f,0.5f);item.GetComponent<Image>().color=color;return r;
        }
        private Text Label(Transform parent,string text,int size,Color color,Vector2 point,Vector2 dimensions)
        {
            var item=new GameObject("Text",typeof(RectTransform),typeof(Text));item.transform.SetParent(parent,false);var r=item.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(0.5f,0.5f);r.anchoredPosition=point;r.sizeDelta=dimensions;
            var label=item.GetComponent<Text>();label.font=font;label.fontSize=size;label.text=text;label.color=color;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;
        }
        private void Update()
        {
            bool open=PlayerProgression.ChoiceOpen;overlay.SetActive(open);if(!open){openBefore=false;return;}
            if(!openBefore&&EventSystem.current)EventSystem.current.SetSelectedGameObject(null);openBefore=true;
            var p=PlayerProgression.ModalOwner;heading.text="升级！ Lv."+p.State.Level+"  ·  强化选择";
            subtitle.text="基础属性 "+p.Book.BasicSlots+"/5 槽   ·   技能强化 "+p.Book.SkillSlots+"/5 槽   ·   单卡最高 Lv.5   ·   待选 "+p.State.PendingChoices;
            for(int i=0;i<3;i++)
            {
                bool valid=i<p.Offers.Length;buttons[i].gameObject.SetActive(valid);if(!valid)continue;
                var id=p.Offers[i];int rank=p.Book.Rank(id),skill=WarriorCards.Skill(id);
                kinds[i].text=skill==0?"基础属性":skill==4?"大招强化":"技能 "+skill+" 强化";
                labels[i].text=WarriorCards.Name(id);levels[i].text="Lv."+rank+"  →  Lv."+(rank+1);
                descriptions[i].text=WarriorCards.Description(id,rank);buttons[i].interactable=p.Book.CanUpgrade(id);
            }
            string basic="",special="";foreach(var id in WarriorCards.All)if(p.Book.Rank(id)>0){string entry=WarriorCards.Name(id)+" "+p.Book.Rank(id)+"/5  ";if(WarriorCards.IsBasic(id))basic+=entry;else special+=entry;}
            slots.text="基础："+(basic==""?"尚未选择":basic)+"\n技能："+(special==""?"尚未选择":special);
            var keyboard=Keyboard.current;if(keyboard==null)return;
            if(keyboard.digit1Key.wasPressedThisFrame)Select(0);else if(keyboard.digit2Key.wasPressedThisFrame)Select(1);else if(keyboard.digit3Key.wasPressedThisFrame)Select(2);
        }
        public bool Select(int index){if(!PlayerProgression.ChoiceOpen)return false;var p=PlayerProgression.ModalOwner;return index>=0&&index<p.Offers.Length&&p.ChooseCard(p.Offers[index]);}
        private void OnDestroy(){if(font)Destroy(font);}
    }
}
