using System;using UnityEngine;using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    public enum PlayerCharacter{Swordsman,Gunner}
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]public static class CharacterSession
    {
        public static PlayerCharacter Selected{get;private set;}public static bool Chosen{get;private set;}
        public static bool IsGunner=>Selected==PlayerCharacter.Gunner;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){Selected=PlayerCharacter.Swordsman;Chosen=false;}
        public static bool LegacyTest=>Array.IndexOf(Environment.GetCommandLineArgs(),"-warrior-verify")>=0||Array.IndexOf(Environment.GetCommandLineArgs(),"-restart-verify")>=0;
        public static void Choose(PlayerCharacter character){Selected=character;Chosen=true;}
        public static void RequestSelection(){Chosen=false;}
    }
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]public sealed class CharacterSelection:MonoBehaviour
    {
        private static CharacterSelection instance;private RectTransform root,window;private Font font;private AbilitySystemComponent actor;private bool selecting;public Button[] Buttons{get;}=new Button[2];
        public static bool IsOpen=>instance&&instance.selecting;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){instance=null;}
        private void Awake()
        {
            instance=this;actor=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);font=InkUI.Font();var canvas=InkUI.Canvas(transform,"Choose character",300,out root);var veil=root.gameObject.AddComponent<Image>();veil.color=new Color(.05f,.04f,.03f,.93f);
            window=InkUI.Rect(root,"Character selection",Vector2.zero,new Vector2(850,635));InkUI.Text(window,font,"选择你的猫猫",34,new Vector2(0,251),new Vector2(790,54),InkUI.Gold);
            for(int i=0;i<2;i++)
            {
                var card=InkUI.Frame(window,"Character "+i,new Vector2(i==0?-180:180,23),new Vector2(330,395),out var edge,false,3);edge.color=InkUI.Gold;
                var picture=InkUI.Picture(card,23,new Vector2(0,80),new Vector2(150,150));if(i==1){var lib=Resources.Load<GunnerArtLibrary>("Characters/Gunner/MG/ArtLibrary");if(lib)picture.sprite=lib.portrait;}
                InkUI.Text(card,font,i==0?"煤球 · 剑士":"灰尾 · 枪手",27,new Vector2(0,-18),new Vector2(310,42));
                InkUI.Text(card,font,i==0?"拔刀 · 弧斩 · 疾风位移\n近战吸血与空中连斩":"机枪 · 霰弹 · 连锁炸药桶\n独立弹匣与持续炮击",18,new Vector2(0,-78),new Vector2(300,64));
                var button=InkUI.Frame(card,"Select "+i,new Vector2(0,-154),new Vector2(230,48),out var border,false,2);InkUI.Text(button,font,"开始挑战",23,Vector2.zero,new Vector2(220,44));Buttons[i]=InkUI.Button(button,border);int choice=i;Buttons[i].onClick.AddListener(()=>Choose((PlayerCharacter)choice));
            }
            var trial=InkUI.Frame(window,"Moonwell",new Vector2(0,-237),new Vector2(690,86),out var rim,false,2);
            rim.color=new Color(.47f,.89f,.81f);
            InkUI.Text(trial,font,"月泉神殿   /   兵刃大师闯关",26,new Vector2(0,14),new Vector2(660,38),rim.color);
            InkUI.Text(trial,font,"自由加点    ·    配装选技    ·    十关试炼",16,new Vector2(0,-18),new Vector2(660,28));
            TrialButton=InkUI.Button(trial,rim);
            TrialButton.onClick.AddListener(EnterTrial);
            selecting=!CharacterSession.Chosen&&!CharacterSession.LegacyTest;root.gameObject.SetActive(selecting);if(selecting)Time.timeScale=0;else if(CharacterSession.IsGunner)ApplyGunner();
        }
        private void Update(){if(selecting){float f=Mathf.Min(1,Mathf.Min((root.rect.width-24)/850,(root.rect.height-24)/640));window.localScale=Vector3.one*Mathf.Max(.1f,f);}}
        public void Choose(PlayerCharacter character)
        {
            if(!selecting)return;CharacterSession.Choose(character);selecting=false;root.gameObject.SetActive(false);Time.timeScale=1;actor.GetComponent<PlayerProgression>().SetDebugLevel(1);actor.ResetVitals();if(character==PlayerCharacter.Gunner)ApplyGunner();
        }
        public Button TrialButton { get; private set; }
        public void EnterTrial()
        {
            if(!selecting||!TrialButton.interactable)return;
            TrialButton.interactable=false;
            MoonwellGame.Open();
        }
        private void ApplyGunner()
        {
            var warrior=actor.GetComponent<WarriorCombatController>();warrior.CancelCharge();warrior.enabled=false;var animator=actor.GetComponent<PlayerCombatAnimator>();if(animator)animator.enabled=false;
            var movement=actor.GetComponent<PlayerController25D>();if(movement.paperVisual)movement.paperVisual.gameObject.SetActive(false);
            if(!actor.GetComponent<GunnerCombat>())actor.gameObject.AddComponent<GunnerCombat>();if(!actor.GetComponent<GunnerAnimator>())actor.gameObject.AddComponent<GunnerAnimator>();if(!actor.GetComponent<GunnerCrosshair>())actor.gameObject.AddComponent<GunnerCrosshair>();actor.GetComponent<PlayerDamageFeedback>().RefreshArt();
        }
        private void OnDestroy(){if(instance==this)instance=null;if(root)Destroy(root.gameObject);if(font)Destroy(font);}
    }
}
