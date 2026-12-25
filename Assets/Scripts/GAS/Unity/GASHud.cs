using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(90)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GASHud:MonoBehaviour
    {
        public static bool ShowDebug;
        private static GASHud instance;
        private AbilitySystemComponent actor;private WarriorCombatController combat;private PlayerProgression progression;
        public string StatusText=>difficulty?difficulty.text:"";private EnemyWaveDirector waves;private Font font;private GUIStyle title,text,small;
        private Canvas canvas;private RectTransform root,content,vitals,dock,charge,summary;
        private Text nameLabel,hpLabel,shieldLabel,timer,difficulty,slotLabel;private Image portraitImage;private readonly Image[] dockPictures=new Image[4];private readonly Text[] ammoLabels=new Text[3];private InkGraphic relayMarker,coreMarker;
        private InkGraphic healthFill,xpFill,chargeFill,shieldFill;private RectTransform hpTrack,buffBar,shieldTrack;
        private readonly InkGraphic[] primary=new InkGraphic[3],special=new InkGraphic[4],buffClock=new InkGraphic[5];
        private readonly RectTransform[] buffs=new RectTransform[5];private readonly float[] buffRemaining=new float[5];
        private readonly Button[] buttons=new Button[4];private readonly InkFocus[] selection=new InkFocus[3];
        private readonly string[] buffTags={"Buff.Warrior.Rage","Buff.Warrior.Invulnerability","Buff.Warrior.Ultimate","Buff.Warrior.WindGuard","Buff.Warrior.BloodEdge"};
        public bool Visible=>content&&content.gameObject.activeSelf;
        public RectTransform ChargeRect=>charge;
        public float HealthFraction=>healthFill?healthFill.Fraction:0;
        public float ExperienceFraction=>xpFill?xpFill.Fraction:0;
        public float PrimaryFraction(int index)=>primary[index].Fraction;
        public float SpecialFraction(int index)=>special[index].Fraction;
        public float BuffFraction(int index)=>buffRemaining[index];
        public bool BuffVisible(int index)=>buffs[index].gameObject.activeSelf;
        public Button GetButton(int index)=>buttons[index];
        public string HealthText=>hpLabel.text;public string ShieldText=>shieldLabel.text;public float ShieldFraction=>shieldFill?shieldFill.Fraction:0;public RectTransform HealthBarRect=>hpTrack;public RectTransform BuffBarRect=>buffBar;public RectTransform BuffRect(int index)=>buffs[index];public bool ShieldInsideHealthBar=>shieldLabel.transform.IsChildOf(hpTrack)&&shieldFill.transform.IsChildOf(hpTrack);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetDebug(){ShowDebug=false;instance=null;}
        public static bool PointerOverHud()=>Mouse.current!=null&&PointerOverHud(Mouse.current.position.ReadValue());
        public static bool PointerOverHud(Vector2 screen)
        {
            if(CharacterSelection.IsOpen||VictoryScreen.IsOpen||PlayerProgression.ChoiceOpen)return true;if(!instance||!instance.Visible)return false;
            var ui=instance;
            return RectTransformUtility.RectangleContainsScreenPoint(ui.vitals,screen,ui.canvas.worldCamera)||RectTransformUtility.RectangleContainsScreenPoint(ui.dock,screen,ui.canvas.worldCamera)||
                (ShowDebug&&screen.x>Screen.width-375);
        }
        private void Awake()
        {
            instance=this;font=InkUI.Font();canvas=InkUI.Canvas(transform,"Compact HUD",100,out root);
            content=InkUI.Rect(root,"Battle HUD",Vector2.zero,Vector2.zero);content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;
            vitals=InkUI.Anchor(InkUI.Rect(content,"Player information",new Vector2(227,-72),new Vector2(418,112)),new Vector2(0,1));
            var portrait=InkUI.Frame(vitals,"Portrait",new Vector2(-157,0),new Vector2(104,104),out _,true);
            portraitImage=InkUI.Picture(portrait,23,new Vector2(0,0),new Vector2(125,125));
            var info=InkUI.Frame(vitals,"Vitals ink",new Vector2(48,0),new Vector2(288,94),out _);
            nameLabel=InkUI.Text(info,font,"",21,new Vector2(0,31),new Vector2(268,30),null,TextAnchor.MiddleLeft);
            var hp=InkUI.Shape(info,"HP track",new Vector2(0,5),new Vector2(268,25),new Color(.19f,.13f,.11f));
            hpTrack=hp.rectTransform;healthFill=InkUI.Shape(hp.transform,"Actual health",Vector2.zero,new Vector2(264,21),InkUI.Rust);shieldTrack=InkUI.Frame(hp.transform,"Blood shield bar",new Vector2(0,-26),new Vector2(268,22),out var shieldBorder,false,2);shieldBorder.color=InkUI.Gold;shieldFill=InkUI.Shape(shieldTrack,"Shield layer",Vector2.zero,new Vector2(0,18),new Color(.58f,.16f,.12f));
            hpLabel=InkUI.Text(hp.transform,font,"",18,Vector2.zero,new Vector2(264,25));
            var xp=InkUI.Shape(vitals,"XP track",new Vector2(48,-47),new Vector2(280,10),InkUI.Charcoal);
            xpFill=InkUI.Shape(xp.transform,"Actual experience",Vector2.zero,new Vector2(274,5),new Color(.34f,.68f,.55f));
            shieldLabel=InkUI.Text(shieldTrack,font,"",18,Vector2.zero,new Vector2(260,22),InkUI.Cream);shieldLabel.fontStyle=FontStyle.Bold;var shieldShadow=shieldLabel.gameObject.AddComponent<Shadow>();shieldShadow.effectColor=new Color(.05f,.02f,.015f,.95f);shieldShadow.effectDistance=new Vector2(1,-1);buffBar=InkUI.Rect(vitals,"Buff strip below vitals",new Vector2(48,-99),new Vector2(280,46));
            for(int i=0;i<buffTags.Length;i++)
            {
                buffs[i]=InkUI.Frame(buffBar,"Buff "+i,new Vector2(-112+i*55,0),new Vector2(46,46),out var buffBorder,true);if(i==3)buffBorder.color=InkUI.Gold;else if(i==4)buffBorder.color=InkUI.Rust;
                InkUI.Picture(buffs[i],i==3?3:i==4?14:20+i,Vector2.zero,new Vector2(54,54));
                buffClock[i]=InkUI.Shape(buffs[i],"Remaining duration",Vector2.zero,new Vector2(40,40),new Color(.06f,.04f,.03f,.69f),InkGraphic.Form.Sector);
            }
            var clock=InkUI.Anchor(InkUI.Frame(content,"Survival time",new Vector2(0,-35),new Vector2(156,46),out _),new Vector2(.5f,1));
            timer=InkUI.Text(clock,font,"00:00",27,Vector2.zero,new Vector2(144,43));
            var diff=InkUI.Anchor(InkUI.Frame(content,"Enemy pressure",new Vector2(-164,-35),new Vector2(294,45),out _),new Vector2(1,1));
            InkUI.Picture(diff,24,new Vector2(-120,0),new Vector2(38,38));difficulty=InkUI.Text(diff,font,"",18,new Vector2(20,0),new Vector2(244,40));
            dock=InkUI.Anchor(InkUI.Rect(content,"Skill dock",new Vector2(0,66),new Vector2(438,104)),new Vector2(.5f,0));
            int[] icons={10,12,15,18};
            for(int i=0;i<4;i++)
            {
                var tile=InkUI.Frame(dock,"Skill "+(i+1),new Vector2(-164+i*108+(i==3?10:0),0),new Vector2(94,94),out var border,i==3,2);
                dockPictures[i]=InkUI.Picture(tile,icons[i],Vector2.zero,new Vector2(105,105));if(i<3){ammoLabels[i]=InkUI.Text(tile,font,"",16,new Vector2(0,-34),new Vector2(85,24));ammoLabels[i].gameObject.SetActive(false);}
                if(i<3){primary[i]=InkUI.Shape(tile,"Normal cooldown",Vector2.zero,new Vector2(72,72),new Color(.03f,.025f,.02f,.76f),InkGraphic.Form.Sector);}
                special[i]=InkUI.Shape(tile,"Special cooldown",Vector2.zero,new Vector2(85,85),InkUI.Rust,InkGraphic.Form.Ring);special[i].thickness=4;
                var key=InkUI.Shape(tile,"Key",new Vector2(-33,35),new Vector2(23,25),InkUI.Cream);
                InkUI.Text(key.transform,font,i<3?(i+1).ToString():"R",18,Vector2.zero,new Vector2(23,25),InkUI.Charcoal);
                buttons[i]=InkUI.Button(tile,border);int index=i;
                buttons[i].onClick.AddListener(()=>{if(!combat||CharacterSelection.IsOpen||VictoryScreen.IsOpen||PlayerProgression.ChoiceOpen)return;if(CharacterSession.IsGunner){var gun=actor.GetComponent<GunnerCombat>();if(index<3)gun.Select(index+1);else gun.TryUltimate();return;}if(index<3)combat.SelectSkill(index+1);else combat.TryUltimate();});
                if(i<3)selection[i]=tile.GetComponent<InkFocus>();
            }
            summary=InkUI.Anchor(InkUI.Frame(content,"Route counts",new Vector2(98,59),new Vector2(158,72),out _),Vector2.zero);
            slotLabel=InkUI.Text(summary,font,"",17,Vector2.zero,new Vector2(140,68),null,TextAnchor.MiddleLeft);
            charge=InkUI.Frame(content,"World following charge",Vector2.zero,new Vector2(102,10),out _,false,1);
            chargeFill=InkUI.Shape(charge,"Charge progress",Vector2.zero,new Vector2(94,4),InkUI.Gold);
        }
        private static void FillBar(InkGraphic fill,float fraction,float width)
        {fraction=Mathf.Clamp01(fraction);fill.Fraction=fraction;fill.rectTransform.sizeDelta=new Vector2(width*fraction,fill.rectTransform.sizeDelta.y);fill.rectTransform.anchoredPosition=new Vector2((fraction-1)*width*.5f,0);}
        private float Clock(WarriorAction action)
        {
            double remaining=combat.Remaining(action);if(remaining<=0)return 0;
            string tag="Cooldown."+WarriorRules.Id(action);float duration=combat.Cooldown(action);
            foreach(var e in actor.Model.ActiveEffects)foreach(var granted in e.GrantedTags)if(granted==tag)duration=e.DurationSeconds;
            return Mathf.Clamp01((float)remaining/Mathf.Max(.001f,duration));
        }
        private void LateUpdate()
        {
            if(!actor)actor=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);
            if(!actor||actor.Model==null){content.gameObject.SetActive(false);return;}
            if(!combat)combat=actor.GetComponent<WarriorCombatController>();if(!progression)progression=actor.GetComponent<PlayerProgression>();
            bool visible=!PlayerProgression.ChoiceOpen&&combat&&progression&&progression.State!=null;content.gameObject.SetActive(visible);if(!visible)return;
            var a=actor.Model.Attributes;nameLabel.text=(CharacterSession.IsGunner?"灰尾枪手   Lv.":"煤球战士   Lv.")+progression.State.Level;
            hpLabel.text=a.Get("Health").ToString("0")+" / "+a.Get("MaxHealth").ToString("0");FillBar(healthFill,a.Get("Health")/Mathf.Max(1,a.Get("MaxHealth")),264);
            float shield=a.Get("Health")>0?a.Get("Shield"):0;shieldLabel.text=shield>0?"护盾 "+Mathf.CeilToInt(shield):"";shieldTrack.gameObject.SetActive(shield>0);hpLabel.rectTransform.anchoredPosition=Vector2.zero;hpLabel.rectTransform.sizeDelta=new Vector2(264,25);FillBar(shieldFill,shield/Mathf.Max(1,a.Get("MaxHealth")),264);var shieldPosition=shieldFill.rectTransform.anchoredPosition;shieldPosition.y=0;shieldFill.rectTransform.anchoredPosition=shieldPosition;
            FillBar(xpFill,progression.State.ExperienceNeeded>0?(float)progression.State.Experience/progression.State.ExperienceNeeded:1,274);
            if(!waves)waves=FindAnyObjectByType<EnemyWaveDirector>();if(waves){int s=Mathf.FloorToInt(waves.Elapsed);timer.text=(s/60).ToString("00")+":"+(s%60).ToString("00");difficulty.text=waves.BossPhaseStarted?BossEncounter.DisplayName+(waves.BossDefeated?" · 已击败":" · 区域封锁"):"难度 "+waves.Difficulty.Tier+"   |   敌人 "+waves.AliveCount;}
            bool alive=!actor.Model.Tags.Has("State.Dead");
            for(int i=0;i<3;i++){primary[i].Fraction=i==2&&combat.AerialReady?0:Clock((WarriorAction)(i*2));special[i].Fraction=Clock((WarriorAction)(i*2+1));selection[i].selected=combat.SelectedSkill==i+1;selection[i].Refresh();buttons[i].interactable=alive;}
            bool ultimateSealed=combat.Book.Has(SpecialCard.BackToBasics);special[3].Fraction=ultimateSealed?1:Clock(WarriorAction.Ultimate);buttons[3].interactable=alive&&!ultimateSealed&&combat.Remaining(WarriorAction.Ultimate)<=0;
            if(CharacterSession.IsGunner)GunnerHud();
            int shown=0;
            for(int i=0;i<buffTags.Length;i++)
            {
                float f=0;foreach(var effect in actor.Model.ActiveEffects)foreach(var tag in effect.GrantedTags)if(tag==(CharacterSession.IsGunner?(i==0?"Buff.Gunner.Relay":i==1?"Buff.Gunner.EmptySprint":""):buffTags[i]))f=Mathf.Max(f,effect.IsInfinite?1:(float)(effect.Remaining(actor.Model.Time)/Mathf.Max(.001f,effect.DurationSeconds)));
                buffs[i].gameObject.SetActive(f>0);buffRemaining[i]=f;buffClock[i].Fraction=1-f;
                if(f>0)buffs[i].anchoredPosition=new Vector2(-112+shown++*55,0);
            }
            slotLabel.text="基础  "+progression.Book.BasicSlots+"/5\n技能  "+progression.Book.SkillSlots+"/5";
            var cam=Camera.main;var world=cam?cam.WorldToScreenPoint(actor.transform.position):Vector3.back;
            charge.gameObject.SetActive(alive&&combat.IsCharging&&world.z>0&&world.x>=0&&world.x<=Screen.width&&world.y>=0&&world.y<=Screen.height);
            if(charge.gameObject.activeSelf){RectTransformUtility.ScreenPointToLocalPointInRectangle(content,world,canvas.worldCamera,out var p);charge.anchoredPosition=p+Vector2.down*17;FillBar(chargeFill,combat.ChargeFraction,94);}
        }
        private void GunnerHud()
        {
            var gun=actor.GetComponent<GunnerCombat>();if(!gun)return;var lib=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");if(lib)portraitImage.sprite=lib.portrait;
            for(int i=0;i<4;i++)GunnerIconGraphic.Replace(dockPictures[i],true,i);
            if(!relayMarker){relayMarker=InkUI.Shape(buttons[0].transform,"Relay qualification",new Vector2(31,31),new Vector2(10,10),InkUI.Gold,InkGraphic.Form.Diamond);coreMarker=InkUI.Shape(buttons[1].transform,"Stored tight core",new Vector2(-31,31),new Vector2(9,9),InkUI.Cream,InkGraphic.Form.Diamond);}
            relayMarker.gameObject.SetActive(gun.RelayReady);if(gun.Mode<3)relayMarker.transform.SetParent(buttons[gun.Mode-1].transform,false);coreMarker.gameObject.SetActive(gun.ExtraCoreReady);
            for(int i=0;i<2;i++){var mag=i==0?gun.Machine:gun.Shotgun;ammoLabels[i].gameObject.SetActive(true);ammoLabels[i].text=mag.Reloading?"↻ "+mag.Remaining.ToString("0.0"):mag.Ammo+"/"+mag.Capacity;primary[i].Fraction=mag.Reloading?mag.Remaining/mag.Duration:1-(float)mag.Ammo/mag.Capacity;special[i].Fraction=i==1?gun.SpecialRemaining/Mathf.Max(.01f,gun.SpecialDuration):0;}
            ammoLabels[2].gameObject.SetActive(true);ammoLabels[2].text=gun.Charges+"/"+GunnerRules.BarrelCapacity(gun.Book);primary[2].Fraction=1-(float)gun.Charges/GunnerRules.BarrelCapacity(gun.Book);special[2].Fraction=gun.Charges<GunnerRules.BarrelCapacity(gun.Book)?1-gun.ChargeProgress:0;special[3].Fraction=gun.ArtilleryRemaining/(35*(1-actor.Model.Attributes.Get("CooldownReduction")));buttons[3].interactable=gun.ArtilleryRemaining<=0&&!VictoryScreen.IsOpen;
        }
        private void Styles()
        {
            if(title!=null)return;
            title=new GUIStyle(GUI.skin.label){font=font,fontSize=18,fontStyle=FontStyle.Bold};text=new GUIStyle(GUI.skin.label){font=font,fontSize=14};small=new GUIStyle(GUI.skin.label){font=font,fontSize=12,wordWrap=true};
        }
        private void OnGUI()
        {
            if(!Visible||!actor||actor.Model==null)return;Styles();GUI.skin.font=font;
            foreach(var enemy in AbilitySystemComponent.Actors)
            {
                if(!enemy||enemy.isPlayer||enemy.Model==null||enemy.Model.Tags.Has("State.Dead")||!Camera.main)continue;var paper=enemy.GetComponent<EnemyPaperAnimator>();var elite=enemy.GetComponent<ElitePaperAnimator>();var p=Camera.main.WorldToScreenPoint(elite?elite.OverheadPoint:paper?paper.OverheadPoint:enemy.transform.position+Vector3.up*1.4f);if(p.z<=0||p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)continue;
                float y=Screen.height-p.y;Fill(new Rect(p.x-33,y,66,6),InkUI.Charcoal);Fill(new Rect(p.x-32,y+1,64*Mathf.Clamp01(enemy.Model.Attributes.Get("Health")/Mathf.Max(1,enemy.Model.Attributes.Get("MaxHealth"))),4),InkUI.Rust);
                if(enemy.Model.Tags.Has("Debuff.Bleeding"))GUI.Label(new Rect(p.x-30,y-23,90,22),"流血",small);
                if(enemy.Model.Tags.Has("State.Airborne"))GUI.Label(new Rect(p.x-30,y+10,90,22),"击飞",small);
            }
            if(actor.Model.Tags.Has("State.Dead")){Fill(new Rect(Screen.width/2f-180,Screen.height/2f-45,360,90),InkUI.Charcoal);GUI.Label(new Rect(Screen.width/2f-160,Screen.height/2f-26,320,70),(CharacterSession.IsGunner?"灰尾已倒下":"煤球已倒下")+"\n按 T 测试恢复，保留本局强化",title);}
            if(ShowDebug)DebugPanel();
        }
        private void DebugPanel()
        {
            Fill(new Rect(Screen.width-362,112,346,Screen.height-240),InkUI.Charcoal);float x=Screen.width-348;
            if(GUI.Button(new Rect(x,123,94,28),"XP +100"))progression.AddExperience(100);
            if(GUI.Button(new Rect(x+100,123,108,28),"XP +1000"))progression.AddExperience(1000);
            if(GUI.Button(new Rect(x+214,123,102,28),"技能就绪"))foreach(WarriorAction action in System.Enum.GetValues(typeof(WarriorAction)))actor.Model.SetCooldownRemaining(WarriorRules.Id(action),0);
            var s=new StringBuilder();foreach(var name in new[]{"MoveSpeed","HealthRegen","MaxHealth","Armor","Attack","Lifesteal","CritChance","CritDamage","CooldownReduction","AttackSpeed"})s.Append(name).Append(": ").Append(actor.Model.Attributes.Get(name).ToString("0.##")).Append('\n');
            GUI.Label(new Rect(x,166,316,Screen.height-320),s.ToString(),small);
        }
        private static void Fill(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        private void OnDestroy(){if(instance==this)instance=null;if(root)Destroy(root.gameObject);if(font)Destroy(font);}
    }
}
