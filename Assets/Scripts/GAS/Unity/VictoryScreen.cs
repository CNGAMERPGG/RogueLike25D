using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VictoryScreen:MonoBehaviour
    {
        private static VictoryScreen instance;
        private Canvas canvas;private RectTransform root,panel;private Font font;private EnemyWaveDirector waves;private float victoryAge;private bool restarting;
        public static bool IsOpen=>instance&&instance.panel&&instance.panel.gameObject.activeSelf;
        public Button RestartButton{get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){instance=null;}
        private void Awake()
        {
            instance=this;font=InkUI.Font();canvas=InkUI.Canvas(transform,"Victory overlay",250,out root);
            panel=InkUI.Frame(root,"Victory ink panel",Vector2.zero,new Vector2(420,220),out var frame,false,3);frame.color=InkUI.Gold;
            InkUI.Text(panel,font,"蚀月已散",32,new Vector2(0,62),new Vector2(380,46),InkUI.Gold);
            InkUI.Text(panel,font,"已击败蚀月蛛母",20,new Vector2(0,14),new Vector2(370,34));
            var button=InkUI.Frame(panel,"Restart run",new Vector2(0,-58),new Vector2(230,52),out var border,false,2);
            InkUI.Text(button,font,"重新开始",24,Vector2.zero,new Vector2(218,46));RestartButton=InkUI.Button(button,border);RestartButton.onClick.AddListener(Restart);
            panel.gameObject.SetActive(false);
        }
        private void LateUpdate()
        {
            if(!waves)waves=FindAnyObjectByType<EnemyWaveDirector>();
            if(!waves||!waves.BossDefeated){victoryAge=0;if(panel)panel.gameObject.SetActive(false);return;}
            if(!PlayerProgression.ChoiceOpen)victoryAge+=Time.deltaTime;
            if(victoryAge>=.75f&&!PlayerProgression.ChoiceOpen)panel.gameObject.SetActive(true);
        }
        public void Restart()
        {
            if(!IsOpen||restarting)return;restarting=true;RestartButton.interactable=false;
            Time.timeScale=1;GASHud.ShowDebug=false;CharacterSession.RequestSelection();
            // A fresh scene resets the player, progression, enemies, timers, effects and camera together.
            var scene=SceneManager.GetActiveScene();SceneManager.LoadSceneAsync(scene.buildIndex>=0?scene.buildIndex:0,LoadSceneMode.Single);
        }
        private void OnDestroy(){if(instance==this)instance=null;if(root)Destroy(root.gameObject);if(font)Destroy(font);}
    }
}
