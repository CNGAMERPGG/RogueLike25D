using System.Collections;
using UnityEngine;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    public sealed class EliteBarrage:MonoBehaviour
    {
        public const string AbilityId="Enemy.EmberBarrage";
        public int CastsStarted{get;private set;}public int ShotsFired{get;private set;}public bool Bursting{get;private set;}
        public bool TelegraphVisible=>warning&&warning.enabled;public GameplayAbilityAsset ShotAsset=>ability;
        private AbilitySystemComponent actor;private CharacterController body;private GameplayAbilityAsset ability;private LineRenderer warning,emblem,health;
        private Vector3 lockedAim=Vector3.back;private double readyAt;private int pattern;private EffectHandle burstState;
        public void Initialize(GameplayAbilityAsset template)
        {
            actor=GetComponent<AbilitySystemComponent>();body=GetComponent<CharacterController>();ability=Instantiate(template);ability.name="Elite barrage (runtime)";ability.abilityId=AbilityId;ability.displayName="余烬密幕";ability.cooldown=5.8f;ability.castTime=1;ability.projectileSpeed=5.2f;ability.range=24;ability.power=6;ability.attackCoefficient=.3f;ability.cueColor=new Color(.82f,.30f,.12f);
            actor.ReplaceAbilities(new[]{ability});readyAt=actor.Model.Time+1.2;
            warning=Solid("Elite barrage windup",new Color(.78f,.32f,.12f,.7f),.055f,33);warning.enabled=false;
            emblem=Solid("Elite diamond",new Color(.93f,.70f,.34f),.045f,5);health=Solid("Elite health",new Color(.75f,.26f,.13f),.08f,2);
        }
        private LineRenderer Solid(string name,Color color,float width,int points){var go=new GameObject(name,typeof(LineRenderer));go.transform.SetParent(transform,false);var line=go.GetComponent<LineRenderer>();line.sharedMaterial=Resources.Load<Material>("Gameplay/SwordSlash");line.useWorldSpace=true;line.positionCount=points;line.widthMultiplier=width;line.startColor=line.endColor=color;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return line;}
        public void Tick(AbilitySystemComponent player)
        {
            if(!player||actor.Model==null||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Casting")||Bursting)return;
            var delta=player.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;if(distance<.01f)return;var direction=delta.normalized;bool blocked=false;
            foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up*.85f,direction,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider&&!hit.collider.GetComponentInParent<AbilitySystemComponent>()){blocked=true;break;}
            if(distance>8||blocked)body.Move(WoodlandNavigation.Steer(actor,body,direction)*actor.Model.Attributes.Get("MoveSpeed")*Time.deltaTime+Vector3.down*Time.deltaTime);
            else if(distance<4.5f)body.Move(WoodlandNavigation.Steer(actor,body,-direction)*actor.Model.Attributes.Get("MoveSpeed")*.6f*Time.deltaTime+Vector3.down*Time.deltaTime);
            if(!blocked&&distance<=12&&actor.Model.Time>=readyAt)TryStart(player);
        }
        public bool TryStart(AbilitySystemComponent player)
        {
            if(!actor||actor.Model==null||!player||Bursting||actor.Model.Time<readyAt)return false;var direction=player.transform.position-transform.position;direction.y=0;if(direction.sqrMagnitude<.001f)direction=Vector3.back;
            var result=actor.TryActivate(AbilityId,null,new AbilityTargetData(player.transform.position,direction.normalized));if(result.Succeeded){lockedAim=direction.normalized;CastsStarted++;}return result.Succeeded;
        }
        public void Release(Vector3 direction,float damage){StartCoroutine(Burst(direction.normalized,damage));}
        private IEnumerator Burst(Vector3 direction,float damage)
        {
            Bursting=true;bool ring=(pattern++%2)==1;burstState=actor.Model.ApplyEffect(new GameplayEffectDefinition{Id="Elite.Barrage.Release",Duration=EffectDuration.Timed,DurationSeconds=.7f,GrantedTags=new[]{"State.Casting"}},actor.Model);
            for(int wave=0;wave<(ring?2:3);wave++)
            {
                if(!actor||actor.Model==null||actor.Model.Tags.Has("State.Dead")||actor.Model.Tags.Has("State.Stunned")||actor.Model.Tags.Has("State.HitReact"))break;
                int count=ring?24:9;for(int i=0;i<count;i++){float angle=ring?360f*i/count+wave*7.5f:(i-(count-1)*.5f)*13+(wave-1)*5;var shot=GASProjectile.Spawn(actor,ability,Quaternion.AngleAxis(angle,Vector3.up)*direction,damage);if(shot)ShotsFired++;}
                GameAudio.Play(CombatSound.Arc,transform.position,.4f);yield return new WaitForSeconds(.2f);
            }
            if(actor&&actor.Model!=null)actor.Model.RemoveEffect(burstState);Bursting=false;
        }
        private void LateUpdate()
        {
            if(!actor||actor.Model==null||!warning)return;bool alive=!actor.Model.Tags.Has("State.Dead");warning.enabled=alive&&actor.Model.Tags.Has("State.Casting")&&!Bursting;emblem.enabled=health.enabled=alive;
            if(warning.enabled)for(int i=0;i<33;i++){float angle=(pattern%2==1?360f:112f)*(i/32f-.5f);var ray=Quaternion.AngleAxis(angle,Vector3.up)*lockedAim;var p=transform.position+ray*2.0f;p.y=.055f;warning.SetPosition(i,p);}
            var paper=GetComponent<EnemyPaperAnimator>();var elite=GetComponent<ElitePaperAnimator>();var head=elite?elite.OverheadPoint:paper?paper.OverheadPoint:transform.position+Vector3.up*3;var cam=Camera.main;var right=cam?cam.transform.right:Vector3.right;var up=cam?cam.transform.up:Vector3.up;
            Vector2[] diamond={new Vector2(0,.18f),new Vector2(.12f,0),new Vector2(0,-.18f),new Vector2(-.12f,0),new Vector2(0,.18f)};for(int i=0;i<5;i++)emblem.SetPosition(i,head+up*.3f+right*diamond[i].x+up*diamond[i].y);
            float hp=actor.Model.Attributes.Get("Health")/Mathf.Max(1,actor.Model.Attributes.Get("MaxHealth"));health.SetPosition(0,head-right*.45f);health.SetPosition(1,head+right*Mathf.Lerp(-.45f,.45f,hp));
        }
        private void OnDisable(){StopAllCoroutines();if(actor&&actor.Model!=null)actor.Model.RemoveEffect(burstState);Bursting=false;if(warning)warning.enabled=false;}
        private void OnDestroy(){if(ability)Destroy(ability);}
    }
}