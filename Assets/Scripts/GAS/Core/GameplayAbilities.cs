using System;
using System.Collections.Generic;

namespace RogueLike25D.GAS.Core
{
    public enum ActivationState { Waiting, Completed, Cancelled, Failed }
    public enum ActivationFailure { None, NotGranted, AlreadyActive, MissingTags, BlockedTags, Cooldown, InsufficientResource, InvalidTarget, InvalidDefinition, Busy, ExecutionFailed }

    public sealed class AbilityContext
    {
        public AbilitySystem Owner, Target;
        public GameplayAbilityDefinition Definition;
        public int Level;
        public double StartedAt;
        public object Payload;
    }

    public sealed class GameplayAbilityDefinition
    {
        public string Id;
        public string[] AbilityTags = Array.Empty<string>();
        public string[] RequiredTags = Array.Empty<string>();
        public string[] BlockedTags = { "State.Dead", "State.Stunned", "State.Casting" };
        public string[] CancelOnTags = { "State.Dead", "State.Stunned" };
        public string[] ActivationTags = Array.Empty<string>();
        public string[] CancelAbilitiesWithTags = Array.Empty<string>();
        public string[] BlockAbilitiesWithTags = Array.Empty<string>();
        public Dictionary<string, float> Costs = new Dictionary<string, float>(StringComparer.Ordinal);
        public float CooldownSeconds, CastSeconds;
        public string CooldownTag, TriggerEventTag;
        public bool RefundCostsOnCancel;
        public Func<AbilityContext, bool> ValidateTarget;
        public Func<AbilityContext, AbilityTask> TaskFactory;
        public Action<AbilityContext> Execute;
        public Action<AbilityContext> Cancel;
        public string ResolvedCooldownTag => string.IsNullOrEmpty(CooldownTag) ? "Cooldown." + Id : CooldownTag;
    }

    public sealed class GrantedAbility
    {
        public int Handle { get; internal set; }
        public GameplayAbilityDefinition Definition { get; internal set; }
        public int Level { get; internal set; }
    }

    public sealed class AbilityActivation
    {
        public int Handle { get; internal set; }
        public ActivationState State { get; internal set; }
        public AbilityContext Context { get; internal set; }
        public bool IsActive => State == ActivationState.Waiting;
        internal AbilityTask Task;
        internal string[] OwnedTags;
        internal Dictionary<string, float> PaidCosts;
        internal GrantedAbility Grant;
        internal int AddedOwnedTags;
    }

    public struct ActivationResult
    {
        public ActivationFailure Failure;
        public AbilityActivation Activation;
        public string Detail;
        public bool Succeeded => Failure == ActivationFailure.None;
        public static ActivationResult Reject(ActivationFailure failure, string detail = null)
        { return new ActivationResult {Failure = failure, Detail = detail}; }
    }

    public abstract class AbilityTask
    {
        public bool Completed { get; protected set; }
        public bool Cancelled { get; private set; }
        protected AbilityContext Context;
        public virtual void Start(AbilityContext context) { Context = context; }
        public abstract void Tick();
        public virtual void Cancel() { Cancelled = true; Dispose(); }
        public virtual void Dispose() { }
    }

    public sealed class WaitDelayTask : AbilityTask
    {
        private readonly double seconds;
        private double readyAt;
        public WaitDelayTask(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            this.seconds = seconds;
        }
        public override void Start(AbilityContext context) { base.Start(context); readyAt = context.Owner.Time + seconds; Tick(); }
        public override void Tick() { Completed = Context.Owner.Time + 0.0000001 >= readyAt; }
    }

    public sealed class WaitTagTask : AbilityTask
    {
        private readonly string tag;
        private readonly bool present;
        public WaitTagTask(string tag, bool present = true) { this.tag = GameplayTag.Validate(tag); this.present = present; }
        public override void Start(AbilityContext context) { base.Start(context); Tick(); }
        public override void Tick() { Completed = Context.Owner.Tags.Has(tag) == present; }
    }

    public sealed class WaitGameplayEventTask : AbilityTask
    {
        private readonly string tag;
        public GameplayEvent Received { get; private set; }
        public WaitGameplayEventTask(string tag) { this.tag = GameplayTag.Validate(tag); }
        public override void Start(AbilityContext context)
        { base.Start(context); context.Owner.EventReceived += Receive; }
        private void Receive(GameplayEvent data) { if (GameplayTag.Matches(data.Tag, tag)) { Received = data; Completed = true; } }
        public override void Tick() { }
        public override void Dispose() { if (Context != null) Context.Owner.EventReceived -= Receive; }
    }

    public sealed class SequenceTask : AbilityTask
    {
        private readonly AbilityTask[] tasks;
        private int index;
        public SequenceTask(params AbilityTask[] tasks) { this.tasks = tasks ?? throw new ArgumentNullException(nameof(tasks)); }
        public override void Start(AbilityContext context)
        { base.Start(context); index = 0; if (tasks.Length > 0) tasks[0].Start(context); Tick(); }
        public override void Tick()
        {
            while (index < tasks.Length)
            {
                tasks[index].Tick();
                if (!tasks[index].Completed) return;
                tasks[index].Dispose();
                index++;
                if (index < tasks.Length) tasks[index].Start(Context);
            }
            Completed = true;
        }
        public override void Dispose() { if (index < tasks.Length) tasks[index].Cancel(); }
    }
}
