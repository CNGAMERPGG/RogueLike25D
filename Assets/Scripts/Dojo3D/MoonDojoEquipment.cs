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

        const string HeroPref="Moonwell.Dojo3D.Hero";
        DojoLoadout swordBars, wandBars;
        DojoWeaponRules swordRules, wandRules;

        void SwitchHero()
        {
            var profile=panel.Mage ? swordRules ?? DojoWeaponRules.Default :
                wandRules ??= DojoWeaponRules.Load("DojoRules/Astral");
            EquipHero(profile);
        }

        // Switching class is an explicit training reset. Verify the replacement
        // before dropping pending casts, pending hits, or the previous skeleton.
        void EquipHero(DojoWeaponRules rules)
        {
            bool mage=rules.Wand;
            var selected=mage ? wandBars ?? DojoLoadout.Wand(verifying) :
                swordBars ?? (verifying ? new DojoLoadout() : DojoLoadout.Load(null));
            var candidate=new DojoActor(court,rules);
            try
            {
                selected.Equip(rules);
                if(!verifying && actor!=null) Loadout.Save();
            }
            catch
            {
                candidate.Dispose();
                throw;
            }
            if(actor!=null)
            {
                if(panel.Mage) wandBars=Loadout;
                else { swordBars=Loadout; swordRules=Loadout.Profile; }
                actor.Dispose();
            }
            actor=candidate;
            Loadout=selected;
            if(mage) wandRules=rules;
            panel.Mage=mage;
            panel.CancelDrag();
            ReleaseFingers();
            if(view)
            {
                ResetCourt();
                waitForRelease=true;
                if(!verifying)
                {
                    PlayerPrefs.SetInt(HeroPref,mage?1:0);
                    PlayerPrefs.Save();
                }
            }
        }

        void InitializeWeapon()
        {
            Loadout=verifying ? new DojoLoadout() : DojoLoadout.Load(null);
            if(!verifying && PlayerPrefs.GetInt(HeroPref)==1)
            {
                try
                {
                    if(weaponRules)
                    {
                        var initial=DojoWeaponRules.FromJson(weaponRules.text);
                        if(!initial.Wand) swordRules=initial;
                    }
                    SwitchHero();
                    return;
                }
                catch(ArgumentException ex)
                {
                    Debug.LogWarning("无法恢复上次角色，使用初始配置。"+ex.Message,this);
                }
            }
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
            if(panel.Mage || rules.Wand)
            {
                EquipHero(rules);
                return;
            }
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
