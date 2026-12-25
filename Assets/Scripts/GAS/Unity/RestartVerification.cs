using System;using System.Collections;using System.Collections.Generic;using System.IO;using UnityEngine;using UnityEngine.EventSystems;using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class RestartVerification:MonoBehaviour
    {
        private static bool running;private string output;private readonly List<string> results=new List<string>(),errors=new List<string>();private float deadline;private bool done;
        [Serializable]private sealed class Report{public bool passed;public int checks;public string[] results,errors;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset(){running=false;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]private static void Begin(){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-restart-verify");if(i<0||running)return;running=true;var t=new GameObject("Restart verification").AddComponent<RestartVerification>();DontDestroyOnLoad(t.gameObject);t.output=a[i+1];t.deadline=Time.realtimeSinceStartup+90;t.StartCoroutine(t.Run());}
        private void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);if(!ok)errors.Add(message);Debug.Log(results[results.Count-1]);}
        private void Update(){if(!done&&Time.realtimeSinceStartup>deadline){errors.Add("Restart timed out");Finish();}}
        private IEnumerator Run()
        {
            Directory.CreateDirectory(output);yield return null;yield return null;
            for(int cycle=0;cycle<2;cycle++)
            {
                var p=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var progress=p.GetComponent<PlayerProgression>();var waves=FindAnyObjectByType<EnemyWaveDirector>();var screen=FindAnyObjectByType<VictoryScreen>();
                Check(screen&&!VictoryScreen.IsOpen,"victory panel stays hidden during survival cycle "+cycle);
                p.GetComponent<GASPlayerInput>().enabled=false;p.GetComponent<PlayerController25D>().enabled=false;waves.autoTick=false;waves.ClearEnemies();
                progress.DebugUpgrade(WarriorCard.Attack);progress.Book.TakeSpecial(SpecialCard.Goliath);progress.ApplyBuild();progress.AddExperience(50);waves.Tick(30);
                typeof(EnemyWaveDirector).GetMethod("BeginBoss",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(waves,null);
                while(waves.BossEntranceActive)yield return null;yield return null;Check(waves.Boss&&!VictoryScreen.IsOpen,"live boss does not show restart");
                waves.Boss.Actor.Model.RemoveEffectsWithTag("State.Invulnerable");DamageExecution.Apply(p.Model,waves.Boss.Actor.Model,100000);while(!VictoryScreen.IsOpen)yield return null;
                Check(VictoryScreen.IsOpen&&screen.RestartButton.interactable,"boss defeat shows the real restart button");
                var hits=new List<RaycastResult>();var point=RectTransformUtility.WorldToScreenPoint(Camera.main,screen.RestartButton.transform.position);var pointer=new PointerEventData(EventSystem.current){position=point};EventSystem.current.RaycastAll(pointer,hits);
                Check(hits.Exists(h=>h.gameObject==screen.RestartButton.gameObject||h.gameObject.transform.IsChildOf(screen.RestartButton.transform)),"victory button receives real UI raycasts");
                yield return new WaitForEndOfFrame();yield return null;
                ExecuteEvents.Execute(screen.RestartButton.gameObject,pointer,ExecuteEvents.pointerClickHandler);
                while(p)yield return null;yield return null;yield return null;yield return new WaitForSeconds(.3f);
                var next=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var fresh=FindAnyObjectByType<EnemyWaveDirector>();var state=next.GetComponent<PlayerProgression>();
                Check(!p&&next&&next!=p,"restart replaces the old scene and player");
                Check(state.State.Level==1&&state.State.Experience==0&&state.Book.BasicSlots==0&&state.Book.SkillSlots==0&&state.Book.Specials.Count==0,"restart clears XP upgrades and special cards");
                Check(fresh.Elapsed<1.2f&&!fresh.BossPhaseStarted&&fresh.ElitesSpawned==0&&fresh.ScheduledElitesDefeated==0,"restart resets survival clock boss and elite schedule");
                Check(!VictoryScreen.IsOpen&&Time.timeScale==1&&!PlayerProgression.ChoiceOpen&&FindObjectsByType<VictoryScreen>().Length==1,"restart restores normal time and exactly one hidden victory UI");
                Check(next.GetComponent<GASPlayerInput>().enabled&&next.GetComponent<PlayerController25D>().enabled&&!next.GetComponent<PlayerController25D>().ArenaCameraLocked&&Mathf.Abs(Camera.main.orthographicSize-6.4f)<.01f,"new run restores movement input and normal camera");
                Check(FindObjectsByType<BossThreat>().Length==0&&FindObjectsByType<GASProjectile>().Length==0&&FindObjectsByType<BossEncounter>().Length==0,"restart removes old boss projectiles and threats");
            }
            Finish();
        }
        private void Finish(){done=true;File.WriteAllText(Path.Combine(output,"restart-result.json"),JsonUtility.ToJson(new Report{passed=errors.Count==0,checks=results.Count,results=results.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);}
    }
}
