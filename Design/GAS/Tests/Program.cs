using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RogueLike25D.GAS.Core;

internal static class Program
{
    private static readonly List<object> Results = new List<object>();
    private static int failures;
    private static void Check(bool condition, string message = "Assertion failed") {if (!condition) throw new Exception(message);}
    private static void Near(double actual, double expected, double epsilon = 0.0001)
    {Check(Math.Abs(actual - expected) < epsilon, "Expected " + expected + ", got " + actual);}
    private static void Throws<T>(Action action) where T : Exception
    {try {action();} catch (T) {return;} throw new Exception("Expected exception " + typeof(T).Name);}
    private static void Test(string name, Action action)
    {
        try {action(); Results.Add(new {name, passed = true}); Console.WriteLine("PASS " + name);}
        catch (Exception error) {failures++; Results.Add(new {name, passed = false, error = error.ToString()}); Console.WriteLine("FAIL " + name + ": " + error.Message);}
    }
    private static AbilitySystem Actor(string name = "Actor")
    {
        var actor = new AbilitySystem(name);
        actor.Attributes.Define("MaxHealth", 100);
        actor.Attributes.Define("Health", 100, 0, 100000, "MaxHealth");
        actor.Attributes.Define("MaxEnergy", 100);
        actor.Attributes.Define("Energy", 100, 0, 100000, "MaxEnergy");
        actor.Attributes.Define("Shield", 0);
        actor.Attributes.Define("Attack", 10);
        actor.Attributes.Define("Armor", 0);
        actor.Attributes.Define("MoveSpeed", 4);
        return actor;
    }
    private static GameplayEffectDefinition Buff(string id, string attribute, ModifierOperation operation, float amount, float duration = 2)
    {return new GameplayEffectDefinition {Id = id, Duration = EffectDuration.Timed, DurationSeconds = duration,
        Modifiers = new[] {new GameplayModifier(attribute, operation, amount)}};}
    private static GameplayAbilityDefinition Ability(string id = "Claw", float cast = 0)
    {return new GameplayAbilityDefinition {Id = id, CooldownSeconds = 2, CastSeconds = cast,
        Costs = new Dictionary<string, float> {{"Energy", 20}}, ActivationTags = new[] {"State.Casting"}};}

    private static int Main(string[] args)
    {
        Test("effect duration snapshot remains stable while clock drains", () => {
            var a=Actor();var b=Buff("Clock","Attack",ModifierOperation.Add,1,6);a.ApplyEffect(b);a.Tick(2);
            b.DurationSeconds=20;Near(a.ActiveEffects[0].DurationSeconds,6);Near(a.ActiveEffects[0].Remaining(a.Time)/a.ActiveEffects[0].DurationSeconds,2.0/3);
        });
        Test("refreshed effect updates duration snapshot with its new deadline", () => {
            var a=Actor();var b=Buff("Clock","Attack",ModifierOperation.Add,1,6);b.Stacking=EffectStacking.ByTarget;a.ApplyEffect(b);a.Tick(2);
            b.DurationSeconds=10;a.ApplyEffect(b);Near(a.ActiveEffects[0].DurationSeconds,10);Near(a.ActiveEffects[0].Remaining(a.Time),10);
            b.RefreshDuration=false;b.DurationSeconds=30;a.Tick(1);a.ApplyEffect(b);Near(a.ActiveEffects[0].DurationSeconds,10);Near(a.ActiveEffects[0].Remaining(a.Time),9);
        });
        Test("hierarchical tags respect segment boundaries", () => {
            var tags = new GameplayTagContainer(); tags.Add("State.Stunned.Heavy");
            Check(tags.Has("State") && tags.Has("State.Stunned") && !tags.Has("State.Stun"));
        });
        Test("tag counts cannot underflow", () => {
            var tags = new GameplayTagContainer(); tags.Add("Buff.Haste"); tags.Add("Buff.Haste");
            tags.Remove("Buff.Haste"); Near(tags.GetCount("Buff"), 1); tags.Remove("Buff.Haste");
            Check(!tags.Remove("Buff.Haste") && !tags.Has("Buff"));
        });
        Test("invalid tags rejected", () => {Throws<ArgumentException>(() => GameplayTag.Validate("State..Dead"));});
        Test("attribute resources clamp", () => {var a = Actor(); a.Attributes.SetBase("Health", 200); Near(a.Attributes.Get("Health"), 100); a.Attributes.SetBase("Health", -5); Near(a.Attributes.Get("Health"), 0);});
        Test("additive then multiplicative aggregation is reversible", () => {
            var a = Actor(); var add = a.ApplyEffect(Buff("Add", "Attack", ModifierOperation.Add, 5));
            var mul = a.ApplyEffect(Buff("Multiply", "Attack", ModifierOperation.Multiply, 2));
            Near(a.Attributes.Get("Attack"), 30); a.RemoveEffect(add); Near(a.Attributes.Get("Attack"), 20);
            a.RemoveEffect(mul); Near(a.Attributes.Get("Attack"), 10);
        });
        Test("override priority then latest application wins", () => {
            var a = Actor(); var low = Buff("Low", "Attack", ModifierOperation.Override, 30);
            low.Modifiers[0].Priority = 1; a.ApplyEffect(low);
            var high = Buff("High", "Attack", ModifierOperation.Override, 70); high.Modifiers[0].Priority = 2;
            var first = a.ApplyEffect(high); Near(a.Attributes.Get("Attack"), 70);
            high.Modifiers[0].Magnitude = 90; var second = a.ApplyEffect(high); Near(a.Attributes.Get("Attack"), 90);
            a.RemoveEffect(second); Near(a.Attributes.Get("Attack"), 70); a.RemoveEffect(first); Near(a.Attributes.Get("Attack"), 30);
        });
        Test("instant modifier changes base permanently", () => {
            var a = Actor(); a.ApplyEffect(new GameplayEffectDefinition {Id = "Damage", Modifiers = new[] {new GameplayModifier("Health", ModifierOperation.Add, -12)}});
            a.Tick(100); Near(a.Attributes.Get("Health"), 88);
        });
        Test("timed modifiers and tags expire together", () => {
            var a = Actor(); var b = Buff("Haste", "MoveSpeed", ModifierOperation.Multiply, 1.5f); b.GrantedTags = new[] {"Buff.Haste"};
            a.ApplyEffect(b); Near(a.Attributes.Get("MoveSpeed"), 6); a.Tick(2); Near(a.Attributes.Get("MoveSpeed"), 4); Check(!a.Tags.Has("Buff"));
        });
        Test("periodic catch-up includes duration boundary", () => {
            var a = Actor(); var dot = Buff("Poison", "Health", ModifierOperation.Add, -5, 3); dot.PeriodSeconds = 1;
            a.ApplyEffect(dot); a.Tick(3); Near(a.Attributes.Get("Health"), 85); Check(a.ActiveEffects.Count == 0);
            a.Tick(5); Near(a.Attributes.Get("Health"), 85);
        });
        Test("coarse and fine effect ticks agree", () => {
            var a = Actor(); var b = Actor(); var dot = Buff("Poison", "Health", ModifierOperation.Add, -1, 2); dot.PeriodSeconds = 0.25f;
            a.ApplyEffect(dot); b.ApplyEffect(dot); a.Tick(2); for (int i = 0; i < 20; i++) b.Tick(0.1f);
            Near(a.Attributes.Get("Health"), 92); Near(a.Attributes.Get("Health"), b.Attributes.Get("Health"));
        });
        Test("periodic execute-on-apply", () => {
            var a = Actor(); var dot = Buff("Burn", "Health", ModifierOperation.Add, -4, 1); dot.PeriodSeconds = 1; dot.ExecuteOnApply = true;
            a.ApplyEffect(dot); Near(a.Attributes.Get("Health"), 96); a.Tick(1); Near(a.Attributes.Get("Health"), 92);
        });
        Test("stack cap and tag ownership", () => {
            var a = Actor(); var b = Buff("Power", "Attack", ModifierOperation.Add, 5); b.Stacking = EffectStacking.BySource;
            b.MaximumStacks = 3; b.GrantedTags = new[] {"Buff.Power"};
            EffectHandle handle = default(EffectHandle); for (int i = 0; i < 5; i++) handle = a.ApplyEffect(b);
            Near(a.Attributes.Get("Attack"), 25); Near(a.ActiveEffects.Count, 1); Near(a.Tags.GetCount("Buff.Power"), 1);
            a.RemoveEffect(handle); Near(a.Attributes.Get("Attack"), 10); Check(!a.Tags.Has("Buff"));
        });
        Test("stack duration refresh", () => {
            var a = Actor(); var b = Buff("Power", "Attack", ModifierOperation.Add, 5, 3); b.Stacking = EffectStacking.ByTarget;
            a.ApplyEffect(b); a.Tick(2); a.ApplyEffect(b); a.Tick(2); Check(a.ActiveEffects.Count == 1); a.Tick(1); Check(a.ActiveEffects.Count == 0);
        });
        Test("source stacking separates actors", () => {
            var target = Actor(); var b = Buff("Power", "Attack", ModifierOperation.Add, 3); b.Stacking = EffectStacking.BySource;
            target.ApplyEffect(b, Actor("A")); target.ApplyEffect(b, Actor("B")); Near(target.ActiveEffects.Count, 2); Near(target.Attributes.Get("Attack"), 16);
        });
        Test("target stacking merges actors", () => {
            var target = Actor(); var b = Buff("Power", "Attack", ModifierOperation.Add, 3); b.Stacking = EffectStacking.ByTarget; b.MaximumStacks = 3;
            target.ApplyEffect(b, Actor("A")); target.ApplyEffect(b, Actor("B")); Near(target.ActiveEffects.Count, 1); Near(target.Attributes.Get("Attack"), 16);
        });
        Test("infinite effect manual removal", () => {
            var a = Actor(); var b = Buff("Aura", "Armor", ModifierOperation.Add, 15); b.Duration = EffectDuration.Infinite;
            var h = a.ApplyEffect(b); a.Tick(100); Near(a.Attributes.Get("Armor"), 15); a.RemoveEffect(h); Near(a.Attributes.Get("Armor"), 0);
        });
        Test("effect application tag immunity", () => {
            var a = Actor(); a.AddLooseTag("Immune.Poison"); var b = Buff("Poison", "Attack", ModifierOperation.Add, -5);
            b.BlockedTags = new[] {"Immune.Poison"}; Check(!a.ApplyEffect(b).IsValid); Near(a.Attributes.Get("Attack"), 10);
        });
        Test("loose-tag removal does not strip effect-owned tags", () => {
            var a = Actor(); var b = Buff("Buff", "Armor", ModifierOperation.Add, 1); b.GrantedTags = new[] {"Buff.Armor"}; a.ApplyEffect(b);
            Check(!a.RemoveLooseTag("Buff.Armor")); Check(a.Tags.Has("Buff.Armor"));
        });
        Test("source snapshots, levels and SetByCaller", () => {
            var source = Actor(); var target = Actor(); var dot = Buff("Snapshot", "Health", ModifierOperation.Add, -2, 2); dot.PeriodSeconds = 1;
            dot.Modifiers[0].SourceAttribute = "Attack"; dot.Modifiers[0].SourceCoefficient = -0.5f; dot.Modifiers[0].SetByCaller = "Data.Extra";
            target.ApplyEffect(dot, source, 2, new Dictionary<string,float> {{"Data.Extra", -3}});
            source.Attributes.SetBase("Attack", 100); target.Tick(1); Near(target.Attributes.Get("Health"), 80); target.Tick(1); Near(target.Attributes.Get("Health"), 60);
        });
        Test("invalid specification has no partial side effects", () => {
            var a = Actor(); var effect = Buff("Invalid", "Health", ModifierOperation.Add, -5);
            effect.Modifiers = new[] {effect.Modifiers[0], new GameplayModifier("Missing", ModifierOperation.Add, 1)};
            Throws<ArgumentException>(() => a.ApplyEffect(effect)); Near(a.Attributes.Get("Health"), 100); Near(a.ActiveEffects.Count, 0);
        });
        Test("expired max-health buff cannot retain hidden resource", () => {
            var a = Actor(); var h = a.ApplyEffect(Buff("MaxBuff", "MaxHealth", ModifierOperation.Add, 50)); a.Attributes.SetBase("Health", 150);
            a.RemoveEffect(h); Near(a.Attributes.GetBase("Health"), 100); a.ApplyEffect(Buff("MaxAgain", "MaxHealth", ModifierOperation.Add, 50)); Near(a.Attributes.Get("Health"), 100);
        });
        Test("failed multi-resource cost commits nothing", () => {
            var a = Actor(); var ability = Ability(); ability.Costs.Add("Shield", 10); a.Grant(ability);
            Check(a.TryActivate("Claw").Failure == ActivationFailure.InsufficientResource); Near(a.Attributes.Get("Energy"), 100); Near(a.ActiveEffects.Count, 0); Check(!a.Tags.Has("State.Casting"));
        });
        Test("valid activation commits cost and cooldown once", () => {
            var a = Actor(); int executions = 0; var ability = Ability(); ability.Execute = c => executions++; a.Grant(ability);
            Check(a.TryActivate("Claw").Succeeded); Near(a.Attributes.Get("Energy"), 80); Near(executions, 1);
            Check(a.TryActivate("Claw").Failure == ActivationFailure.Cooldown); Near(a.Attributes.Get("Energy"), 80);
            a.Tick(2); Check(a.TryActivate("Claw").Succeeded); Near(a.Attributes.Get("Energy"), 60); Near(executions, 2);
        });
        Test("cast delay and owned tags", () => {
            var a = Actor(); int executions = 0; var ability = Ability(cast: 0.5f); ability.Execute = c => executions++; a.Grant(ability);
            a.TryActivate("Claw"); Check(a.Tags.Has("State.Casting")); a.Tick(0.3f); Near(executions, 0); a.Tick(0.2f); Near(executions, 1); Check(!a.Tags.Has("State.Casting"));
        });
        Test("stun interrupts an active task", () => {
            var a = Actor(); int executions = 0; var ability = Ability(cast: 1); ability.Execute = c => executions++; a.Grant(ability);
            var result = a.TryActivate("Claw"); a.AddLooseTag("State.Stunned.Heavy"); a.Tick(2);
            Check(result.Activation.State == ActivationState.Cancelled); Near(executions, 0); Check(!a.Tags.Has("State.Casting")); Near(a.Attributes.Get("Energy"), 80);
        });
        Test("explicit cancel refund policy", () => {
            var a = Actor(); var ability = Ability(cast: 1); ability.RefundCostsOnCancel = true; a.Grant(ability);
            var result = a.TryActivate("Claw"); a.Cancel(result.Activation.Handle); Near(a.Attributes.Get("Energy"), 100); Check(a.CooldownRemaining("Claw") > 0);
        });
        Test("target validation occurs before commit", () => {
            var a = Actor(); var ability = Ability(); ability.ValidateTarget = c => false; a.Grant(ability);
            Check(a.TryActivate("Claw").Failure == ActivationFailure.InvalidTarget); Near(a.Attributes.Get("Energy"), 100); Near(a.ActiveEffects.Count, 0);
        });
        Test("wait gameplay-event task and cancellation unsubscribe", () => {
            var a = Actor(); int executions = 0; WaitGameplayEventTask task = null; var ability = Ability(); ability.TaskFactory = c => task = new WaitGameplayEventTask("Event.Hit"); ability.Execute = c => executions++; a.Grant(ability);
            var result = a.TryActivate("Claw"); a.SendEvent(new GameplayEvent {Tag = "Event.Unrelated"}); a.Tick(0); Near(executions, 0);
            a.Cancel(result.Activation.Handle); a.SendEvent(new GameplayEvent {Tag = "Event.Hit.Critical"}); Check(task.Received == null); Near(executions, 0);
        });
        Test("wait event completes and resumes ability", () => {
            var a = Actor(); int executions = 0; var ability = Ability(); ability.TaskFactory = c => new WaitGameplayEventTask("Event.Hit"); ability.Execute = c => executions++; a.Grant(ability);
            a.TryActivate("Claw"); a.SendEvent(new GameplayEvent {Tag = "Event.Hit.Critical"}); a.Tick(0); Near(executions, 1);
        });
        Test("sequence task waits in order", () => {
            var a = Actor(); int executions = 0; var ability = Ability(); ability.TaskFactory = c => new SequenceTask(new WaitDelayTask(0.2), new WaitTagTask("State.Ready")); ability.Execute = c => executions++; a.Grant(ability);
            a.TryActivate("Claw"); a.Tick(0.2f); Near(executions, 0); a.AddLooseTag("State.Ready"); a.Tick(0); Near(executions, 1);
        });
        Test("gameplay event can trigger a passive ability", () => {
            var a = Actor(); int count = 0; a.Grant(new GameplayAbilityDefinition {Id = "Passive", TriggerEventTag = "Event.Combat", Execute = c => count++});
            a.SendEvent(new GameplayEvent {Tag = "Event.Combat.Hit"}); Near(count, 1);
        });
        Test("ability revoke cancels owned tasks", () => {
            var a = Actor(); var grant = a.Grant(Ability(cast: 2)); var activation = a.TryActivate("Claw").Activation;
            a.Revoke(grant.Handle); Check(activation.State == ActivationState.Cancelled); Check(!a.Tags.Has("State.Casting")); Check(a.TryActivate("Claw").Failure == ActivationFailure.NotGranted);
        });
        Test("execution failure releases task tags", () => {
            var a = Actor(); var ability = Ability(); ability.Execute = c => throw new InvalidOperationException("Expected execution failure"); a.Grant(ability);
            var result = a.TryActivate("Claw"); Check(result.Failure == ActivationFailure.ExecutionFailed); Check(!a.Tags.Has("State.Casting")); Near(a.ActiveAbilities.Count, 0);
        });
        Test("damage armor shield and cues", () => {
            var a = Actor(); var b = Actor(); b.Attributes.SetBase("Armor", 100); b.Attributes.SetBase("Shield", 10); int cues = 0; b.CueRaised += c => cues++;
            Near(DamageExecution.Apply(a, b, 60), 20); Near(b.Attributes.Get("Shield"), 0); Near(b.Attributes.Get("Health"), 80); Near(cues, 1);
        });
        Test("invulnerability prevents damage", () => {
            var a = Actor(); var b = Actor(); b.AddLooseTag("State.Invulnerable"); Near(DamageExecution.Apply(a, b, 100), 0); Near(b.Attributes.Get("Health"), 100);
        });
        Test("death cancels casting and revival releases dead tag", () => {
            var a = Actor(); a.Grant(Ability(cast: 1)); var activation = a.TryActivate("Claw").Activation;
            DamageExecution.Apply(Actor(), a, 500); Check(a.Tags.Has("State.Dead")); Check(activation.State == ActivationState.Cancelled);
            a.Tick(2); Check(a.TryActivate("Claw").Failure == ActivationFailure.BlockedTags); a.Attributes.SetBase("Health", 50); Check(!a.Tags.Has("State.Dead"));
        });
        Test("reentrant effect removal is safe", () => {
            var a = Actor(); a.EffectRemoved += e => a.ApplyEffect(Buff("New", "Armor", ModifierOperation.Add, 2));
            a.ApplyEffect(Buff("Old", "Attack", ModifierOperation.Add, 1, 1)); a.Tick(1); Near(a.ActiveEffects.Count, 1); Near(a.Attributes.Get("Armor"), 2);
        });
        Test("negative and non-finite input rejected", () => {
            var a = Actor(); Throws<ArgumentOutOfRangeException>(() => a.Tick(-1)); Throws<ArgumentOutOfRangeException>(() => a.Tick(float.NaN));
            var ability = Ability(); ability.Costs["Energy"] = float.NaN; Throws<ArgumentOutOfRangeException>(() => a.Grant(ability));
        });
        Test("disposing releases effects and tasks", () => {
            var a = Actor(); a.ApplyEffect(Buff("Buff", "Attack", ModifierOperation.Add, 2)); a.Grant(Ability(cast: 5)); a.TryActivate("Claw");
            a.Dispose(); Near(a.ActiveEffects.Count, 0); Near(a.ActiveAbilities.Count, 0); Throws<ObjectDisposedException>(() => a.Tick(1));
        });
        Test("effect spec copies caller magnitudes", () => {
            var a = Actor(); var effect = Buff("Caller", "Health", ModifierOperation.Add, 0); effect.Duration = EffectDuration.Instant;
            effect.Modifiers[0].SetByCaller = "Data.Damage"; var caller = new Dictionary<string,float> {{"Data.Damage",-10}};
            var spec = new GameplayEffectSpec(effect,a,1,caller); caller["Data.Damage"]=-80; a.ApplyEffect(spec); Near(a.Attributes.Get("Health"),90);
        });
        Test("active ability can block a category", () => {
            var a = Actor(); var guard = Ability("Guard",5); guard.ActivationTags=Array.Empty<string>(); guard.BlockAbilitiesWithTags=new[] {"Ability.Attack"};
            var attack=Ability("Attack"); attack.AbilityTags=new[] {"Ability.Attack.Melee"}; a.Grant(guard);a.Grant(attack);a.TryActivate("Guard");
            Check(a.TryActivate("Attack").Failure==ActivationFailure.BlockedTags); a.CancelAll();Check(a.TryActivate("Attack").Succeeded);
        });
        Test("ability category cancellation releases activation tags", () => {
            var a=Actor();var cast=Ability("Cast",5);cast.AbilityTags=new[] {"Ability.Attack.Cast"};a.Grant(cast);a.TryActivate("Cast");
            Near(a.CancelAbilitiesWithTag("Ability.Attack"),1);Check(!a.Tags.Has("State.Casting"));
        });
        Test("sword level one defaults",()=>{var s=SwordAttackScaling.Evaluate(1);Near(s.Reach,2.1);Near(s.Interval,0.55);});
        Test("sword level ten reach and interval",()=>{var s=SwordAttackScaling.Evaluate(10);Near(s.Reach,3.54);Near(s.Interval,0.55/1.9);});
        Test("sword progression monotonic through level 100",()=>{var p=SwordAttackScaling.Evaluate(1);for(int level=2;level<=100;level++){var s=SwordAttackScaling.Evaluate(level);Check(s.Reach>=p.Reach&&s.Interval<=p.Interval);p=s;}});
        Test("sword progression has reach and attack-rate caps",()=>{var s=SwordAttackScaling.Evaluate(100);Near(s.Reach,8);Near(s.Interval,0.12);});
        Test("sword out-of-range levels clamped",()=>{Near(SwordAttackScaling.Evaluate(-9).Reach,2.1);Near(SwordAttackScaling.Evaluate(int.MaxValue).Interval,0.12);});
        Test("sword invalid scaling rejected",()=>{Throws<ArgumentOutOfRangeException>(()=>SwordAttackScaling.Evaluate(1,baseReach:float.NaN));Throws<ArgumentOutOfRangeException>(()=>SwordAttackScaling.Evaluate(1,minimumInterval:1));});
        Test("sword next activation captures new level interval",()=>{var a=Actor();var ability=Ability();ability.CastSeconds=0;ability.CooldownSeconds=SwordAttackScaling.Evaluate(1).Interval;a.Grant(ability);Check(a.TryActivate("Claw").Succeeded);ability.CooldownSeconds=SwordAttackScaling.Evaluate(10).Interval;Near(a.CooldownRemaining("Claw"),0.55);a.Tick(0.56f);Check(a.TryActivate("Claw").Succeeded);Near(a.CooldownRemaining("Claw"),0.55/1.9);});
        Test("straight cut hits aligned victim",()=>{Check(SwordAttackGeometry.Intersects(1.5f,0,0.3f,2.1f,0.2f));});
        Test("straight cut excludes old sector side victim",()=>{Check(!SwordAttackGeometry.Intersects(1.6f,0.95f,0.3f,2.1f,0.2f));});
        Test("straight cut excludes behind and distant victims",()=>{Check(!SwordAttackGeometry.Intersects(-1,0,0.3f,2.1f,0.2f));Check(!SwordAttackGeometry.Intersects(3,0,0.3f,2.1f,0.2f));});
        Test("straight cut respects victim radius and symmetrical sides",()=>{Check(SwordAttackGeometry.Intersects(1,0.49f,0.3f,2.1f,0.2f));Check(SwordAttackGeometry.Intersects(1,-0.49f,0.3f,2.1f,0.2f));Check(!SwordAttackGeometry.Intersects(1,0.51f,0.3f,2.1f,0.2f));});
        Test("straight cut growth extends length only",()=>{var a=SwordAttackScaling.Evaluate(1);var b=SwordAttackScaling.Evaluate(10);Check(!SwordAttackGeometry.Intersects(3,0,0.3f,a.Reach,0.2f));Check(SwordAttackGeometry.Intersects(3,0,0.3f,b.Reach,0.2f));Check(!SwordAttackGeometry.Intersects(3,0.95f,0.3f,b.Reach,0.2f));});
        Test("straight cut rejects invalid geometry",()=>{Check(!SwordAttackGeometry.Intersects(0,0,0.3f,0,0.2f));Throws<ArgumentOutOfRangeException>(()=>SwordAttackGeometry.Intersects(float.NaN,0,0.3f,2,0.2f));Throws<ArgumentOutOfRangeException>(()=>SwordAttackGeometry.Intersects(1,0,0.3f,2,-1));});
        Test("experience threshold requires accumulation",()=>{var p=new ExperienceProgression();p.AddExperience(149);Near(p.Level,1);Near(p.Experience,149);Near(p.PendingChoices,0);p.AddExperience(1);Near(p.Level,2);Near(p.Experience,0);Near(p.PendingChoices,1);});
        Test("experience overflow carried into next level",()=>{var p=new ExperienceProgression();p.AddExperience(155);Near(p.Level,2);Near(p.Experience,5);Near(p.ExperienceNeeded,150);});
        Test("one pickup may queue multiple level choices",()=>{var p=new ExperienceProgression();Near(p.AddExperience(460),3);Near(p.Level,4);Near(p.Experience,10);Near(p.PendingChoices,3);});
        Test("upgrade consumes exactly one pending point",()=>{var p=new ExperienceProgression();p.AddExperience(150);Check(p.Choose(UpgradeKind.Damage));Check(!p.Choose(UpgradeKind.Range));Near(p.DamageRanks,1);Near(p.RangeRanks,0);Near(p.PendingChoices,0);Near(p.DamageMultiplier,1.2);});
        Test("upgrade directions have independent ranks",()=>{var p=new ExperienceProgression();p.AddExperience(460);p.Choose(UpgradeKind.Range);p.Choose(UpgradeKind.AttackSpeed);p.Choose(UpgradeKind.Damage);Near(p.RangeMultiplier,1.15);Near(p.RateMultiplier,1.15);Near(p.DamageMultiplier,1.2);Near(p.PendingChoices,0);});
        Test("experience rejects invalid values without mutation",()=>{var p=new ExperienceProgression();Throws<ArgumentOutOfRangeException>(()=>p.AddExperience(-1));Throws<ArgumentOutOfRangeException>(()=>p.Choose((UpgradeKind)99));Near(p.Level,1);Near(p.TotalExperience,0);});
        Test("experience level cap handles large rewards",()=>{var p=new ExperienceProgression();p.AddExperience(int.MaxValue);Near(p.Level,100);Near(p.Experience,0);Near(p.ExperienceNeeded,0);Near(p.PendingChoices,99);p.AddExperience(int.MaxValue);Near(p.TotalExperience,4294967294d);Near(p.PendingChoices,99);});
        Test("zero experience produces no changes",()=>{var p=new ExperienceProgression();int events=0;p.Changed+=()=>events++;p.AddExperience(0);Near(events,0);});
        Test("ordinary level cost stays equal through early middle and late play",()=>{for(int i=1;i<100;i++)Near(new ExperienceProgression(i).ExperienceNeeded,150);});
        Test("experience queues preserve one choice per level",()=>{var p=new ExperienceProgression();p.AddExperience(460);for(int i=0;i<3;i++)Check(p.Choose(UpgradeKind.Damage));Check(!p.Choose(UpgradeKind.Damage));Near(p.DamageRanks,3);Near(p.Experience,10);});

        Test("opening requires eight ordinary melee pickups rather than two",()=>{var p=new ExperienceProgression();for(int i=0;i<7;i++)p.AddExperience(SurvivalRules.Evaluate(0).Experience);Near(p.Level,1);Near(p.Experience,140);p.AddExperience(20);Near(p.Level,2);Near(p.Experience,10);});
        Test("XP rewards stay bounded as waves accelerate",()=>{Near(SurvivalRules.Evaluate(0).Experience,20);Near(SurvivalRules.Evaluate(720).Experience,20);Near(SurvivalRules.Evaluate(float.MaxValue).Experience,20);});
        Test("ranged schedule remains slower than ordinary waves",()=>{Near(SurvivalRules.FirstRanged,12);Near(SurvivalRules.RangedInterval(0),14);Near(SurvivalRules.RangedInterval(float.MaxValue),8);Near(SurvivalRules.RangedLimit(0),4);Near(SurvivalRules.RangedLimit(1000),7);});
        Test("rushes are numerous low health and fast without unbounded growth",()=>{Near(SurvivalRules.RushCount(0),14);Near(SurvivalRules.RushCount(float.MaxValue),28);Check(SurvivalRules.RushHealth(0)<30&&SurvivalRules.RushHealth(float.MaxValue)<=45);Check(SurvivalRules.RushSpeed(0)>6.4f&&SurvivalRules.RushSpeed(float.MaxValue)<=9.5f);});
        Test("one rush group cannot flood early progression",()=>{Check(SurvivalRules.RushCount(0)*2<new ExperienceProgression().ExperienceNeeded);Check(SurvivalRules.RushCount(float.MaxValue)*2<new ExperienceProgression(5).ExperienceNeeded);});
        Test("special encounter intervals and elite counts are bounded",()=>{Check(SurvivalRules.RushInterval(float.MaxValue)>=28);Check(SurvivalRules.EliteInterval(float.MaxValue)>=85);Near(SurvivalRules.EliteLimit(0),1);Near(SurvivalRules.EliteLimit(1000),4);});
        Test("encounter clocks reject invalid numeric values",()=>{Throws<ArgumentOutOfRangeException>(()=>SurvivalRules.RushSpeed(float.NaN));Throws<ArgumentOutOfRangeException>(()=>SurvivalRules.RangedInterval(float.PositiveInfinity));});
        Test("ring cadence never accelerates beyond its population budget",()=>{Check(EncirclementRules.FirstRing>SurvivalRules.FirstRush);Near(EncirclementRules.Interval(0),100);Near(EncirclementRules.Interval(float.MaxValue),65);Check(EncirclementRules.Interval(1000)>=65&&EncirclementRules.Lifetime>=EncirclementRules.Hold+60);});
        Test("ring tanks remain high health and slower than ordinary enemies",()=>{Check(EncirclementRules.Health(0)>200);Near(EncirclementRules.Health(float.MaxValue),1800);Check(EncirclementRules.Speed<2&&EncirclementRules.Speed<SurvivalRules.RushSpeed(0));});
        Test("encirclement contraction is bounded monotonic and time partition independent",()=>{float previous=25;for(int i=0;i<200;i++){float radius=EncirclementRules.Radius(25,i);Check(radius<=previous&&radius>=EncirclementRules.MinimumRadius);previous=radius;}Near(EncirclementRules.Radius(25,EncirclementRules.Hold),25);Near(EncirclementRules.Radius(25,EncirclementRules.Hold+10),25-10*EncirclementRules.ShrinkSpeed);Near(EncirclementRules.Radius(25,float.MaxValue),EncirclementRules.MinimumRadius);});
        Test("ring rules handle early clocks and small starting radii",()=>{Near(EncirclementRules.Health(-10),EncirclementRules.Health(0));Near(EncirclementRules.Interval(-10),100);Near(EncirclementRules.Radius(1,-20),EncirclementRules.MinimumRadius);});
        Test("ring rules reject invalid simulation data",()=>{Throws<ArgumentOutOfRangeException>(()=>EncirclementRules.Radius(float.NaN,1));Throws<ArgumentOutOfRangeException>(()=>EncirclementRules.Health(float.PositiveInfinity));Throws<ArgumentOutOfRangeException>(()=>EncirclementRules.Interval(float.NaN));});
        Test("tracking hysteresis leaves an offscreen margin and longer recycle cooldown",()=>{Check(EncirclementRules.TrackingMargin>=5&&EncirclementRules.TrackingDelay>0);Check(EncirclementRules.RecycleCooldown>EncirclementRules.TrackingDelay+5);Check(EncirclementRules.Members>=96&&EncirclementRules.Members<=128);});
        Test("wardens hold their initial circle before any contraction",()=>{Near(EncirclementRules.Hold,5);for(float age=0;age<=5;age+=.25f)Near(EncirclementRules.Radius(20,age),20);Near(EncirclementRules.Radius(20,6),19.72);});
        Test("slow wardens have enough lifetime to close a standard initial circle",()=>{Near(EncirclementRules.Speed,.45);Near(EncirclementRules.ShrinkSpeed,.28);Check(EncirclementRules.Speed>EncirclementRules.ShrinkSpeed);Near(EncirclementRules.Radius(23,EncirclementRules.Lifetime-.1f),EncirclementRules.MinimumRadius);});
        Test("distance driven gait is independent of rendering frame rate",()=>{var phases=new List<float>();foreach(int fps in new[]{30,60,144,240}){var g=new WardenGait();for(int i=0;i<fps*3;i++)g.Advance(1f/fps,.28f/fps);phases.Add(g.Phase);}foreach(var phase in phases)Near(phase,phases[0],.0001);});
        Test("tiny collision jitter does not become a walking pose",()=>{var g=new WardenGait();for(int i=0;i<500;i++)g.Advance(.01f,.0001f);Check(!g.Moving&&g.Frame==0&&g.Phase==0);});
        Test("slow walking has long pose holds instead of frame flicker",()=>{var g=new WardenGait();int changes=0,last=0;for(int i=0;i<600;i++){g.Advance(1f/60,.28f/60);if(g.Frame!=last)changes++;last=g.Frame;}Check(changes>=3&&changes<=5);});
        Test("brief movement gaps preserve the current gait pose",()=>{var g=new WardenGait();g.Advance(2,.8f);Check(g.Frame==1);float phase=g.Phase;g.Advance(.1f,0);Check(g.Moving&&g.Frame==1);Near(g.Phase,phase);g.Advance(.2f,0);Check(!g.Moving&&g.Frame==0);});
        Test("paused and externally displaced gait does not advance footsteps",()=>{var g=new WardenGait();g.Advance(.5f,.15f);float phase=g.Phase;g.Advance(0,0);Near(g.Phase,phase);g.Advance(.1f,.2f,false);Near(g.Phase,phase);g.Advance(.01f,5);Near(g.Phase,phase);});
        Test("gait rejects invalid time or displacement",()=>{var g=new WardenGait();Throws<ArgumentOutOfRangeException>(()=>g.Advance(float.NaN,0));Throws<ArgumentOutOfRangeException>(()=>g.Advance(.1f,float.PositiveInfinity));Throws<ArgumentOutOfRangeException>(()=>g.Advance(-1,0));});
        Test("elite schedule has four two-minute beats before boss transition",()=>{Near(SurvivalRules.FirstElite,120);Near(SurvivalRules.BossStart,600);int count=0;for(float t=SurvivalRules.FirstElite;t<SurvivalRules.BossStart;t+=SurvivalRules.EliteInterval(t))count++;Near(count,4);Near(SurvivalRules.EliteLimit(480),4);});
        Test("elite interval remains fixed as survival difficulty rises",()=>{Near(SurvivalRules.EliteInterval(0),120);Near(SurvivalRules.EliteInterval(1000),120);Near(SurvivalRules.EliteInterval(float.MaxValue),120);});
        Test("fixed elite schedule still rejects invalid simulation clocks",()=>{Throws<ArgumentOutOfRangeException>(()=>SurvivalRules.EliteInterval(float.NaN));Throws<ArgumentOutOfRangeException>(()=>SurvivalRules.EliteLimit(float.PositiveInfinity));});
        Test("arena bounds clamp all four sides including corners",()=>{var b=new BossArenaBounds(-10,10,-8,8);Near(b.ClampX(100,.8f),9.2);Near(b.ClampX(-100,.8f),-9.2);Near(b.ClampZ(100,.8f),7.2);Near(b.ClampZ(-100,.8f),-7.2);Check(b.Contains(0,0,.8f));});
        Test("larger player radius moves the legal arena edge inward",()=>{var b=new BossArenaBounds(-10,10,-8,8);Check(b.ClampX(10,1.2f)<b.ClampX(10,.6f));Check(b.ClampZ(-10,1.2f)>b.ClampZ(-10,.6f));});
        Test("oversized containment margins safely collapse to arena center",()=>{var b=new BossArenaBounds(-4,6,-2,8);Near(b.ClampX(100,50),1);Near(b.ClampZ(-100,50),3);});
        Test("arena bounds work away from the world origin",()=>{var b=new BossArenaBounds(90,110,-108,-92);Near(b.ClampX(50,1),91);Check(b.Contains(100,-100,1));});
        Test("safe arena coordinates are unchanged",()=>{var b=new BossArenaBounds(-10,10,-8,8);Near(b.ClampX(3,1),3);Near(b.ClampZ(-2,1),-2);});
        Test("invalid arena inputs cannot produce inverted or nonfinite bounds",()=>{Throws<ArgumentOutOfRangeException>(()=>new BossArenaBounds(2,1,0,1));Throws<ArgumentOutOfRangeException>(()=>new BossArenaBounds(float.NaN,1,0,1));var b=new BossArenaBounds(-1,1,-1,1);Throws<ArgumentOutOfRangeException>(()=>b.ClampX(0,-1));});
        Test("spider phases switch at explicit health thresholds",()=>{Near(SpiderBossRules.Phase(100,100),1);Near(SpiderBossRules.Phase(70,100),2);Near(SpiderBossRules.Phase(35,100),3);Near(SpiderBossRules.Phase(0,100),3);});
        Test("spider final phase adds lanes without unbounded shot counts",()=>{Near(SpiderBossRules.Volley(1),3);Near(SpiderBossRules.Volley(3),5);Near(SpiderBossRules.Ring(1),16);Near(SpiderBossRules.Ring(int.MaxValue),24);});
        Test("spider phase math rejects invalid health",()=>{Throws<ArgumentOutOfRangeException>(()=>SpiderBossRules.Phase(float.NaN,100));Throws<ArgumentOutOfRangeException>(()=>SpiderBossRules.Phase(1,0));});
        Test("each normal skill has exactly two active upgrade routes",()=>{for(int skill=1;skill<=3;skill++)Near(WarriorCards.All.Count(id=>WarriorCards.Skill(id)==skill),2);Check(!WarriorCards.All.Contains(WarriorCard.BladeReach)&&!WarriorCards.All.Contains(WarriorCard.Bleed)&&!WarriorCards.All.Contains(WarriorCard.DashBlast));});
        Test("merged legacy route ids share ranks without duplicate slots",()=>{var b=new WarriorLoadout();b.Upgrade(WarriorCard.BladeDirections);b.Upgrade(WarriorCard.BladeReach);Near(b.Rank(WarriorCard.BladeDirections),2);Near(b.Rank(WarriorCard.BladeReach),2);Near(b.SkillSlots,1);});
        Test("basic and normal routes stop at three while ultimate retains five",()=>{Near(WarriorCards.MaxRank(WarriorCard.Rage),3);Near(WarriorCards.MaxRank(WarriorCard.Attack),3);Near(WarriorCards.MaxRank(WarriorCard.UltimateDamage),5);});
        Test("maxed blade route supplies eight directions and its full merged reach",()=>{var b=new WarriorLoadout();for(int i=0;i<3;i++)b.Upgrade(WarriorCard.BladeDirections);Near(WarriorRules.DirectionsAtRank(b.Rank(WarriorCard.BladeDirections)),8);Near(WarriorRules.BladeReach(b),5.45,.001);Check(!b.Upgrade(WarriorCard.BladeReach));});
        Test("a skill becomes mastered only when both merged routes are full",()=>{var b=new WarriorLoadout();for(int i=0;i<3;i++)b.Upgrade(WarriorCard.ArcDamage);Check(!b.Mastered(2));for(int i=0;i<3;i++)b.Upgrade(WarriorCard.Charge);Check(b.Mastered(2)&&!b.Mastered(1));});
        Test("survival opening wave",()=>{var p=SurvivalRules.Evaluate(0);Near(p.Batch,3);Near(p.Interval,4.5);Near(p.HealthMultiplier,1);Near(p.DamageMultiplier,1);Near(p.Experience,20);});
        Test("survival sixty-second progression",()=>{var p=SurvivalRules.Evaluate(60);Near(p.Tier,3);Near(p.Batch,5);Near(p.Interval,4.1);Near(p.HealthMultiplier,1.4);Near(p.DamageMultiplier,1.3);Near(p.SpeedMultiplier,1.05);});
        Test("survival curve grows monotonically",()=>{var previous=SurvivalRules.Evaluate(0);for(int s=1;s<3600;s++){var p=SurvivalRules.Evaluate(s);Check(p.Batch>=previous.Batch&&p.Interval<=previous.Interval&&p.HealthMultiplier>=previous.HealthMultiplier&&p.DamageMultiplier>=previous.DamageMultiplier);previous=p;}});
        Test("survival scaling is bounded",()=>{var p=SurvivalRules.Evaluate(float.MaxValue);Near(p.Batch,14);Near(p.Interval,1.25);Near(p.HealthMultiplier,20);Near(p.DamageMultiplier,12);Near(p.SpeedMultiplier,1.75);});
        Test("survival invalid clock rejected",()=>{Throws<ArgumentOutOfRangeException>(()=>SurvivalRules.Evaluate(float.NaN));Near(SurvivalRules.Evaluate(-1).Batch,3);});
        Test("arc baseline range and cooldown",()=>{var a=ArcSlashRules.Evaluate(1);Near(a.Reach,3.2);Near(a.Cooldown,6);});
        Test("arc range upgrade changes its reach",()=>{var a=ArcSlashRules.Evaluate(1,1.15f,1);Near(a.Reach,3.68);Near(a.Cooldown,6);});
        Test("arc frequency upgrade shortens cooldown",()=>{var a=ArcSlashRules.Evaluate(1,1,1.15f);Near(a.Reach,3.2);Near(a.Cooldown,6/1.15);});
        Test("arc progression caps and finite parameters",()=>{var a=ArcSlashRules.Evaluate(100,100,100);Near(a.Reach,15);Near(a.Cooldown,0.8);Throws<ArgumentOutOfRangeException>(()=>ArcSlashRules.Evaluate(1,float.NaN,1));});
        Test("arc frontal sector includes flanks but excludes rear",()=>{Check(ArcSlashRules.InSector(2,0,0.3f,3.2f));Check(ArcSlashRules.InSector(1.4f,1.7f,0.3f,3.2f));Check(!ArcSlashRules.InSector(-2,0,0.3f,3.2f));Check(!ArcSlashRules.InSector(0.5f,3,0.1f,3.2f));});
        Test("arc range limits respect victim radius",()=>{Check(ArcSlashRules.InSector(3.4f,0,0.3f,3.2f));Check(!ArcSlashRules.InSector(3.6f,0,0.3f,3.2f));});

        Test("warrior catalog contains nine basic and eight active skill routes",()=>{Near(WarriorCards.All.Length,17);Near(WarriorCards.All.Count(WarriorCards.IsBasic),9);});
        Test("basic selection capped at five distinct slots",()=>{var b=new WarriorLoadout();for(int i=0;i<5;i++)Check(b.Upgrade((WarriorCard)i));Check(!b.Upgrade(WarriorCard.Lifesteal));Near(b.BasicSlots,5);});
        Test("skill selection capped separately at five slots",()=>{var b=new WarriorLoadout();foreach(var id in new[]{WarriorCard.BladeDirections,WarriorCard.Rage,WarriorCard.ArcDamage,WarriorCard.Charge,WarriorCard.DashCooldown})Check(b.Upgrade(id));Check(!b.Upgrade(WarriorCard.Invulnerability));Check(b.Upgrade(WarriorCard.MoveSpeed));Near(b.SkillSlots,5);Near(b.BasicSlots,1);});
        Test("owned routes may level while slots are full",()=>{var b=new WarriorLoadout();for(int i=0;i<5;i++)b.Upgrade((WarriorCard)i);Check(b.Upgrade(WarriorCard.Attack));Near(b.Rank(WarriorCard.Attack),2);});
        Test("all cards respect their individual rank caps",()=>{foreach(var id in WarriorCards.All){var b=new WarriorLoadout();for(int i=0;i<WarriorCards.MaxRank(id);i++)Check(b.Upgrade(id));Check(!b.Upgrade(id));Near(b.Rank(id),WarriorCards.MaxRank(id));}});
        Test("offers are eligible unique and contain both categories",()=>{var b=new WarriorLoadout();var offer=b.Offer(12);Near(offer.Distinct().Count(),3);Check(offer.Any(WarriorCards.IsBasic)&&offer.Any(id=>!WarriorCards.IsBasic(id)));Check(offer.All(b.CanUpgrade));});
        Test("full build cannot roll invalid new routes",()=>{var b=new WarriorLoadout();foreach(int i in new[]{0,1,2,3,4,9,11,12,13,15})for(int rank=0;rank<5;rank++)b.Upgrade((WarriorCard)i);Near(b.Eligible().Count,0);Near(b.Offer(7).Length,0);});
        Test("spending new card choice does not grant legacy range or speed",()=>{var p=new ExperienceProgression();p.AddExperience(150);Check(p.SpendChoice());Near(p.RangeRanks,0);Near(p.SpeedRanks,0);Near(p.DamageRanks,0);Check(!p.SpendChoice());});
        Test("maxed loadout can clear pending choices",()=>{var p=new ExperienceProgression();p.AddExperience(1000);p.ClearPending();Near(p.PendingChoices,0);});
        Test("cooldown reduction affects every warrior action",()=>{var b=new WarriorLoadout();foreach(WarriorAction action in Enum.GetValues(typeof(WarriorAction)))Check(WarriorRules.Cooldown(action,b,0.3f)<WarriorRules.Cooldown(action,b,0));});
        Test("rage attack speed accelerates every primary and charge while preserving special cooldowns",()=>{var b=new WarriorLoadout();Near(WarriorRules.Cooldown(WarriorAction.Blade,b,0,2),.375);Near(WarriorRules.Cooldown(WarriorAction.Arc,b,0,2),.75);Near(WarriorRules.Cooldown(WarriorAction.Dash,b,0,2),.55);Near(WarriorRules.ChargeTime(b,2),.7);Near(WarriorRules.Cooldown(WarriorAction.Rage,b,0,2),12);Near(WarriorRules.Cooldown(WarriorAction.Invulnerability,b,0,2),10);Near(WarriorRules.Cooldown(WarriorAction.Ultimate,b,0,2),20);});
        Test("charge card scales speed radius and damage",()=>{var b=new WarriorLoadout();float before=WarriorRules.ChargeTime(b);for(int i=0;i<5;i++)b.Upgrade(WarriorCard.Charge);Check(WarriorRules.ChargeTime(b)<before);Check(WarriorRules.ChargeRange(b)>1.6f);Check(WarriorRules.ChargeDamage(b)>2);});
        Test("max arc card unlocks range bonus",()=>{var b=new WarriorLoadout();for(int i=0;i<2;i++)b.Upgrade(WarriorCard.ArcDamage);Near(WarriorRules.ArcReach(b),4.1);b.Upgrade(WarriorCard.ArcDamage);Near(WarriorRules.ArcReach(b),4.92);});
        Test("dash card reduces interval by one quarter at three ranks",()=>{var b=new WarriorLoadout();for(int i=0;i<5;i++)b.Upgrade(WarriorCard.DashCooldown);Near(WarriorRules.Cooldown(WarriorAction.Dash,b,0),.825);});
        Test("blade baseline reaches beyond three metres while cards extend it further",()=>{var b=new WarriorLoadout();Near(WarriorRules.BladeReach(b),3.2);Check(SwordAttackGeometry.Intersects(3,0,.3f,WarriorRules.BladeReach(b),.2f));b.Upgrade(WarriorCard.BladeReach);Near(WarriorRules.BladeReach(b),3.95);});
        Test("skill three revised cooldowns retain reduction and bounded floors",()=>{var b=new WarriorLoadout();Near(WarriorRules.Cooldown(WarriorAction.Dash,b,0),1.1);Near(WarriorRules.Cooldown(WarriorAction.Invulnerability,b,0),10);Near(WarriorRules.Cooldown(WarriorAction.Dash,b,.2f),.88);});
        Test("dash impact buff scales with actual attack and upgrade rank",()=>{var b=new WarriorLoadout();Near(WarriorRules.DashDamage(b,12),75.6,.001);Near(WarriorRules.DashDamage(b,20),90,.001);b.Upgrade(WarriorCard.DashBlast);Near(WarriorRules.DashDamage(b,12),107.1,.001);});
        Test("rage and invulnerability upgrades extend durations",()=>{var b=new WarriorLoadout();b.Upgrade(WarriorCard.Rage);b.Upgrade(WarriorCard.Invulnerability);Near(WarriorRules.RageDuration(b),7);Near(WarriorRules.InvulnerableDuration(b),2+5f/6);});
        Test("charged refund grows with targets with bounded floor",()=>{Check(WarriorRules.Refund(8,4)>WarriorRules.Refund(8,1));Near(WarriorRules.Refund(8,100),6);});
        Test("cooldown reset and hit refund preserve tag lifecycle",()=>{var a=Actor();var skill=Ability("Charge");skill.CooldownSeconds=8;skill.CastSeconds=0;a.Grant(skill);a.TryActivate("Charge");a.Tick(1);a.SetCooldownRemaining("Charge",4);Near(a.CooldownRemaining("Charge"),4);a.Tick(4);Check(!a.Tags.Has("Cooldown.Charge"));a.SetCooldownRemaining("Charge",3);Check(a.Tags.Has("Cooldown.Charge"));a.SetCooldownRemaining("Charge",0);Check(!a.Tags.Has("Cooldown.Charge"));});
        Test("cooldown timer rejects invalid values",()=>{var a=Actor();a.Grant(Ability());Throws<ArgumentOutOfRangeException>(()=>a.SetCooldownRemaining("Claw",double.NaN));});

        Test("elite level preserves XP and ordinary queued choices without minting XP",()=>{var p=new ExperienceProgression();p.AddExperience(165);int choices=p.PendingChoices;long xp=p.TotalExperience;Check(p.GrantLevel());Near(p.Level,3);Near(p.Experience,15);Near(p.PendingChoices,choices);Check(p.TotalExperience==xp);});
        Test("elite level cap cannot store negative experience",()=>{var p=new ExperienceProgression(99);Check(p.GrantLevel());Near(p.Experience,0);Check(!p.GrantLevel());Near(p.Level,100);Near(p.PendingChoices,0);});
        Test("special catalog supplies three evolutions and eight unique general cards",()=>{Near(SpecialCards.All.Length,11);Near(SpecialCards.All.Count(SpecialCards.Evolution),3);Check(SpecialCards.All.Select(SpecialCards.Name).Distinct().Count()==11);});
        Test("unmastered skills cannot receive an evolution",()=>{var b=new WarriorLoadout();Check(!b.TakeSpecial(SpecialCard.BladeEvolution));Check(b.OfferSpecial(1).All(id=>!SpecialCards.Evolution(id)));});
        Test("mastered evolution is guaranteed across randomized elite offers",()=>{var b=new WarriorLoadout();foreach(var card in new[]{WarriorCard.BladeDirections,WarriorCard.Rage})for(int i=0;i<3;i++)b.Upgrade(card);for(int seed=0;seed<100;seed++){var offer=b.OfferSpecial(seed);Near(offer.Length,3);Check(offer.Contains(SpecialCard.BladeEvolution)&&offer.Distinct().Count()==3);}});
        Test("specials are unique and do not consume ordinary route slots",()=>{var b=new WarriorLoadout();Check(b.TakeSpecial(SpecialCard.Goliath));Check(!b.TakeSpecial(SpecialCard.Goliath));Near(b.BasicSlots,0);Near(b.SkillSlots,0);Check(b.OfferSpecial(2).All(id=>id!=SpecialCard.Goliath));});
        Test("back to basics removes ultimate routes from ordinary offerings",()=>{var b=new WarriorLoadout();b.TakeSpecial(SpecialCard.BackToBasics);Check(b.Eligible().All(id=>WarriorCards.Skill(id)!=4));});
        Test("two mastered skill evolutions are both included in an elite choice",()=>{var b=new WarriorLoadout();foreach(var card in new[]{WarriorCard.BladeDirections,WarriorCard.Rage,WarriorCard.ArcDamage,WarriorCard.Charge})for(int i=0;i<3;i++)b.Upgrade(card);var offer=b.OfferSpecial(4);Check(offer.Contains(SpecialCard.BladeEvolution)&&offer.Contains(SpecialCard.ArcEvolution)&&offer.Length==3);});
        Test("damage reduction multiplier applies before shield and health",()=>{var s=Actor();var t=Actor();t.Attributes.SetBase("Armor",0);t.Attributes.Define("DamageTakenMultiplier",.75f);t.Attributes.SetBase("Shield",10);float hp=t.Attributes.Get("Health");Near(DamageExecution.Apply(s,t,40),20);Near(t.Attributes.Get("Shield"),0);Near(t.Attributes.Get("Health"),hp-20);});
        Test("exhausted special pool yields no duplicate choices",()=>{var b=new WarriorLoadout();foreach(var id in SpecialCards.All)if(!SpecialCards.Evolution(id))Check(b.TakeSpecial(id));Near(b.OfferSpecial(5).Length,0);});
        Test("wind guard gives eight percent per target with a five-target ceiling",()=>{Near(WarriorRules.WindGuardReduction(0),0);Near(WarriorRules.WindGuardReduction(1),.08);Near(WarriorRules.WindGuardReduction(2),.16);Near(WarriorRules.WindGuardReduction(5),.4);Near(WarriorRules.WindGuardReduction(int.MaxValue),.4);Near(WarriorRules.WindGuardReduction(-10),0);Near(WarriorRules.WindGuardDuration,3);});
        Test("wind guard expires without removing another source of damage reduction",()=>{var p=Actor();p.Attributes.Define("DamageTakenMultiplier",.75f);p.ApplyEffect(new GameplayEffectDefinition{Id="WindGuard",Duration=EffectDuration.Timed,DurationSeconds=3,Modifiers=new[]{new GameplayModifier("DamageTakenMultiplier",ModifierOperation.Multiply,.6f)}});Near(p.Attributes.Get("DamageTakenMultiplier"),.45);p.Tick(3);Near(p.Attributes.Get("DamageTakenMultiplier"),.75);});
        Test("wind guard reduces the hit before the shield absorbs it",()=>{var p=Actor();var enemy=Actor();p.Attributes.SetBase("Armor",0);p.Attributes.SetBase("Shield",36);p.Attributes.Define("DamageTakenMultiplier",.6f);Near(DamageExecution.Apply(enemy,p,100),24);Near(p.Attributes.Get("Shield"),0);Near(p.Attributes.Get("Health"),76);});
        Test("ten-minute conservative kill and pickup budget completes at least eight routes",()=>{var pacing=new ExperiencePacing();var xp=new ExperienceProgression();var b=new WarriorLoadout();var routes=new[]{WarriorCard.MoveSpeed,WarriorCard.Regeneration,WarriorCard.MaxHealth,WarriorCard.Armor,WarriorCard.Attack,WarriorCard.BladeDirections,WarriorCard.Rage,WarriorCard.ArcDamage,WarriorCard.UltimateDamage,WarriorCard.UltimateBuff};int kills=0,choices=0;for(int t=1;t<600;t++){if(t%120==0)xp.GrantLevel();if(t%2!=0)continue;kills++;if(kills%5==0)continue;xp.AddExperience(pacing.Claim(SurvivalRules.Evaluate(t).Experience,t));while(xp.PendingChoices>0){var id=routes.Where(b.CanUpgrade).OrderBy(card=>b.Rank(card)>=WarriorCards.MaxRank(card)-1?1:0).ThenBy(card=>WarriorCards.MaxRank(card)).FirstOrDefault();if(routes.Any(b.CanUpgrade)){Check(b.Upgrade(id));choices++;}Check(xp.SpendChoice());}}Check(kills==299&&choices>=32);Check(routes.Count(card=>b.Rank(card)==WarriorCards.MaxRank(card))>=8);});
        Test("every basic route can finish at rank three without using a sixth slot",()=>{var b=new WarriorLoadout();for(int i=0;i<5;i++){for(int rank=0;rank<3;rank++)Check(b.Upgrade((WarriorCard)i));Check(!b.Upgrade((WarriorCard)i));}Near(b.BasicSlots,5);});
        Test("screen ring contracts to the captured viewport edge and never inside it",()=>{var layout=new ScreenCircleLayout(new BossArenaBounds(-10,10,-8,8));Near(ScreenCircleLayout.OutsideOffset(0),4);Near(ScreenCircleLayout.OutsideOffset(5),4);Near(ScreenCircleLayout.OutsideOffset(1000),0);for(int i=0;i<layout.Count;i++){var slot=layout.Slot(i,layout.Count,ScreenCircleLayout.OutsideOffset(100));Near(Math.Sqrt(slot.X*slot.X+slot.Z*slot.Z),10,.0001);}});
        Test("screen ring density leaves no walking-sized gap at supported view widths",()=>{foreach(float width in new[]{10f,20f,45f}){var layout=new ScreenCircleLayout(new BossArenaBounds(-width/2,width/2,-8,8),.123f);Check(layout.Count>=64&&layout.Count<=192);for(int i=0;i<layout.Count;i++){var a=layout.Slot(i,layout.Count);var b=layout.Slot((i+1)%layout.Count,layout.Count);double gap=Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Z-b.Z)*(a.Z-b.Z));Check(gap<1.25);}}});
        Test("screen ring targets are independent of subsequent player movement",()=>{var layout=new ScreenCircleLayout(new BossArenaBounds(90,110,-108,-92),.25f);var before=layout.Slot(5,layout.Count);var after=layout.Slot(5,layout.Count,ScreenCircleLayout.OutsideOffset(float.MaxValue));Near(before.X,after.X);Near(before.Z,after.Z);});
        Test("equal minute kill budgets grant equal progression throughout ten minutes",()=>{var p=new ExperienceProgression();int previous=0;for(int minute=0;minute<10;minute++){for(int kill=1;kill<=30;kill++)if(kill%5!=0)p.AddExperience(SurvivalRules.Evaluate(minute*60).Experience);int earned=p.PendingChoices-previous;Check(earned>=3&&earned<=4);previous=p.PendingChoices;}Near(p.PendingChoices,32);});
        Test("final elite completion starts a fresh two-minute boss delay",()=>{var s=new BossArrivalSchedule();Check(!s.Due(10000));for(int i=1;i<=3;i++)Check(s.RecordDefeat(i,i*120));Check(!s.ArrivalTime.HasValue&&!s.Due(600));Check(s.RecordDefeat(4,670));Near(s.ArrivalTime.Value,790);Check(!s.Due(789.99f)&&s.Due(790));Check(!s.RecordDefeat(4,900));Near(s.ArrivalTime.Value,790);});
        Test("out of order elite kills still wait for all four",()=>{var s=new BossArrivalSchedule();Check(s.RecordDefeat(4,500));Check(s.RecordDefeat(2,510));Check(s.RecordDefeat(1,520));Check(!s.ArrivalTime.HasValue);Check(s.RecordDefeat(3,700));Near(s.ArrivalTime.Value,820);Check(!s.RecordDefeat(0,800)&&!s.RecordDefeat(5,800));Throws<ArgumentOutOfRangeException>(()=>s.Due(float.NaN));});
        Test("circle compensates ground tilt and remains round in projection",()=>{float scale=1.22f;var c=new ScreenCircleLayout(new BossArenaBounds(-10,10,-7,7),.13f,scale);for(int i=0;i<c.Count;i++){var s=c.Slot(i,c.Count);Near(Math.Sqrt(s.X*s.X+s.Z*s.Z/(scale*scale)),10,.0001);}Near(c.Bounds.MaxX,10);Check(c.Bounds.MaxZ>7);});
        var pacingReport=new List<object>();
        Test("time pacing holds minute upgrades steady as kill speed increases twenty-fivefold",()=>{var p=new ExperienceProgression();var pace=new ExperiencePacing();int[] killsPerMinute={12,18,30,45,70,100,140,190,240,300};int previous=0;for(int minute=0;minute<10;minute++){int kills=killsPerMinute[minute],picked=0,granted=0;for(int k=1;k<=kills;k++){if(k%5==0)continue;picked++;double time=minute*60d+k*60d/kills;int reward=pace.Claim(20,time);granted+=reward;p.AddExperience(reward);}int upgrades=p.PendingChoices-previous;Check(upgrades>=3&&upgrades<=4,"minute "+(minute+1)+" upgrades "+upgrades);pacingReport.Add(new{minute=minute+1,kills,picked,granted,upgrades});previous=p.PendingChoices;}Check(p.PendingChoices>=31&&p.PendingChoices<=33);});
        Test("mass late kills cannot bypass the time allowance",()=>{var slow=new ExperiencePacing();var fast=new ExperiencePacing();for(int second=1;second<=600;second++){if(second%2==0)slow.Claim(20,second);for(int kill=0;kill<50;kill++)fast.Claim(20,second);}Near(slow.Granted,4950);Near(fast.Granted,4950);});
        Test("fractional loot retains time-scaled XP even at very high kill frequency",()=>{var pace=new ExperiencePacing();for(int i=1;i<=60000;i++)pace.Claim(2,i/100d);Near(pace.Granted,4950);Near(pace.Fraction,0,.00001);});
        Test("same-frame swarms and hoarded orbs cannot create a level burst",()=>{var pace=new ExperiencePacing();int sum=0;for(int i=0;i<1000;i++)sum+=pace.Claim(20,300);Near(sum,75);Check(sum<new ExperienceProgression().ExperienceNeeded);});
        Test("time alone grants no experience and long inactivity keeps less than one level",()=>{var pace=new ExperiencePacing();Near(pace.Granted,0);Near(pace.Claim(0,100000),0);Near(pace.Granted,0);Near(pace.Claim(int.MaxValue,100000),75);Near(pace.Claim(int.MaxValue,100000),0);});
        Test("short pickup gaps recover without an unlimited stored allowance",()=>{var pace=new ExperiencePacing();pace.Claim(20,2);pace.Claim(20,4);pace.Claim(20,6);Near(pace.Claim(20,10),33);Near(pace.Granted,82);Check(pace.Claim(20,70)<=60);Check(pace.Claim(20,70)<=15);});
        Test("elite direct levels do not consume ordinary time pacing",()=>{var pace=new ExperiencePacing();var p=new ExperienceProgression();for(int i=1;i<=600;i++){if(i%120==0)p.GrantLevel();p.AddExperience(pace.Claim(20,i));}Near(pace.Granted,4950);Near(p.PendingChoices,33);Near(p.Level,39);});
        Test("paused game clock cannot accumulate XP through repeated collection calls",()=>{var pace=new ExperiencePacing();pace.Claim(20,10);int before=(int)pace.Granted;for(int i=0;i<100;i++)pace.Claim(20,10);Near(pace.Granted,75);Check(pace.Granted-before<=15);});
        Test("new run or a rewound clock resets fractional XP and old time credit",()=>{var pace=new ExperiencePacing();pace.Claim(20,20);Near(pace.Claim(20,0),0);Near(pace.Granted,0);Near(pace.Claim(20,2),16);pace.Reset(100);Near(pace.Claim(20,101),8);});
        Test("invalid pacing input cannot mutate the earned total",()=>{var pace=new ExperiencePacing();pace.Claim(20,2);long before=pace.Granted;Throws<ArgumentOutOfRangeException>(()=>pace.Claim(-1,20));Throws<ArgumentOutOfRangeException>(()=>pace.Claim(1,double.NaN));Throws<ArgumentOutOfRangeException>(()=>pace.Reset(-1));Near(pace.Granted,before);});
        Test("primary damage order remains arc then dash then blade at matching upgrade strengths",()=>{for(int rank=0;rank<=3;rank++){var b=new WarriorLoadout();for(int i=0;i<rank;i++){b.Upgrade(WarriorCard.ArcDamage);b.Upgrade(WarriorCard.DashCooldown);}foreach(float attack in new[]{0f,12f,40f,100f})Check(WarriorRules.ArcDamage(b,attack)>WarriorRules.DashDamage(b,attack)&&WarriorRules.DashDamage(b,attack)>WarriorRules.BladeDamage(attack));}});
        Test("primary frequency order survives card ranks rage reduction caps and arc evolution",()=>{for(int rank=0;rank<=3;rank++){var b=new WarriorLoadout();for(int i=0;i<rank;i++)b.Upgrade(WarriorCard.DashCooldown);foreach(float speed in new[]{1f,2f,3f,10f})foreach(float cdr in new[]{0f,.3f,.65f}){float blade=WarriorRules.Cooldown(WarriorAction.Blade,b,cdr,speed),dash=WarriorRules.Cooldown(WarriorAction.Dash,b,cdr,speed),arc=WarriorRules.Cooldown(WarriorAction.Arc,b,cdr,speed)*.75f;Check(blade<dash&&dash<arc);}}});
        Test("ring waits a full minute after arrival before its second contraction",()=>{Near(EncirclementRules.ResumedRadius(10,0),10);Near(EncirclementRules.ResumedRadius(10,59.99f),10);Near(EncirclementRules.ResumedRadius(10,60),10);Near(EncirclementRules.ResumedRadius(10,70),8.4,.001);Near(EncirclementRules.ResumedRadius(10,1000),EncirclementRules.MinimumRadius);Check(EncirclementRules.Lifetime>=180);});
        Test("second-stage circle retains its shape instead of moving its center",()=>{var c=new ScreenCircleLayout(new BossArenaBounds(0,20,0,16),.1f,1.2f);for(int i=0;i<c.Count;i++){var s=c.SlotAtRadius(i,c.Count,6);Near(Math.Sqrt((s.X-10)*(s.X-10)+(s.Z-8)*(s.Z-8)/1.44f),6,.0001);}});
        Test("heavy enemy cadence stays bounded and ranged pressure is increased",()=>{Near(SurvivalRules.FirstHeavy,35);Near(SurvivalRules.HeavyLimit(0),3);Near(SurvivalRules.HeavyLimit(600),12);Near(SurvivalRules.HeavyInterval(float.MaxValue),6);Check(SurvivalRules.RangedInterval(600)<SurvivalRules.RangedInterval(0));});
        Test("chosen elite appearances alternate on all four scheduled waves",()=>{Check(EliteVisualRules.ForOrdinal(1)==EliteAppearance.AshAntlerPriest);Check(EliteVisualRules.ForOrdinal(2)==EliteAppearance.HollowBellWarden);Check(EliteVisualRules.ForOrdinal(3)==EliteAppearance.LanternMothMatron);Check(EliteVisualRules.ForOrdinal(4)==EliteAppearance.AshAntlerPriest);});
        Test("elite art identity has distinct resource libraries and readable names",()=>{Check(EliteVisualRules.Resource(EliteAppearance.AshAntlerPriest)!=EliteVisualRules.Resource(EliteAppearance.HollowBellWarden));Check(EliteVisualRules.Name(EliteAppearance.AshAntlerPriest)=="灰烬鹿祭司"&&EliteVisualRules.Name(EliteAppearance.HollowBellWarden)=="荒钟行者");});
        Test("elite appearance selection rejects invalid configuration",()=>{Throws<ArgumentOutOfRangeException>(()=>EliteVisualRules.ForOrdinal(0));Throws<ArgumentOutOfRangeException>(()=>EliteVisualRules.Resource((EliteAppearance)9));});
        Test("rapid critical burst merges without refreshing the fixed impulse",()=>{var shake=new CriticalShakeEnvelope();Check(shake.TryImpulse());shake.Advance(.05f);float left=shake.Remaining;for(int i=0;i<100;i++)Check(!shake.TryImpulse());Near(shake.Remaining,left);Near(shake.Accepted,1);Near(shake.Merged,100);shake.Advance(.1f);Near(shake.Remaining,0);Check(!shake.TryImpulse());});
        Test("continuous critical spam leaves a long still interval between impulses",()=>{var shake=new CriticalShakeEnvelope();int resting=0;for(int i=0;i<1000;i++){for(int j=0;j<12;j++)shake.TryImpulse();shake.Advance(.01f);if(shake.Remaining==0)resting++;}Check(shake.Accepted>=20&&shake.Accepted<=23);Check(resting>=650);});
        Test("paused critical envelope does not drain or queue a later impulse",()=>{var s=new CriticalShakeEnvelope();s.TryImpulse();s.Advance(.03f);float left=s.Remaining;s.Advance(0);Near(s.Remaining,left);s.Advance(1);Near(s.Remaining,0);Near(s.Accepted,1);s.Reset();Check(s.TryImpulse());Near(s.Accepted,1);Throws<ArgumentOutOfRangeException>(()=>s.Advance(-1));});
        Test("whirlwind sweep finds the first surface and rejects targets past the step",()=>{float entry;Check(WhirlwindContact.TryEntry(2,0,3,.95f,out entry));Near(entry,1.05,.0001);Check(!WhirlwindContact.TryEntry(4,0,1,.95f,out entry));Check(!WhirlwindContact.TryEntry(1,1,3,.95f,out entry));Check(!WhirlwindContact.TryEntry(-2,0,3,.95f,out entry));});
        Test("whirlwind sweep preserves grazing contact and starts inside a blocker",()=>{float entry;Check(WhirlwindContact.TryEntry(.2f,0,.1f,.95f,out entry));Near(entry,0);Check(WhirlwindContact.TryEntry(2,.95f*.95f,2,.95f,out entry));Near(entry,2);});
        Test("late hollow stumps grow in frequency and population without exceeding caps",()=>{float last=25;int cap=0;for(int t=0;t<=1000;t+=10){float interval=SurvivalRules.HeavyInterval(t);int next=SurvivalRules.HeavyLimit(t);Check(interval<=last&&interval>=6);Check(next>=cap&&next<=12);last=interval;cap=next;}Check(SurvivalRules.HeavyInterval(540)<SurvivalRules.HeavyInterval(240));});
        Test("control-immune boss rejects hard control before its tags or modifiers attach",()=>{var boss=Actor();boss.Tags.Add("State.ControlImmune");foreach(var tag in new[]{"State.Stunned","State.Airborne","State.HitReact","State.Rooted","State.Silenced","State.Frozen","State.Feared","State.Taunted"}){var handle=boss.ApplyEffect(new GameplayEffectDefinition{Id="Test.Control",Duration=EffectDuration.Timed,DurationSeconds=2,GrantedTags=new[]{tag}});Check(!handle.IsValid&&!boss.Tags.Has(tag));}});
        Test("control immunity rejects slow but keeps damage bleed and beneficial effects",()=>{var boss=Actor();boss.Tags.Add("State.ControlImmune");Check(!boss.ApplyEffect(new GameplayEffectDefinition{Id="Test.Slow",Duration=EffectDuration.Timed,DurationSeconds=2,Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,.5f)}}).IsValid);Check(boss.ApplyEffect(new GameplayEffectDefinition{Id="Test.Bleed",Duration=EffectDuration.Timed,DurationSeconds=2,PeriodSeconds=.5f,GrantedTags=new[]{"Debuff.Bleeding"},Modifiers=new[]{new GameplayModifier("Health",ModifierOperation.Add,-1)}}).IsValid);Check(boss.ApplyEffect(new GameplayEffectDefinition{Id="Test.Haste",Duration=EffectDuration.Timed,DurationSeconds=2,Modifiers=new[]{new GameplayModifier("MoveSpeed",ModifierOperation.Multiply,1.5f)}}).IsValid);});
        Test("ordinary actors keep their normal control susceptibility",()=>{var a=Actor();Check(a.ApplyEffect(new GameplayEffectDefinition{Id="Test.Stun",Duration=EffectDuration.Timed,DurationSeconds=1,GrantedTags=new[]{"State.Stunned"}}).IsValid);Check(a.Tags.Has("State.Stunned"));a.Tick(1);Check(!a.Tags.Has("State.Stunned"));});
        Test("gunner and sword ordinary cards stay isolated across random offers",()=>{var sword=new WarriorLoadout();var gun=new WarriorLoadout(true);for(int i=0;i<500;i++){foreach(var id in sword.Offer(i))Check((int)id<20);foreach(var id in gun.Offer(i))Check(WarriorCards.IsBasic(id)||(int)id>=20);}Check(!sword.CanUpgrade(WarriorCard.MGMagazine)&&!gun.CanUpgrade(WarriorCard.BladeDirections));});
        Test("gunner never receives echo or sword evolutions and sword never receives gun specials",()=>{var sword=new WarriorLoadout();var gun=new WarriorLoadout(true);for(int i=0;i<500;i++){foreach(var id in gun.OfferSpecial(i))Check(id!=SpecialCard.Echo&&id!=SpecialCard.BladeEvolution&&id!=SpecialCard.ArcEvolution&&id!=SpecialCard.DashEvolution);foreach(var id in sword.OfferSpecial(i))Check((int)id<11);}Check(!gun.TakeSpecial(SpecialCard.Echo)&&!sword.TakeSpecial(SpecialCard.LastRound));});
        Test("gunner mastery unlocks only its matching evolutions",()=>{var g=new WarriorLoadout(true);Check(!g.TakeSpecial(SpecialCard.GunMG));for(int i=0;i<3;i++){Check(g.Upgrade(WarriorCard.MGMagazine));Check(g.Upgrade(WarriorCard.MGMechanism));}Check(g.Mastered(1)&&!g.Mastered(2));Check(Array.IndexOf(g.OfferSpecial(1),SpecialCard.GunMG)>=0);Check(g.TakeSpecial(SpecialCard.GunMG));Near(GunnerRules.Magazine(g,1),140);});
        Test("gunner route cap remains five basic and five skills with three ranks",()=>{var g=new WarriorLoadout(true);for(int i=0;i<5;i++)for(int j=0;j<3;j++)Check(g.Upgrade(GunnerRules.Cards[i]));Check(!g.CanUpgrade(WarriorCard.Lifesteal));for(int i=9;i<14;i++)for(int j=0;j<3;j++)Check(g.Upgrade(GunnerRules.Cards[i]));Near(g.SkillSlots,5);Check(!g.CanUpgrade(WarriorCard.ArtilleryPower));});
        Test("magazine reload blocks firing and ticking refills exactly once",()=>{var g=new GunMagazine(4);for(int i=0;i<4;i++)Check(g.Consume(1));Check(!g.Consume(1));Check(g.BeginReload(2));Check(!g.BeginReload(1)&&!g.Consume(1));g.Tick(1);Near(g.Ammo,0);g.Tick(1);Near(g.Ammo,4);g.Tick(10);Near(g.Ammo,4);});
        Test("two independent magazines continue background reload without resetting on switch",()=>{var a=new GunMagazine(40);var b=new GunMagazine(4);a.Consume(20);b.Consume(2);a.BeginReload(2.4f);b.BeginReload(2);a.Tick(2);b.Tick(2);Near(a.Ammo,20);Near(b.Ammo,4);a.Tick(.5f);Near(a.Ammo,40);});
        Test("cooldown reduction changes recharge reload and special but never gun fire cadence",()=>{var g=new WarriorLoadout(true);float rate=GunnerRules.Interval(g,1),reload=GunnerRules.Reload(g,1);g.Upgrade(WarriorCard.CooldownReduction);Near(GunnerRules.Interval(g,1),rate);Near(GunnerRules.Reload(g,1),reload);Check(GunnerRules.Cooldown(reload,.6f)<reload);Check(GunnerRules.SpecialCooldown(g,.6f)<GunnerRules.SpecialCooldown(g,0));Check(GunnerRules.BarrelRecharge(g,.6f)<GunnerRules.BarrelRecharge(g,0));});
        Test("all gunner cards have valid display names caps and bounded formulas",()=>{var g=new WarriorLoadout(true);foreach(var id in GunnerRules.Cards){Check(!string.IsNullOrWhiteSpace(WarriorCards.Name(id)));Check(!string.IsNullOrWhiteSpace(WarriorCards.Description(id,0)));if((int)id>=20)Near(WarriorCards.MaxRank(id),3);}foreach(var id in GunnerRules.Specials){Check(!string.IsNullOrWhiteSpace(SpecialCards.Name(id)));Check(!string.IsNullOrWhiteSpace(SpecialCards.Description(id)));}Near(GunnerRules.BarrelCapacity(g),3);Near(GunnerRules.Magazine(g,2),4);});
        Test("gunner two-pose gait has the same phase at 30 and 120 FPS",()=>{var slow=new GunnerGait();var fast=new GunnerGait();for(int i=0;i<60;i++)slow.Advance(4,1f/30);for(int i=0;i<240;i++)fast.Advance(4,1f/120);Near(slow.Phase,fast.Phase,.0001);Check(slow.Moving&&fast.Moving);});
        Test("gunner walk and sprint animation stay below four pose changes per second",()=>{foreach(float speed in new[]{4f,6.4f,100f}){var gait=new GunnerGait();int swaps=0,last=0;for(int i=0;i<240;i++){gait.Advance(speed,1f/120);if(gait.Frame!=last){swaps++;last=gait.Frame;}}Check(swaps>=4&&swaps<=7,"too many pose changes: "+swaps);}});
        Test("gunner gait ignores tiny movement and freezes during pause",()=>{var gait=new GunnerGait();gait.Advance(4,.3f);float phase=gait.Phase;gait.Advance(100,0);Near(gait.Phase,phase);gait.Advance(.03f,.15f);Check(!gait.Moving&&gait.Frame==0);Throws<ArgumentOutOfRangeException>(()=>gait.Advance(1,-1));});
        Test("partial reload cancels without creating ammunition but empty reload cannot cancel",()=>{var g=new GunMagazine(4);g.Consume(2);g.BeginReload(1.5f);g.Tick(.3f);Check(g.CancelReload());Near(g.Ammo,2);g.Consume(2);g.BeginReload(1.5f);Check(!g.CancelReload());});
        Test("borrowed reload time is spent now with a minimum elapsed reload duration",()=>{var g=new GunMagazine(4);g.Consume(4);g.BeginReload(1.5f);Near(g.Accelerate(10),.85);g.Tick(.64f);Check(g.Reloading&&g.Ammo==0);g.Tick(.02f);Check(!g.Reloading&&g.Ammo==4);Near(g.Accelerate(.3f),0);});
        Test("new gunner rank formulas preserve three-rank unlocks and distinct cadences",()=>{var g=new WarriorLoadout(true);Near(GunnerRules.Reload(g,1),1.8);Near(GunnerRules.Reload(g,2),1.5);Near(GunnerRules.FragmentThreshold(g),5);Near(GunnerRules.BarrelRecharge(g,0),4.5);for(int i=0;i<3;i++){g.Upgrade(WarriorCard.MGMechanism);g.Upgrade(WarriorCard.SGRecoil);g.Upgrade(WarriorCard.BarrelStock);}Near(GunnerRules.FragmentThreshold(g),3);Near(GunnerRules.SpecialCooldown(g,0),3.5);Near(GunnerRules.BarrelCapacity(g),5);Near(GunnerRules.BarrelLimit(g),10);Check(GunnerRules.Interval(g,1)<GunnerRules.Interval(g,2));});
        Console.WriteLine("RESULT: " + (Results.Count - failures) + "/" + Results.Count + " passed");
        string path = args.Length > 0 ? args[0] : "test-results.json";
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),"pacing-minute-report.json"),JsonSerializer.Serialize(pacingReport,new JsonSerializerOptions{WriteIndented=true}));
        File.WriteAllText(path, JsonSerializer.Serialize(new {total = Results.Count, passed = Results.Count - failures, failures, results = Results}, new JsonSerializerOptions {WriteIndented = true}));
        return failures == 0 ? 0 : 1;
    }
}
