using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(100)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class UpgradeSelectionUI:MonoBehaviour
    {
        private Canvas canvas;private RectTransform root,window;private GameObject overlay;private Font font,specialFont;private readonly Text[] specialTitles=new Text[3],specialBonuses=new Text[3],specialOwnership=new Text[3];
        private Text heading,hint,basicCount,skillCount,subtitle;
        private readonly Button[] buttons=new Button[3];private readonly GameObject[] rareDecor=new GameObject[3];private readonly InkGraphic[] categoryFace=new InkGraphic[3];public bool SpecialStyleActive(int index)=>rareDecor[index]&&rareDecor[index].activeInHierarchy;
        private readonly Text[] labels=new Text[3],kinds=new Text[3],levels=new Text[3],descriptions=new Text[3],bonuses=new Text[3],ownership=new Text[3];
        private readonly Text[,] specialLines=new Text[3,3];private readonly Image[] icons=new Image[3];private readonly Image[,] slots=new Image[2,5];
        private readonly InkGraphic[,] diamonds=new InkGraphic[3,5],centres=new InkGraphic[3,5];
        private readonly InputAction[] shortcuts=new InputAction[3];
        private static int consumedFrame=-1;
        public static bool ConsumedInputThisFrame=>consumedFrame==Time.frameCount;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetInput(){consumedFrame=-1;}
        private bool openBefore;private int snapshot=-1;private PlayerProgression bound;
        public bool Visible=>overlay&&overlay.activeSelf;
        public RectTransform WindowRect=>window;
        public float BackdropOpacity=>.915f;
        public Button GetButton(int index)=>buttons[index];
        public string CardTitle(int index)=>specialTitles[index].gameObject.activeSelf?specialTitles[index].text:labels[index].text;
        public string CardDescription(int index)=>descriptions[index].gameObject.activeSelf?descriptions[index].text:string.Join("\n",new[]{specialLines[index,0].text,specialLines[index,1].text,specialLines[index,2].text}).TrimEnd();
        public string CardMilestone(int index)=>bonuses[index].text;public string CardOwnership(int index)=>ownership[index].text;
        public bool SlotOccupied(int category,int index)=>slots[category,index].enabled;
        public bool RankMarkerVisible(int card,int rank)=>diamonds[card,rank].gameObject.activeInHierarchy;public Color RankColor(int card,int rank)=>diamonds[card,rank].color;
        private void Awake()
        {
            font=InkUI.Font();specialFont=InkUI.Font();canvas=InkUI.Canvas(transform,"Upgrade canvas",200,out root);
            var backdrop=InkUI.Rect(root,"Black veil",Vector2.zero,Vector2.zero);backdrop.anchorMin=Vector2.zero;backdrop.anchorMax=Vector2.one;
            var veil=backdrop.gameObject.AddComponent<Image>();veil.color=new Color(0,0,0,.915f);overlay=backdrop.gameObject;
            window=InkUI.Rect(backdrop,"Compact choices",Vector2.zero,new Vector2(780,570));
            var pause=InkUI.Frame(window,"Pause",new Vector2(0,252),new Vector2(126,29),out _,false,1);
            InkUI.Text(pause,font,"Ⅱ 已暂停",15,Vector2.zero,new Vector2(120,26));
            heading=InkUI.Text(window,font,"",33,new Vector2(0,203),new Vector2(690,51));
            var sub=InkUI.Frame(window,"Subtitle",new Vector2(0,158),new Vector2(238,30),out _,false,1);
            subtitle=InkUI.Text(sub,font,"选择一项强化",19,Vector2.zero,new Vector2(230,28));
            for(int i=0;i<3;i++)
            {
                var card=InkUI.Frame(window,"Choice "+i,new Vector2((i-1)*240,-35),new Vector2(224,310),out var border,false,2);
                var button=InkUI.Button(card,border);buttons[i]=button;
                var chip=InkUI.Frame(card,"Category",new Vector2(0,153),new Vector2(145,29),out _,false,1);categoryFace[i]=chip.GetChild(0).GetComponent<InkGraphic>();categoryFace[i].color=new Color(.36f,.18f,.12f);
                kinds[i]=InkUI.Text(chip,font,"",17,Vector2.zero,new Vector2(138,28));
                icons[i]=InkUI.Picture(card,4,new Vector2(0,92),new Vector2(106,91));
                labels[i]=InkUI.Text(card,font,"",22,new Vector2(0,40),new Vector2(202,34));
                specialTitles[i]=StableText(card,22,new Vector2(0,40),new Vector2(202,34));specialTitles[i].gameObject.SetActive(false);var badge=InkUI.Shape(card,"Rank label",new Vector2(0,6),new Vector2(130,24),InkUI.Cream);
                levels[i]=InkUI.Text(badge.transform,font,"",15,Vector2.zero,new Vector2(126,24),InkUI.Charcoal);
                descriptions[i]=InkUI.Text(card,font,"",16,new Vector2(0,-33),new Vector2(202,52));
                for(int row=0;row<3;row++){specialLines[i,row]=StableText(card,14,new Vector2(0,-17-20*row),new Vector2(202,20));specialLines[i,row].horizontalOverflow=HorizontalWrapMode.Overflow;specialLines[i,row].gameObject.SetActive(false);}bonuses[i]=InkUI.Text(card,font,"",14,new Vector2(0,-75),new Vector2(204,30),InkUI.Gold);
                ownership[i]=InkUI.Text(card,font,"",13,new Vector2(0,-100),new Vector2(209,25),InkUI.Muted);
                for(int rank=0;rank<5;rank++)
                {
                    diamonds[i,rank]=InkUI.Shape(card,"Rank "+(rank+1),new Vector2((rank-2)*25,-125),new Vector2(15,15),InkUI.Cream,InkGraphic.Form.Diamond);
                    centres[i,rank]=InkUI.Shape(diamonds[i,rank].transform,"Hollow",Vector2.zero,new Vector2(10,10),InkUI.Charcoal,InkGraphic.Form.Diamond);
                }
                var key=InkUI.Shape(card,"Hotkey",new Vector2(0,-153),new Vector2(27,27),InkUI.Cream);InkUI.Text(key.transform,font,(i+1).ToString(),20,Vector2.zero,new Vector2(27,27),InkUI.Charcoal);
                var rare=InkUI.Frame(card,"Rare gold double frame",Vector2.zero,new Vector2(236,322),out var rareBorder,false,3);rareBorder.color=InkUI.Gold;rare.GetChild(0).GetComponent<InkGraphic>().color=new Color(.20f,.095f,.22f,.99f);rare.SetSiblingIndex(1);var inner=InkUI.Frame(rare,"Rare inner edge",Vector2.zero,new Vector2(226,312),out var innerBorder,false,1);innerBorder.color=new Color(.66f,.46f,.20f);inner.GetChild(0).GetComponent<InkGraphic>().color=new Color(.14f,.065f,.17f,.99f);for(int side=-1;side<=1;side+=2)InkUI.Shape(rare,"Rare star",new Vector2(side*101,132),new Vector2(14,23),InkUI.Gold,InkGraphic.Form.Diamond);var rareLabel=StableText(rare,14,new Vector2(0,-129),new Vector2(170,18));rareLabel.text="✦ 精英珍藏 ✦";rareLabel.color=InkUI.Gold;rareDecor[i]=rare.gameObject;rareDecor[i].SetActive(false);specialBonuses[i]=StableText(card,14,new Vector2(0,-82),new Vector2(204,22));specialBonuses[i].color=InkUI.Gold;specialOwnership[i]=StableText(card,13,new Vector2(0,-106),new Vector2(209,20));specialOwnership[i].color=InkUI.Muted;specialBonuses[i].gameObject.SetActive(false);specialOwnership[i].gameObject.SetActive(false);
                int index=i;button.onClick.AddListener(()=>Select(index));
            }
            for(int group=0;group<2;group++)
            {
                var footer=InkUI.Frame(window,group==0?"Owned basic routes":"Owned skill routes",new Vector2(group==0?-182:182,-238),new Vector2(350,40),out _,false,1);
                var label=InkUI.Text(footer,font,"",16,new Vector2(-113,0),new Vector2(112,36));if(group==0)basicCount=label;else skillCount=label;
                for(int j=0;j<5;j++)
                {
                    var slot=InkUI.Frame(footer,"Route slot "+j,new Vector2(-36+j*38,0),new Vector2(33,33),out _,false,1);
                    slots[group,j]=InkUI.Picture(slot,0,Vector2.zero,new Vector2(40,40));
                }
            }
            hint=StableText(window,18,new Vector2(0,-286),new Vector2(700,32));hint.text="选择后继续战斗";
            overlay.SetActive(false);
            for(int i=0;i<3;i++){int index=i;shortcuts[i]=new InputAction("Upgrade choice "+i,InputActionType.Button,"<Keyboard>/"+(i+1));shortcuts[i].performed+=context=>{if(PlayerProgression.ChoiceOpen)Select(index);};shortcuts[i].Enable();}
        }
        private void Update()
        {
            bool open=PlayerProgression.ChoiceOpen;overlay.SetActive(open);if(!open){openBefore=false;snapshot=-1;bound=null;return;}
            // Scale the compact group only when a narrow or unusually short window needs it.
            float fit=Mathf.Min(1,Mathf.Min((root.rect.width-32)/780,(root.rect.height-32)/610));window.localScale=Vector3.one*Mathf.Max(.1f,fit);
            if(!openBefore&&EventSystem.current)EventSystem.current.SetSelectedGameObject(null);openBefore=true;
            var p=PlayerProgression.ModalOwner;
            if(bound!=p||snapshot!=p.ChoiceRevision){Refresh(p);snapshot=p.ChoiceRevision;bound=p;}

        }
        private void Refresh(PlayerProgression p)
        {
            heading.text=(p.EliteSelection?"精英战利品 · Lv.":"升级 · Lv.")+p.State.Level;subtitle.text=p.EliteSelection?"选择特殊强化":"选择一项强化";
            hint.text=p.State.PendingChoices>1?"选择后继续下一项强化（剩余 "+p.State.PendingChoices+"）":"选择后继续战斗";
            for(int i=0;i<3;i++)
            {
                bool valid=i<(p.EliteSelection?p.SpecialOffers.Length:p.Offers.Length);buttons[i].gameObject.SetActive(valid);if(!valid)continue;
                bool rare=p.EliteSelection;rareDecor[i].SetActive(rare);specialBonuses[i].gameObject.SetActive(rare);specialOwnership[i].gameObject.SetActive(rare);bonuses[i].gameObject.SetActive(!rare);ownership[i].gameObject.SetActive(!rare);var focus=buttons[i].GetComponent<InkFocus>();focus.baseColor=rare?InkUI.Gold:InkUI.Cream;focus.activeColor=rare?new Color(1,.94f,.68f):InkUI.Gold;focus.Refresh();categoryFace[i].color=rare?new Color(.43f,.17f,.39f):new Color(.36f,.18f,.12f);if(p.EliteSelection){labels[i].gameObject.SetActive(false);specialTitles[i].gameObject.SetActive(true);descriptions[i].gameObject.SetActive(false);descriptions[i].fontSize=14;descriptions[i].rectTransform.anchoredPosition=new Vector2(0,-36);descriptions[i].rectTransform.sizeDelta=new Vector2(202,64);bonuses[i].rectTransform.anchoredPosition=new Vector2(0,-85);ownership[i].rectTransform.anchoredPosition=new Vector2(0,-106);var special=p.SpecialOffers[i];kinds[i].text=SpecialCards.Evolution(special)?"技能进化":"特殊强化";specialTitles[i].text=SpecialCards.Name(special);levels[i].text="稀有 · 本局唯一";specialTitles[i].color=InkUI.Gold;icons[i].sprite=InkUI.Icon(SpecialCards.Icon(special));GunnerIconGraphic.Replace(icons[i],(int)special>=11,(int)special>=11&&special<=SpecialCard.GunBarrel?(int)special-11:2);descriptions[i].text=(p.Book.IsGunner&&special==SpecialCard.JeweledGauntlet?"暴击伤害+45个百分点\n暴击爆炸范围+15%":SpecialCards.Description(special));var lines=descriptions[i].text.Split('\n');for(int row=0;row<3;row++){specialLines[i,row].text=row<lines.Length?lines[row]:"";specialLines[i,row].gameObject.SetActive(row<lines.Length);}bonuses[i].text=SpecialCards.Evolution(special)?"双路线满级 · 已解锁":"精英专属奖励";ownership[i].text="不占普通升级槽位";specialBonuses[i].text=bonuses[i].text;specialOwnership[i].text=ownership[i].text;ownership[i].color=InkUI.Muted;buttons[i].interactable=p.Book.CanTakeSpecial(special);for(int j=0;j<5;j++)diamonds[i,j].gameObject.SetActive(false);continue;}
                specialTitles[i].gameObject.SetActive(false);labels[i].gameObject.SetActive(true);descriptions[i].gameObject.SetActive(true);for(int row=0;row<3;row++)specialLines[i,row].gameObject.SetActive(false);descriptions[i].fontSize=16;descriptions[i].rectTransform.anchoredPosition=new Vector2(0,-33);descriptions[i].rectTransform.sizeDelta=new Vector2(202,52);bonuses[i].rectTransform.anchoredPosition=new Vector2(0,-75);ownership[i].rectTransform.anchoredPosition=new Vector2(0,-100);var id=p.Offers[i];int rank=p.Book.Rank(id),skill=WarriorCards.Skill(id);
                kinds[i].text=skill==0?"基础属性":skill==4?"大招强化":"技能 "+skill+" 强化";
                labels[i].text=WarriorCards.Name(id);levels[i].text="Lv."+rank+" → Lv."+(rank+1);icons[i].sprite=InkUI.Icon((int)id);GunnerIconGraphic.Replace(icons[i],(int)id>=20,(WarriorCards.Skill(id)-1));
                descriptions[i].text=p.Book.IsGunner&&id==WarriorCard.CooldownReduction?"装填、突围、桶及炮击\n冷却缩减 "+(6*rank)+"% → "+(6*(rank+1))+"%":Describe(id,rank);bonuses[i].text=Milestone(id,rank);
                ownership[i].text=rank>0?"已有路线":"新路线 · 占用1"+(skill==0?"基础":"技能")+"槽";
                ownership[i].color=rank>0?InkUI.Muted:InkUI.Rust;buttons[i].interactable=p.Book.CanUpgrade(id);
                for(int j=0;j<5;j++){int cap=WarriorCards.MaxRank(id);diamonds[i,j].gameObject.SetActive(j<cap);var at=diamonds[i,j].rectTransform.anchoredPosition;at.x=(j-(cap-1)*.5f)*26;diamonds[i,j].rectTransform.anchoredPosition=at;centres[i,j].rectTransform.anchoredPosition=Vector2.zero;diamonds[i,j].color=j==rank?InkUI.Gold:InkUI.Cream;centres[i,j].gameObject.SetActive(j<cap&&j>=rank);}
            }
            basicCount.text="基础 "+p.Book.BasicSlots+"/5";skillCount.text="技能 "+p.Book.SkillSlots+"/5";
            for(int group=0;group<2;group++)
            {
                int n=0;foreach(var id in p.Book.Cards)if(WarriorCards.IsBasic(id)==(group==0)&&p.Book.Rank(id)>0){slots[group,n].sprite=InkUI.Icon((int)id);GunnerIconGraphic.Replace(slots[group,n],(int)id>=20,WarriorCards.Skill(id)-1);n++;}
                while(n<5){GunnerIconGraphic.Replace(slots[group,n],false,0);slots[group,n++].enabled=false;}
            }
        }
        private Text StableText(Transform parent,int size,Vector2 position,Vector2 dimensions){var rect=InkUI.Rect(parent,"Special text",position,dimensions);var text=rect.gameObject.AddComponent<Text>();text.font=specialFont;text.fontSize=size;text.color=InkUI.Cream;text.alignment=TextAnchor.MiddleCenter;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Truncate;text.raycastTarget=false;return text;}private static string Step(float from,float to,string suffix="",string format="0.#")=>from.ToString(format)+suffix+" → "+to.ToString(format)+suffix;
        public static string Describe(WarriorCard id,int rank)
        {
            id=WarriorCards.Normalize(id);if((int)id>=20)return GunnerRules.Description(id,rank);int n=rank+1;
            switch(id)
            {
                case WarriorCard.MoveSpeed:return "基础移速加成\n"+Step(8*rank,8*n,"%");
                case WarriorCard.Regeneration:return "每秒生命回复\n"+Step(.5f+1.5f*rank,.5f+1.5f*n);
                case WarriorCard.MaxHealth:return "基础生命上限 "+Step(120+25*rank,120+25*n)+"\n同时回复25生命";
                case WarriorCard.Armor:return "基础防御力 "+Step(8+6*rank,8+6*n);
                case WarriorCard.Attack:return "基础攻击力 "+Step(12+8*rank,12+8*n);
                case WarriorCard.Lifesteal:return "伤害吸血 "+Step(3*rank,3*n,"%");
                case WarriorCard.CritChance:return "基础暴击率 "+Step(5+7*rank,5+7*n,"%");
                case WarriorCard.CritDamage:return "暴击伤害 "+Step(150+25*rank,150+25*n,"%");
                case WarriorCard.CooldownReduction:return "技能冷却缩减\n"+Step(6*rank,6*n,"%");
                case WarriorCard.BladeDirections:return "方向 "+Step(WarriorRules.DirectionsAtRank(rank),WarriorRules.DirectionsAtRank(n))+"\n距离 "+Step(WarriorRules.BladeBaseReach+.75f*rank,WarriorRules.BladeBaseReach+.75f*n,"米","0.00");
                case WarriorCard.BladeReach:return "拔刀距离 "+Step(WarriorRules.BladeBaseReach+.45f*rank,WarriorRules.BladeBaseReach+.45f*n,"米","0.00");
                case WarriorCard.Rage:return "血怒持续 "+Step(new float[]{6,7,9,11}[rank],new float[]{6,7,9,11}[n],"秒")+"\n移速、吸血、攻速提升";
                case WarriorCard.ArcDamage:return "弧光伤害 "+Step(100f/3*rank,100f/3*n,"%")+"\n流血强度、时长提升";
                case WarriorCard.Charge:return "蓄力时间 "+Step(1.4f/(1+.22f*rank*5/3),1.4f/(1+.22f*n*5/3),"秒","0.00")+"\n满蓄力范围、伤害提升";
                case WarriorCard.Bleed:return "流血伤害加成 "+Step(40*rank,40*n,"%")+"\n持续时间 +1秒";
                case WarriorCard.DashCooldown:return "位移冷却 "+Step(WarriorRules.DashInterval*(1-rank/12f),WarriorRules.DashInterval*(1-n/12f),"秒")+"\n范围与落点伤害提高";
                case WarriorCard.DashBlast:return "落点范围 +20%\n落点伤害 +25%";
                case WarriorCard.Invulnerability:return "无敌持续 "+Step(2+rank*5f/6,2+n*5f/6,"秒");
                case WarriorCard.UltimateDamage:return "大招伤害加成\n"+Step(30*rank,30*n,"%");
                default:return "战意持续 "+Step(rank==0?0:6+.8f*rank,6+.8f*n,"秒")+"\n暂时强化各项属性";
            }
        }
        private static string Milestone(WarriorCard id,int rank)
        {
            id=WarriorCards.Normalize(id);string value=(int)id>=20?(id==WarriorCard.MGMagazine?"装填首击触发破片":id==WarriorCard.SGPellets?"穿透第四名敌人":id==WarriorCard.SGRecoil?"突围后弹芯+1":id==WarriorCard.BarrelPowder?"震荡：增伤30%·5秒":id==WarriorCard.ArtilleryDuration?"炮击返还1次桶充能":""):id==WarriorCard.ArcDamage?"斩击范围 +20%":id==WarriorCard.DashCooldown?"减伤8%/敌·最多40%·3秒":id==WarriorCard.UltimateDamage?"连续释放两次环形斩":"";
            return value==""?"":(rank==WarriorCards.MaxRank(id)-1?"满级：":"Lv."+WarriorCards.MaxRank(id)+"：")+value;
        }
        public bool SpecialDescriptionFits(SpecialCard id){var lines=SpecialCards.Description(id).Split('\n');if(lines.Length>3)return false;var settings=specialLines[0,0].GetGenerationSettings(Vector2.zero);settings.fontSize=14;settings.horizontalOverflow=HorizontalWrapMode.Overflow;settings.verticalOverflow=VerticalWrapMode.Overflow;foreach(var line in lines)if(new TextGenerator().GetPreferredWidth(line,settings)/specialLines[0,0].pixelsPerUnit>202.5f)return false;return true;}public bool SpecialRowsSeparated(){for(int i=0;i<3;i++)for(int row=0;row<3;row++)if(Mathf.Abs(specialLines[i,row].rectTransform.anchoredPosition.y-(-17-20*row))>.01f||specialLines[i,row].text.Contains("\n"))return false;return true;}public bool Select(int index)
        {
            if(!PlayerProgression.ChoiceOpen)return false;var p=PlayerProgression.ModalOwner;
            bool chosen=index>=0&&(p.EliteSelection?index<p.SpecialOffers.Length&&p.ChooseSpecial(p.SpecialOffers[index]):index<p.Offers.Length&&p.ChooseCard(p.Offers[index]));
            if(chosen){consumedFrame=Time.frameCount;if(PlayerProgression.ChoiceOpen){Refresh(p);snapshot=p.ChoiceRevision;}else{overlay.SetActive(false);openBefore=false;}}
            return chosen;
        }
        private void OnEnable(){foreach(var action in shortcuts)action?.Enable();}
        private void OnDisable(){foreach(var action in shortcuts)action?.Disable();}
        private void OnDestroy(){foreach(var action in shortcuts)action?.Dispose();if(root)Destroy(root.gameObject);if(font)Destroy(font);if(specialFont)Destroy(specialFont);}
    }
}
