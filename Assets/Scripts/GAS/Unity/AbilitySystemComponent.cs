using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-80)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // ResetRegistry owns both registries explicitly.
    public sealed class AbilitySystemComponent : MonoBehaviour
    {
        public AttributeSetAsset attributeSet;
        public GameplayAbilityAsset[] abilities = Array.Empty<GameplayAbilityAsset>();
        public bool isPlayer, trainingDummy;
        public bool autoTick = true;
        public float respawnDelay = 6f;
        public bool respawnWhenDead=true;
        public float aggroRange=11f;
        [Min(0)] public int experienceReward=20;
        public AbilitySystem Model {get; private set;}
        public string LastMessage {get; private set;}
        public Vector3 LastMoveDirection {get; set;} = Vector3.forward;
        public static readonly List<AbilitySystemComponent> Actors = new List<AbilitySystemComponent>();
        private static readonly Dictionary<AbilitySystem, AbilitySystemComponent> Owners = new Dictionary<AbilitySystem, AbilitySystemComponent>();
        private float deadFor, nextContactAttack;
        private bool wasDead,deathDropSpawned;
        private Color bodyColor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() {Actors.Clear(); Owners.Clear();}
        public static AbilitySystemComponent Find(AbilitySystem model)
        {AbilitySystemComponent owner; return model != null && Owners.TryGetValue(model, out owner) ? owner : null;}
        private void Awake() {if (attributeSet) Initialize(attributeSet, abilities, isPlayer, trainingDummy);}

        public void Initialize(AttributeSetAsset stats, GameplayAbilityAsset[] granted, bool player, bool dummy)
        {
            if (Model != null) {Model.Attributes.Changed-=OnGameplayAttributeChanged;Owners.Remove(Model); Model.Dispose();}
            deathDropSpawned=false;wasDead=false;
            attributeSet = stats; abilities = granted; isPlayer = player; trainingDummy = dummy;
            Model = new AbilitySystem(name); stats.Initialize(Model.Attributes);
            foreach (var ability in abilities) if (ability) Model.Grant(ability.Build(this));
            Model.CueRaised += OnCue;
            Model.Attributes.Changed+=OnGameplayAttributeChanged;
            Model.ExecutionError += error => Debug.LogException(error, this);
            Model.AbilityStarted += activation => LastMessage = activation.Context.Definition.Id + " started";
            Model.AbilityEnded += activation => LastMessage = activation.Context.Definition.Id + " " + activation.State;
            Owners[Model] = this;
            if (!Actors.Contains(this)) Actors.Add(this);
            WardenUnitPassage.NotifySpawned(this);UnitPhasing.NotifySpawned(this);
            var renderer = GetComponent<Renderer>();
            if (renderer&&renderer.sharedMaterial) bodyColor = renderer.sharedMaterial.color;
            if(!isPlayer){var marker=GetComponent<WaveEnemy>();if(marker){if(marker.elite)ElitePaperAnimator.Attach(this,marker.eliteAppearance);else if(marker.encircler||marker.heavy)WardenPaperAnimator.Attach(this);else EnemyPaperAnimator.Attach(this,marker.ranged);}EnemyHitReaction.Ensure(this);if(!GetComponent<PaperGroundShadow>())gameObject.AddComponent<PaperGroundShadow>();}
        }

        public void ReplaceAbilities(GameplayAbilityAsset[] incoming)
        {
            foreach(var grant in new List<GrantedAbility>(Model.Abilities))Model.Revoke(grant.Handle);
            abilities=incoming;foreach(var asset in incoming)if(asset)Model.Grant(asset.Build(this));
        }
        public void GrantAdditionalAbilities(GameplayAbilityAsset[] incoming)
        {
            if(Model==null||incoming==null)return;
            var combined=new List<GameplayAbilityAsset>(abilities);
            foreach(var asset in incoming)
            {
                if(!asset)continue;
                if(!combined.Exists(entry=>entry&&entry.abilityId==asset.abilityId))combined.Add(asset);
                bool granted=false;foreach(var grant in Model.Abilities)if(grant.Definition.Id==asset.abilityId){granted=true;break;}
                if(!granted)Model.Grant(asset.Build(this));
            }
            abilities=combined.ToArray();
        }
        public ActivationResult TryActivate(string id, AbilitySystemComponent target = null, AbilityTargetData data = null)
        {
            if(PlayerProgression.ChoiceOpen)return ActivationResult.Reject(ActivationFailure.Busy);
            if (Model == null) return ActivationResult.Reject(ActivationFailure.InvalidDefinition);
            RefreshSwordAbility(id);
            var result = Model.TryActivate(id, target ? target.Model : null, data);
            if (!result.Succeeded) LastMessage = id + ": " + result.Failure;
            return result;
        }

        public ActivationResult CanActivate(string id, AbilitySystemComponent target = null, AbilityTargetData data = null)
        {
            if(PlayerProgression.ChoiceOpen)return ActivationResult.Reject(ActivationFailure.Busy);
            if(Model==null)return ActivationResult.Reject(ActivationFailure.InvalidDefinition);
            RefreshSwordAbility(id);
            return Model.CanActivate(id,target?target.Model:null,data);
        }
        private void RefreshSwordAbility(string id)
        {
            foreach(var asset in abilities)
            {
                if(!asset||asset.abilityId!=id)continue;
                if(asset.executionKind==AbilityExecutionKind.Warrior){var warrior=GetComponent<WarriorCombatController>();if(warrior)foreach(var grant in Model.Abilities)if(grant.Definition.Id==id){warrior.Configure(asset.warriorAction,grant.Definition);break;}break;}
                if(asset.executionKind==AbilityExecutionKind.ArcSlash)
                {
                    var arc=GetComponent<ArcSlashCombat>();if(!arc)arc=gameObject.AddComponent<ArcSlashCombat>();
                    foreach(var grant in Model.Abilities)if(grant.Definition.Id==id){arc.Configure(grant.Definition);break;}
                    break;
                }
                if(asset.executionKind!=AbilityExecutionKind.SwordSlash)continue;
                var sword=GetComponent<SwordCombat>();if(!sword)sword=gameObject.AddComponent<SwordCombat>();
                foreach(var grant in Model.Abilities)if(grant.Definition.Id==id){sword.Configure(grant.Definition);break;}
                break;
            }
        }

        public bool ValidateTarget(GameplayAbilityAsset asset, AbilityContext context)
        {
            if(asset.executionKind==AbilityExecutionKind.Warrior){var warrior=GetComponent<WarriorCombatController>();return warrior&&warrior.CanPerform(asset.warriorAction);}
            if (asset.executionKind == AbilityExecutionKind.Melee)
            {
                var target = Find(context.Target);
                return target && target != this && target.isPlayer != isPlayer && !target.Model.Tags.Has("State.Dead") &&
                    Vector3.Distance(transform.position, target.transform.position) <= asset.range + 0.25f;
            }
            if (asset.executionKind == AbilityExecutionKind.Heal)
                return Model.Attributes.Get("Health") < Model.Attributes.Get("MaxHealth") - 0.01f;
            return true;
        }

        public void Execute(GameplayAbilityAsset asset, AbilityContext context)
        {
            var target = Find(context.Target);
            var aim = context.Payload as AbilityTargetData;
            float magnitude = asset.power + Model.Attributes.Get("Attack") * asset.attackCoefficient;
            if(Model.Attributes.Contains("DamageMultiplier"))magnitude*=Model.Attributes.Get("DamageMultiplier");
            switch (asset.executionKind)
            {
                case AbilityExecutionKind.Warrior:
                    GetComponent<WarriorCombatController>().Execute(asset.warriorAction,aim);return;
                case AbilityExecutionKind.ArcSlash:
                    var arc=GetComponent<ArcSlashCombat>();if(!arc)arc=gameObject.AddComponent<ArcSlashCombat>();arc.Release(asset,magnitude);break;
                case AbilityExecutionKind.SwordSlash:
                    var sword=GetComponent<SwordCombat>();if(!sword)sword=gameObject.AddComponent<SwordCombat>();
                    sword.Swing(asset,aim,magnitude);
                    break;
                case AbilityExecutionKind.Melee:
                    if (ValidateTarget(asset, context))
                    {
                        DamageExecution.Apply(Model, target.Model, magnitude);
                        ApplyEffects(asset.targetEffects, target);
                        GASVisuals.Ring(target.transform.position, asset.cueColor, 0.7f);
                    }
                    break;
                case AbilityExecutionKind.Projectile:var spiderCombat=GetComponent<SpiderBossCombat>();if(spiderCombat&&spiderCombat.Owns(asset.abilityId)){spiderCombat.Release(asset.abilityId,aim!=null?aim.direction:LastMoveDirection,magnitude);break;}
                    var barrage=GetComponent<EliteBarrage>();if(barrage&&asset.abilityId==EliteBarrage.AbilityId){barrage.Release(aim!=null?aim.direction:LastMoveDirection,magnitude);break;}
                    Vector3 direction = target ? target.transform.position - transform.position : (aim != null ? aim.direction : LastMoveDirection);
                    direction.y = 0; if (direction.sqrMagnitude < 0.01f) direction = Vector3.forward;
                    GASProjectile.Spawn(this, asset, direction.normalized, magnitude);
                    var shooter=GetComponent<EnemyRangedCombat>();if(shooter)shooter.RegisterShot();
                    break;
                case AbilityExecutionKind.Dash:
                    Vector3 dashDirection = aim != null ? aim.direction : LastMoveDirection;
                    dashDirection.y = 0; if (dashDirection.sqrMagnitude < 0.01f) dashDirection = Vector3.forward;
                    StartCoroutine(Dash(asset, dashDirection.normalized));
                    break;
                case AbilityExecutionKind.Heal:
                    float before = Model.Attributes.Get("Health");
                    Model.Attributes.SetBase("Health", Model.Attributes.GetBase("Health") + asset.power);
                    Model.RaiseCue("Cue.Heal", Model, Model.Attributes.Get("Health") - before);
                    break;
                case AbilityExecutionKind.SelfEffects:
                    GASVisuals.Ring(transform.position, asset.cueColor, 1f);
                    break;
            }
            ApplyEffects(asset.selfEffects, this);
        }

        private void ApplyEffects(GameplayEffectAsset[] effects, AbilitySystemComponent target)
        {if (effects != null) foreach (var effect in effects) if (effect) target.Model.ApplyEffect(effect.Build(), Model);}

        private IEnumerator Dash(GameplayAbilityAsset asset, Vector3 direction)
        {
            var handle = Model.ApplyEffect(new GameplayEffectDefinition {Id = "Effect.Dash", Duration = EffectDuration.Timed,
                DurationSeconds = asset.dashDuration, GrantedTags = new[] {"State.Dashing", "State.Invulnerable"}}, Model);
            GASVisuals.Ring(transform.position, asset.cueColor, 0.7f);
            var controller = GetComponent<CharacterController>();
            float elapsed = 0f;
            while (elapsed < asset.dashDuration && !Model.Tags.Has("State.Stunned") && !Model.Tags.Has("State.Dead"))
            {
                float step = Mathf.Min(Time.deltaTime, asset.dashDuration - elapsed);
                Vector3 motion = direction * (asset.dashDistance / asset.dashDuration) * step;
                if (controller && controller.enabled) controller.Move(motion); else transform.position += motion;
                elapsed += step;
                yield return null;
            }
            Model.RemoveEffect(handle);
        }

        private void Update()
        {
            if (Model == null||PlayerProgression.ChoiceOpen) return;
            if (autoTick) Model.Tick(Time.deltaTime);
            bool dead = Model.Tags.Has("State.Dead");
            if (dead != wasDead)
            {
                wasDead = dead;
                var renderer = GetComponent<Renderer>(); if (renderer&&isPlayer) renderer.material.color = dead ? Color.gray : bodyColor;
                if(!isPlayer){var reaction=EnemyHitReaction.Ensure(this);if(dead)reaction.BeginDeath();else reaction.Restore();}
                var collider = GetComponent<Collider>(); if (collider && !isPlayer) collider.enabled = !dead;
                var animator = GetComponentInChildren<SootPaperAnimator>();
                if (animator)
                {
                    animator.enabled = !dead;
                    var rig = animator.transform.Find("Soot Cutout Rig");
                    if (rig) rig.localRotation = dead ? Quaternion.Euler(0,0,-75) : Quaternion.identity;
                }
            }
            if (dead)
            {
                deadFor += Time.deltaTime;
                if(!isPlayer&&!respawnWhenDead&&deadFor>=1f)Destroy(gameObject);
                else if (!isPlayer && respawnWhenDead&&deadFor >= respawnDelay) ResetVitals();
                return;
            }
            deadFor = 0;
            if (!isPlayer && !trainingDummy) UpdateEnemy();
        }

        private void UpdateEnemy()
        {
            var player = Actors.Find(actor => actor && actor.isPlayer && actor.Model != null && !actor.Model.Tags.Has("State.Dead"));
            if (!player || Model.Tags.Has("State.Stunned")||Model.Tags.Has("State.HitReact")) return;
            if(GetComponent<SwarmRushController>()||GetComponent<EncirclementAgent>())return;var elite=GetComponent<EliteBarrage>();if(elite){elite.Tick(player);return;}var shooter=GetComponent<EnemyRangedCombat>();if(shooter){shooter.Tick(player);return;}
            Vector3 direction = player.transform.position - transform.position; direction.y = 0;
            if (direction.magnitude > aggroRange) return;
            if (direction.magnitude > 1.7f)
            {
                var controller = GetComponent<CharacterController>();
                if (controller && controller.enabled) controller.Move(WoodlandNavigation.Steer(this,controller,direction.normalized) * Model.Attributes.Get("MoveSpeed") * Time.deltaTime + Vector3.down * Time.deltaTime);
            }
            else if (Time.time >= nextContactAttack && abilities.Length > 0)
            {
                TryActivate(abilities[0].abilityId, player);
                nextContactAttack = Time.time + 0.2f;
            }
        }

        public void ResetVitals()
        {
            Model.CancelAll();
            Model.RemoveEffectsWithTag("Debuff");
            Model.Attributes.SetBase("Health", Model.Attributes.Get("MaxHealth"));
            Model.Attributes.SetBase("Energy", Model.Attributes.Get("MaxEnergy"));
            deadFor = 0;
        }

        private void OnGameplayAttributeChanged(string name,float before,float after)
        {
            if(name!="Health")return;
            if(after>0){deathDropSpawned=false;var reaction=GetComponent<EnemyHitReaction>();if(reaction&&reaction.Dying)reaction.Restore();return;}
            if(before>0&&!isPlayer){EnemyHitReaction.Ensure(this).BeginDeath();GameAudio.Play(CombatSound.Death,transform.position,.7f);}
            if(before>0&&!isPlayer&&!deathDropSpawned&&experienceReward>0)
            {deathDropSpawned=true;ExperienceOrb.Spawn(transform.position,experienceReward);}
        }
        private void OnCue(GameplayCue cue)
        {
            if (cue.Tag == "Cue.Hit")
            {
                if (cue.Magnitude <= 0) return;
                if(isPlayer)GameAudio.Play(CombatSound.Hurt,transform.position);else if((cue.Payload as string)!="Damage.Physical.Bleed")GameAudio.Play(CombatSound.Hit,transform.position);
                if (isPlayer) PlayerDamageFeedback.Hit(this);
                else EnemyHitReaction.Ensure(this).Hit(Find(cue.Source),(cue.Payload as string)=="Damage.Physical.Bleed");
                bool critical = (cue.Payload as string) == "Damage.Physical.Critical";
                var color = critical ? new Color(1f, 0.79f, 0.15f) : isPlayer ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.96f, 0.84f);
                string value = "-" + Mathf.RoundToInt(cue.Magnitude).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + (critical ? "!" : "");
                var paper=GetComponent<EnemyPaperAnimator>();
                var warden=GetComponent<WardenPaperAnimator>();var elite=GetComponent<ElitePaperAnimator>();var spider=GetComponent<SpiderBossPaper>();var overhead=elite?elite.OverheadPoint:paper?paper.OverheadPoint:warden?warden.OverheadPoint:spider?spider.OverheadPoint:transform.position+Vector3.up*1.9f;if(!GunnerDamageDisplay.Show(this,overhead,cue.Magnitude,color,critical))CombatTextPresenter.Spawn(overhead,value,color,critical);
                var source = Find(cue.Source);
                if (critical && source && source.isPlayer) CombatCameraShake.CriticalHit();
            }
            else if (cue.Tag == "Cue.Heal") {GASVisuals.Text(transform.position + Vector3.up * 1.9f, "+" + Mathf.RoundToInt(cue.Magnitude), new Color(0.4f,1f,0.55f)); GASVisuals.Ring(transform.position, Color.green, 0.8f);}
            else if (cue.Tag == "Cue.Burn") GASVisuals.Ring(transform.position, new Color(1,0.35f,0.12f), 0.35f);
        }

        private void OnDestroy()
        {
            StopAllCoroutines(); Actors.Remove(this);
            if (Model != null) {Model.Attributes.Changed-=OnGameplayAttributeChanged;Owners.Remove(Model); Model.Dispose(); Model = null;}
        }
    }
}
