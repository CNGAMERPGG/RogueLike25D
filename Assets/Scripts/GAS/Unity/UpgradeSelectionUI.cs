using System.Collections.Generic;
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
        private Canvas canvas;
        private GameObject overlay;
        private Text heading,subtitle;
        private readonly Button[] buttons=new Button[3];
        private readonly Text[] values=new Text[3],hints=new Text[3],activeValues=new Text[3];
        private Font font;
        private bool wasOpen;
        public Button GetButton(UpgradeKind kind)=>buttons[(int)kind];
        public bool Visible=>overlay&&overlay.activeSelf;
        private void Awake(){Build();}
        private void Build()
        {
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},20);
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=1;canvas.sortingOrder=200;
            var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1440,900);scale.matchWidthOrHeight=0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            if(!FindAnyObjectByType<EventSystem>())
            {
                var events=new GameObject("UI Event System",typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var backdrop=Box("Upgrade backdrop",transform,new Color(0.015f,0.025f,0.035f,0.89f));
            backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;backdrop.offsetMin=backdrop.offsetMax=Vector2.zero;
            overlay=backdrop.gameObject;
            var window=Box("Upgrade window",backdrop,new Color(0.055f,0.075f,0.09f,1));window.sizeDelta=new Vector2(1060,520);
            var rule=Box("Gold rule",window,new Color(0.88f,0.7f,0.37f));rule.anchorMin=new Vector2(0,1);rule.anchorMax=new Vector2(1,1);rule.pivot=new Vector2(0.5f,1);rule.sizeDelta=new Vector2(0,4);
            heading=Label(window,"升级！",34,Color.white,new Vector2(0,210),new Vector2(960,52));
            subtitle=Label(window,"选择一项强化，继续战斗",18,new Color(0.7f,0.77f,0.8f),new Vector2(0,162),new Vector2(960,35));
            string[] titles={"伤害提升","攻击范围","攻击频率"};
            string[] icons={"斩","域","速"};
            string[] descriptions={"攻击伤害加成 +20%","刀光长度加成 +15%","拔刀速度加成 +15%"};
            Color[] accents={new Color(1,0.48f,0.36f),new Color(0.35f,0.83f,0.96f),new Color(0.98f,0.8f,0.35f)};
            for(int i=0;i<3;i++)
            {
                var card=Box("Upgrade "+titles[i],window,new Color(0.10f,0.14f,0.17f));card.sizeDelta=new Vector2(316,304);card.anchoredPosition=new Vector2((i-1)*334,-18);
                var button=card.gameObject.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();buttons[i]=button;
                var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.2f,1.2f,1.2f);colors.pressedColor=new Color(0.8f,0.8f,0.8f);colors.disabledColor=new Color(0.45f,0.45f,0.45f);button.colors=colors;
                var stripe=Box("Accent",card,accents[i]);stripe.anchorMin=new Vector2(0,1);stripe.anchorMax=new Vector2(1,1);stripe.pivot=new Vector2(0.5f,1);stripe.sizeDelta=new Vector2(0,3);stripe.GetComponent<Image>().raycastTarget=false;
                Label(card,icons[i],44,accents[i],new Vector2(0,103),new Vector2(270,58));
                Label(card,titles[i],25,Color.white,new Vector2(0,49),new Vector2(290,42));
                Label(card,descriptions[i],17,new Color(0.73f,0.8f,0.83f),new Vector2(0,7),new Vector2(292,34));
                values[i]=Label(card,"",22,accents[i],new Vector2(0,-36),new Vector2(292,42));
                activeValues[i]=Label(card,"",16,accents[i],new Vector2(0,-78),new Vector2(292,34));
                hints[i]=Label(card,(i+1)+"  选择强化",17,new Color(0.88f,0.91f,0.92f),new Vector2(0,-128),new Vector2(292,30));
                var choice=(UpgradeKind)i;button.onClick.AddListener(()=>Select(choice));
            }
            Label(window,"鼠标点击卡片，或按 1 / 2 / 3 选择",16,new Color(0.55f,0.64f,0.69f),new Vector2(0,-229),new Vector2(960,30));
            overlay.SetActive(false);
        }
        private static RectTransform Box(string name,Transform parent,Color color)
        {
            var item=new GameObject(name,typeof(RectTransform),typeof(Image));item.transform.SetParent(parent,false);
            var rect=item.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0.5f,0.5f);
            item.GetComponent<Image>().color=color;return rect;
        }
        private Text Label(Transform parent,string text,int size,Color color,Vector2 position,Vector2 dimensions)
        {
            var item=new GameObject("Text "+text,typeof(RectTransform),typeof(Text));item.transform.SetParent(parent,false);
            var rect=item.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0.5f,0.5f);rect.anchoredPosition=position;rect.sizeDelta=dimensions;
            var label=item.GetComponent<Text>();label.font=font;label.fontSize=size;label.color=color;label.text=text;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;
        }
        private void Update()
        {
            bool open=PlayerProgression.ChoiceOpen;
            overlay.SetActive(open);
            if(!open){wasOpen=false;return;}
            if(!wasOpen&&EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            wasOpen=true;
            if(!canvas.worldCamera)canvas.worldCamera=Camera.main;
            var player=PlayerProgression.ModalOwner;var state=player.State;var sword=player.GetComponent<SwordCombat>();
            heading.text="升级！  Lv."+state.Level;
            subtitle.text=state.PendingChoices>1?"选择一项强化 · 还有 "+state.PendingChoices+" 次选择":"选择一项强化，继续战斗";
            values[0].text=player.SwordDamage.ToString("0.#")+"  →  "+player.NextValue(UpgradeKind.Damage).ToString("0.#")+"  伤害";
            values[1].text=sword.Stats.Reach.ToString("0.00")+"  →  "+player.NextValue(UpgradeKind.Range).ToString("0.00")+"  米";
            values[2].text=sword.Stats.Interval.ToString("0.00")+"s  →  "+player.NextValue(UpgradeKind.AttackSpeed).ToString("0.00")+"s";
            var arc=player.GetComponent<ArcSlashCombat>();
            if(arc){activeValues[0].text="弧光斩 "+arc.Damage.ToString("0.#")+" → "+player.NextArcValue(UpgradeKind.Damage).ToString("0.#");activeValues[1].text="弧光斩 "+arc.Stats.Reach.ToString("0.00")+" → "+player.NextArcValue(UpgradeKind.Range).ToString("0.00")+" 米";activeValues[2].text="主动 CD "+arc.Stats.Cooldown.ToString("0.00")+"s → "+player.NextArcValue(UpgradeKind.AttackSpeed).ToString("0.00")+"s";}
            for(int i=0;i<3;i++){buttons[i].interactable=player.CanChoose((UpgradeKind)i);hints[i].text=buttons[i].interactable?(i+1)+"  选择强化":"已达到上限";}
            var keyboard=Keyboard.current;if(keyboard==null)return;
            if(keyboard.digit1Key.wasPressedThisFrame||keyboard.numpad1Key.wasPressedThisFrame)Select(UpgradeKind.Damage);
            else if(keyboard.digit2Key.wasPressedThisFrame||keyboard.numpad2Key.wasPressedThisFrame)Select(UpgradeKind.Range);
            else if(keyboard.digit3Key.wasPressedThisFrame||keyboard.numpad3Key.wasPressedThisFrame)Select(UpgradeKind.AttackSpeed);
        }
        public void Select(UpgradeKind kind){if(PlayerProgression.ChoiceOpen)PlayerProgression.ModalOwner.Choose(kind);}
        private void OnDestroy(){if(font)Destroy(font);}
    }
}
