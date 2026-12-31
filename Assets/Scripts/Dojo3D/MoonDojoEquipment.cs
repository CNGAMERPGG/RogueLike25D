using System;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    public sealed partial class MoonDojo
    {
        // A live attack, its effects and its sound bank share the profile from Begin.
        DojoWeaponKit currentKit;
        DojoWeaponKit.Attack attack;
        internal DojoActor Model => actor;

        void InitializeWeapon()
        {
            Loadout=verifying ? new DojoLoadout() : DojoLoadout.Load(null);
            if(!verifying && weaponRules)
            {
                try { EquipWeapon(weaponRules); return; }
                catch(Exception ex) when(ex is ArgumentException or InvalidOperationException)
                {
                    Debug.LogError("[DojoRules] 无法加载初始武器，使用默认配置。"+ex.Message,this);
                }
            }
            BindWeapon(DojoWeaponRules.Default);
        }

        public void EquipWeapon(TextAsset asset)
        {
            if(Loadout==null) throw new InvalidOperationException("MoonDojo is not running.");
            BindWeapon(asset ? DojoWeaponRules.FromJson(asset.text) : DojoWeaponRules.Default);
            weaponRules=asset;
        }

        // Do not sample an old skeleton's pose with another rig. Fail before
        // changing the bar, actor, input queue or a projectile's snapshot.
        internal void BindWeapon(DojoWeaponRules rules)
        {
            var old=actor;
            bool replace=old==null || !old.Rig.Matches(rules.Kit.Model);
            if(replace && old!=null && (!standing || air!=null || Position.y>.01f || returnToReady>0))
                throw new InvalidOperationException("请在落地并收招后更换武器模型。");
            var candidate=replace ? new DojoActor(court,rules) : old;
            try
            {
                // A newly constructed actor already verified the entire binding.
                Loadout.Equip(rules,replace ? null : candidate);
            }
            catch
            {
                if(replace) candidate.Dispose();
                throw;
            }
            actor=candidate;
            if(old==null) return; // Awake initializes the pose in ResetCourt.
            panel.CancelDrag();
            ClearInputs();
            if(replace)
            {
                actor.Body.SetPositionAndRotation(old.Body.position,old.Body.rotation);
                old.Dispose();
                Begin(actor["idle"],0);
            }
            else if(standing) currentKit=rules.Kit;
        }

        void Sound(string id)
        {
            var clip=(currentKit ?? Loadout.Profile.Kit).SoundFor(id);
            if(clip) audioOut.PlayOneShot(clip,.44f);
        }
    }
}
