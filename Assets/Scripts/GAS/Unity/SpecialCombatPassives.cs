using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class SpecialCombatPassives:MonoBehaviour
    {
        private AbilitySystemComponent actor;
        private void Awake(){actor=GetComponent<AbilitySystemComponent>();if(actor&&actor.Model!=null)actor.Model.Attributes.Changed+=Changed;Refresh();}
        private void Changed(string name,float before,float after){if(name=="Health"||name=="MaxHealth")Refresh();}
        public void Refresh(){if(!actor||actor.Model==null)return;var a=actor.Model.Attributes;if(!a.Contains("DamageTakenMultiplier"))a.Define("DamageTakenMultiplier",1,0,10);var p=actor.GetComponent<PlayerProgression>();a.SetBase("DamageTakenMultiplier",p&&p.Book!=null&&p.Book.Has(Core.SpecialCard.LastStand)&&a.Get("Health")<a.Get("MaxHealth")*.35f?.75f:1);}
        private void OnDestroy(){if(actor&&actor.Model!=null)actor.Model.Attributes.Changed-=Changed;}
    }
}