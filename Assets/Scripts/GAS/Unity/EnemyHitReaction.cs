using System.Collections.Generic;
using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(AbilitySystemComponent))]
    public sealed class EnemyHitReaction : MonoBehaviour
    {
        public const float FlashSeconds=0.13f, PushSeconds=0.12f, PushDistance=0.3f, DeathSeconds=0.7f;
        private sealed class Surface
        {
            public Renderer renderer;
            public Material original, owned;
        }
        private readonly List<Surface> surfaces=new List<Surface>();
        private readonly List<Collider> deathColliders=new List<Collider>();
        private MaterialPropertyBlock block;
        private AbilitySystemComponent actor;private WaveEnemy waveEnemy;public bool KnockbackImmune=>(waveEnemy&&waveEnemy.encircler)||(actor&&actor.Model!=null&&actor.Model.Tags.Has("State.KnockbackImmune"));
        private CharacterController controller;
        private Vector3 originalScale, pushDirection;
        private float flashLeft, pushLeft, pushBudget, deathAge;
        private float appliedFlash=-1,appliedDissolve=-1;
        private EffectHandle impact;
        public bool Dying{get;private set;}
        public float FlashAmount{get;private set;}
        public float DissolveAmount{get;private set;}
        public int Hits{get;private set;}
        public int Deaths{get;private set;}

        public static Material CreateMaterial(Color color)
        {
            var shader=Resources.Load<Shader>("Gameplay/EnemySurface");
            if(!shader){Debug.LogError("Enemy surface shader missing.");shader=Shader.Find("Universal Render Pipeline/Unlit");}
            var material=new Material(shader);
            material.SetColor("_BaseColor",color);
            return material;
        }

        public static EnemyHitReaction Ensure(AbilitySystemComponent owner)
        {
            var reaction=owner.GetComponent<EnemyHitReaction>();
            if(!reaction)reaction=owner.gameObject.AddComponent<EnemyHitReaction>();
            return reaction;
        }

        private void Awake()
        {
            actor=GetComponent<AbilitySystemComponent>();waveEnemy=GetComponent<WaveEnemy>();controller=GetComponent<CharacterController>();
            block=new MaterialPropertyBlock();originalScale=transform.localScale;
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if((GetComponent<EnemyPaperAnimator>()||GetComponent<WardenPaperAnimator>()||GetComponent<ElitePaperAnimator>()||GetComponent<BossEncounter>())&&renderer==GetComponent<Renderer>())continue;
                if(renderer is LineRenderer||renderer is TrailRenderer||!renderer.sharedMaterial)continue;if(renderer.sharedMaterial.shader.name=="RogueLike25D/PaperGroundShadow")continue;
                var entry=new Surface{renderer=renderer,original=renderer.sharedMaterial};
                if(!entry.original.HasProperty("_Dissolve"))
                {
                    Color tint=entry.original.HasProperty("_BaseColor")?entry.original.GetColor("_BaseColor"):Color.white;
                    entry.owned=CreateMaterial(tint);renderer.sharedMaterial=entry.owned;
                }
                surfaces.Add(entry);
            }
            Apply(0,0);
        }

        public void Hit(AbilitySystemComponent source,bool periodic)
        {
            Hits++;flashLeft=FlashSeconds;
            Apply(1,DissolveAmount);
            if(Dying||actor.Model.Tags.Has("State.Dead")){BeginDeath();return;}
            if(periodic||!source||source==actor)return;
            pushDirection=transform.position-source.transform.position;pushDirection.y=0;
            if(pushDirection.sqrMagnitude<0.001f)pushDirection=source.LastMoveDirection;
            pushDirection.y=0;pushDirection.Normalize();
            pushLeft=KnockbackImmune?0:PushSeconds;pushBudget=KnockbackImmune?0:PushDistance;
            if(impact.IsValid)actor.Model.RemoveEffect(impact);
            impact=actor.Model.ApplyEffect(new GameplayEffectDefinition{
                Id="Effect.Enemy.HitReact",Duration=EffectDuration.Timed,DurationSeconds=PushSeconds,
                GrantedTags=new[]{"State.HitReact","Debuff.Impact"}
            },source.Model);
        }

        public void BeginDeath()
        {
            if(Dying)return;
            Dying=true;Deaths++;deathAge=0;flashLeft=FlashSeconds;pushLeft=0;
            if(actor.Model!=null&&impact.IsValid)actor.Model.RemoveEffect(impact);
            deathColliders.Clear();
            foreach(var collider in GetComponentsInChildren<Collider>())
                if(collider.enabled){deathColliders.Add(collider);collider.enabled=false;}
            foreach(var surface in surfaces)if(surface.renderer)surface.renderer.enabled=true;
            var body=GetComponent<Renderer>();Color tint=body&&body.sharedMaterial?body.sharedMaterial.GetColor("_BaseColor"):Color.gray;
            var paper=GetComponent<EnemyPaperAnimator>();
            var warden=GetComponent<WardenPaperAnimator>();var elite=GetComponent<ElitePaperAnimator>();var spider=GetComponent<SpiderBossPaper>();EnemyDeathBurst.Spawn(elite?elite.BurstPoint:paper?paper.BurstPoint:warden?warden.BurstPoint:spider?spider.BurstPoint:transform.position+Vector3.up*0.35f,tint);
            Apply(1,0);
        }

        public void Restore()
        {
            Dying=false;deathAge=0;flashLeft=0;pushLeft=0;pushBudget=0;
            transform.localScale=originalScale;
            foreach(var collider in deathColliders)if(collider)collider.enabled=true;
            deathColliders.Clear();
            WardenUnitPassage.NotifySpawned(actor);UnitPhasing.NotifySpawned(actor);
            foreach(var surface in surfaces)if(surface.renderer)surface.renderer.enabled=true;
            if(actor&&actor.Model!=null&&impact.IsValid)actor.Model.RemoveEffect(impact);
            impact=default;
            Apply(0,0);
        }

        private void Apply(float flash,float dissolve)
        {
            FlashAmount=flash;DissolveAmount=dissolve;
            if(block==null)return;
            if(Mathf.Abs(appliedFlash-flash)<0.00001f&&Mathf.Abs(appliedDissolve-dissolve)<0.00001f)return;
            appliedFlash=flash;appliedDissolve=dissolve;
            foreach(var surface in surfaces)
            {
                if(!surface.renderer)continue;
                surface.renderer.GetPropertyBlock(block);
                block.SetFloat("_HitFlash",flash);block.SetFloat("_Dissolve",dissolve);
                surface.renderer.SetPropertyBlock(block);
            }
        }

        private void Update()
        {
            if(!actor||actor.Model==null||PlayerProgression.ChoiceOpen||Time.deltaTime<=0)return;
            float delta=Time.deltaTime;
            flashLeft=Mathf.Max(0,flashLeft-delta);
            if(Dying)
            {
                deathAge+=delta;float t=Mathf.Clamp01(deathAge/DeathSeconds);
                Apply(flashLeft/FlashSeconds,t);
                transform.localScale=originalScale*(1-0.18f*t);
                if(t>=1)foreach(var surface in surfaces)if(surface.renderer)surface.renderer.enabled=false;
                return;
            }
            if(pushLeft>0)
            {
                float step=Mathf.Min(delta,pushLeft);
                if(controller&&controller.enabled&&!actor.Model.Tags.Has("State.Airborne")&&!actor.Model.Tags.Has("State.Stunned"))
                {
                    float distance=Mathf.Min(pushBudget,PushDistance*2/PushSeconds*(pushLeft/PushSeconds)*step);
                    controller.Move(pushDirection*distance);pushBudget-=distance;
                }
                pushLeft=Mathf.Max(0,pushLeft-step);
            }
            Apply(flashLeft/FlashSeconds,0);
        }

        private void OnDisable()
        {
            pushLeft=0;
            if(actor&&actor.Model!=null&&impact.IsValid)actor.Model.RemoveEffect(impact);
            Apply(0,Dying?1:0);
        }

        private void OnDestroy()
        {
            foreach(var surface in surfaces)
            {
                if(surface.renderer&&surface.owned)surface.renderer.sharedMaterial=surface.original;
                if(surface.owned)Destroy(surface.owned);
            }
        }
    }
}
