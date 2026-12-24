using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // ResetDebug resets this state on entering Play.
    public sealed class GASHud : MonoBehaviour
    {
        public static bool ShowDebug;
        private AbilitySystemComponent player;
        private GUIStyle title, label, small;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDebug() {ShowDebug = false;}
        public static bool PointerOverHud()
        {
            if(PlayerProgression.ChoiceOpen)return true;
            if (Mouse.current == null) return false;
            Vector2 point = Mouse.current.position.ReadValue();
            return point.y < 106 || (point.x < 350 && point.y > Screen.height - 224) || (ShowDebug && point.x > Screen.width - 370);
        }
        private void OnGUI()
        {
            if (!player) player = AbilitySystemComponent.Actors.Find(actor => actor && actor.isPlayer);
            if (!player || player.Model == null||PlayerProgression.ChoiceOpen) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) {fontSize = 19, fontStyle = FontStyle.Bold};
                label = new GUIStyle(GUI.skin.label) {fontSize = 14};
                small = new GUIStyle(GUI.skin.label) {fontSize = 12, wordWrap = true};
            }
            var director=FindAnyObjectByType<EnemyWaveDirector>();
            if(director&&!ShowDebug){Panel(new Rect(Screen.width-310,16,294,98));int time=Mathf.FloorToInt(director.Elapsed);GUI.Label(new Rect(Screen.width-296,25,275,25),"SURVIVAL  "+(time/60).ToString("00")+":"+(time%60).ToString("00")+"  /  TIER "+director.Difficulty.Tier,label);GUI.Label(new Rect(Screen.width-296,52,275,22),"Enemies "+director.AliveCount+"/"+director.maximumAlive+"  |  Wave "+director.WavesSpawned,small);var arc=player.GetComponent<ArcSlashCombat>();if(arc)GUI.Label(new Rect(Screen.width-296,78,275,22),"F  ARC  "+arc.Stats.Reach.ToString("0.0")+"m / "+arc.Stats.Cooldown.ToString("0.0")+"s CD",small);}
            var sword=player.GetComponent<SwordCombat>();
            Panel(new Rect(16,16,322,200));
            GUI.Label(new Rect(30,25,300,28), "SOOT  /  WARRIOR"+(sword?"  Lv."+sword.Level:""), title);
            Bar(new Rect(30,58,270,22), player.Model.Attributes.Get("Health"), player.Model.Attributes.Get("MaxHealth"), new Color(0.72f,0.27f,0.25f), "HP");
            Bar(new Rect(30,85,270,22), player.Model.Attributes.Get("Energy"), player.Model.Attributes.Get("MaxEnergy"), new Color(0.25f,0.56f,0.70f), "ENERGY");
            var progression=player.GetComponent<PlayerProgression>();
            if(progression&&progression.State!=null)Bar(new Rect(30,112,270,18),progression.State.Experience,progression.State.ExperienceNeeded,new Color(0.25f,0.77f,0.48f),progression.State.ExperienceNeeded==0?"MAX LEVEL":"XP");
            GUI.Label(new Rect(30,141,275,35), "WASD: move  |  Shift: run\nT: restore vitals  |  F1: inspect", small);
            if(sword)GUI.Label(new Rect(30,179,295,24),"Sword "+sword.Stats.Reach.ToString("0.00")+" m  /  "+sword.Stats.Interval.ToString("0.00")+" s  |  Hold LMB",small);
            int visibleCount = 0; foreach (var entry in player.abilities) if (entry.showInHud) visibleCount++;
            int visibleIndex = 0;
            float width = 126, startX = (Screen.width - visibleCount * (width + 8)) * 0.5f;
            for (int i = 0; i < player.abilities.Length; i++)
            {
                var ability = player.abilities[i];
                if (!ability.showInHud) continue;
                var rect = new Rect(startX + visibleIndex++ * (width + 8), Screen.height - 98, width, 78);
                Panel(rect);
                double cooldown = player.Model.CooldownRemaining(ability.abilityId);
                string status = cooldown > 0 ? cooldown.ToString("0.0") + "s" : ability.executionKind==AbilityExecutionKind.SwordSlash?"Hold to attack":ability.executionKind==AbilityExecutionKind.ArcSlash?"Facing slash":ability.energyCost.ToString("0") + " energy";
                bool old = GUI.enabled;
                GUI.enabled = cooldown <= 0 && player.Model.Attributes.Get("Energy") >= ability.energyCost && !player.Model.Tags.Has("State.Dead");
                if (GUI.Button(new Rect(rect.x+5,rect.y+5,width-10,68), ability.keyLabel + "  " + ability.displayName + "\n" + status))
                    player.GetComponent<GASPlayerInput>().Activate(i);
                GUI.enabled = old;
            }
            GUI.Label(new Rect(startX,Screen.height-123,720,24), player.LastMessage ?? "", small);
            foreach (var actor in AbilitySystemComponent.Actors)
            {
                if (!actor || actor == player || actor.Model == null || actor.Model.Tags.Has("State.Dead") || !Camera.main) continue;
                var screen = Camera.main.WorldToScreenPoint(actor.transform.position + Vector3.up * 2.15f);
                if (screen.z <= 0) continue;
                float y = Screen.height - screen.y;
                Bar(new Rect(screen.x-40,y,80,9), actor.Model.Attributes.Get("Health"),actor.Model.Attributes.Get("MaxHealth"),new Color(0.75f,0.32f,0.22f),null);
                GUI.Label(new Rect(screen.x-55,y-23,130,22), actor.name, small);
                if (actor.Model.Tags.Has("Debuff.Burning")) GUI.Label(new Rect(screen.x-30,y+10,100,22), "BURN x" + BurningStacks(actor), small);
            }
            if (player.Model.Tags.Has("State.Dead"))
                GUI.Box(new Rect(Screen.width/2f-180,Screen.height/2f-40,360,80), "SOOT HAS FALLEN\nPress T to return to the test.");
            if (ShowDebug) DrawDebug();
        }
        private static int BurningStacks(AbilitySystemComponent actor)
        {int stacks = 0; foreach (var effect in actor.Model.ActiveEffects) if (effect.Id == "Effect.Burning") stacks += effect.Stacks; return stacks;}
        private void DrawDebug()
        {
            var text = new StringBuilder("ATTRIBUTES\n");
            foreach (var name in player.Model.Attributes.Names) text.Append(name).Append(": ").Append(player.Model.Attributes.Get(name).ToString("0.##")).Append('\n');
            text.Append("\nTAGS\n"); foreach (var tag in player.Model.Tags.ExplicitTags) text.Append(tag).Append('\n');
            text.Append("\nACTIVE EFFECTS\n"); foreach (var effect in player.Model.ActiveEffects)
                text.Append(effect.Id).Append(" x").Append(effect.Stacks).Append(" / ").Append(effect.IsInfinite ? "infinite" : effect.Remaining(player.Model.Time).ToString("0.0") + "s").Append('\n');
            Panel(new Rect(Screen.width-350,16,334,Screen.height-140));
            var director=FindAnyObjectByType<EnemyWaveDirector>();
            if(director&&!ShowDebug){Panel(new Rect(Screen.width-310,16,294,98));int time=Mathf.FloorToInt(director.Elapsed);GUI.Label(new Rect(Screen.width-296,25,275,25),"SURVIVAL  "+(time/60).ToString("00")+":"+(time%60).ToString("00")+"  /  TIER "+director.Difficulty.Tier,label);GUI.Label(new Rect(Screen.width-296,52,275,22),"Enemies "+director.AliveCount+"/"+director.maximumAlive+"  |  Wave "+director.WavesSpawned,small);var arc=player.GetComponent<ArcSlashCombat>();if(arc)GUI.Label(new Rect(Screen.width-296,78,275,22),"F  ARC  "+arc.Stats.Reach.ToString("0.0")+"m / "+arc.Stats.Cooldown.ToString("0.0")+"s CD",small);}
            var sword=player.GetComponent<SwordCombat>();
            if(sword)
            {
                GUI.Label(new Rect(Screen.width-335,25,300,24),"PROGRESSION TEST  /  Lv."+sword.Level,small);
                var progression=player.GetComponent<PlayerProgression>();
                if(GUI.Button(new Rect(Screen.width-335,51,85,25),"XP +20")&&progression)progression.AddExperience(20);
                if(GUI.Button(new Rect(Screen.width-242,51,85,25),"XP +100")&&progression)progression.AddExperience(100);
                if(GUI.Button(new Rect(Screen.width-149,51,118,25),"Restore vitals"))player.ResetVitals();
            }
            GUI.Label(new Rect(Screen.width-335,88,304,Screen.height-225),text.ToString(),small);
        }
        private void Bar(Rect rect, float value, float maximum, Color color, string caption)
        {
            Fill(rect, new Color(0.08f,0.10f,0.11f,0.94f));
            Fill(new Rect(rect.x+2,rect.y+2,(rect.width-4)*(maximum<=0?1:Mathf.Clamp01(value/Mathf.Max(1,maximum))),rect.height-4),color);
            if (caption != null) GUI.Label(new Rect(rect.x+7,rect.y-1,rect.width,rect.height+4),caption=="MAX LEVEL"?caption:caption + "  " + value.ToString("0") + " / " + maximum.ToString("0"),small);
        }
        private static void Panel(Rect rect) {Fill(rect,new Color(0.07f,0.09f,0.10f,0.91f));}
        private static void Fill(Rect rect, Color color)
        {Color before = GUI.color; GUI.color = color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color = before;}
    }
}
