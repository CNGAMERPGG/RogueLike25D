using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class EliteLevelReward:MonoBehaviour
    {
        private AbilitySystemComponent actor;private EnemyWaveDirector scheduledDirector;private int scheduledOrdinal;public void TrackScheduledWave(EnemyWaveDirector director,int ordinal){scheduledDirector=director;scheduledOrdinal=ordinal;}public bool Granted{get;private set;}
        public void Initialize(AbilitySystemComponent owner){actor=owner;actor.experienceReward=0;actor.Model.Attributes.Changed+=Changed;}
        public void Suppress(){Granted=true;scheduledDirector=null;if(actor&&actor.Model!=null)actor.Model.Attributes.Changed-=Changed;}
        private void Changed(string name,float before,float after){if(name!="Health"||before<=0||after>0||Granted)return;Granted=true;if(scheduledDirector)scheduledDirector.NotifyScheduledEliteDefeated(scheduledOrdinal);var player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer&&a.Model!=null&&!a.Model.Tags.Has("State.Dead"));if(player){var progress=player.GetComponent<PlayerProgression>();if(progress)progress.GrantEliteReward();}}
        private void OnDestroy(){if(actor&&actor.Model!=null)actor.Model.Attributes.Changed-=Changed;}
    }
}