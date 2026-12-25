using UnityEngine;
using UnityEngine.InputSystem;
using RogueLike25D.GAS.Core;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(20)]
    public sealed class GASPlayerInput:MonoBehaviour
    {
        private WarriorCombatController combat;private AbilitySystemComponent actor;
        private void Awake(){combat=GetComponent<WarriorCombatController>();actor=GetComponent<AbilitySystemComponent>();}
        private void Update()
        {
            if(!combat)combat=GetComponent<WarriorCombatController>();if(!combat||!actor||actor.Model==null)return;
            if(CharacterSelection.IsOpen||VictoryScreen.IsOpen||UpgradeSelectionUI.ConsumedInputThisFrame)return;
            bool right=Application.isFocused&&Mouse.current!=null&&Mouse.current.rightButton.isPressed;
            if(PlayerProgression.ChoiceOpen){if(combat.IsCharging&&!right)combat.CancelCharge();return;}
            if(!Application.isFocused){combat.CancelCharge();var gun=GetComponent<GunnerCombat>();if(gun)gun.SetBrace(false);return;}
            if(CharacterSession.IsGunner){GunnerInput();return;}
            var keys=Keyboard.current;
            if(keys!=null)
            {
                if(keys.digit1Key.wasPressedThisFrame)combat.SelectSkill(1);
                if(keys.digit2Key.wasPressedThisFrame)combat.SelectSkill(2);
                if(keys.digit3Key.wasPressedThisFrame)combat.SelectSkill(3);
                if(keys.rKey.wasPressedThisFrame)combat.TryUltimate();
                if(keys.tKey.wasPressedThisFrame)actor.ResetVitals();
                if(keys.f1Key.wasPressedThisFrame)GASHud.ShowDebug=!GASHud.ShowDebug;
            }
            var aim=Aim();
            bool releasing=combat.IsCharging&&!right;
            if(combat.IsCharging){combat.UpdateChargeAim(aim);if(!right)combat.ReleaseCharge();}
            if(Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame&&!GASHud.PointerOverHud())combat.TrySpecial(aim);
            if(!releasing&&!combat.IsCharging&&Mouse.current!=null&&Mouse.current.leftButton.isPressed&&!GASHud.PointerOverHud())combat.TryPrimary(aim);
        }
        private void GunnerInput()
        {
            var gun=GetComponent<GunnerCombat>();if(!gun)return;var keys=Keyboard.current;var mouse=Mouse.current;Vector3 aim=gun.Aim,point=transform.position+aim*5;
            if(mouse!=null&&Camera.main){var ray=Camera.main.ScreenPointToRay(mouse.position.ReadValue());float t;if(new Plane(Vector3.up,transform.position+Vector3.up*1.05f).Raycast(ray,out t)){point=ray.GetPoint(t);aim=point-transform.position;aim.y=0;}}
            gun.SetAim(aim,point);if(keys!=null){if(keys.digit1Key.wasPressedThisFrame)gun.Select(1);if(keys.digit2Key.wasPressedThisFrame)gun.Select(2);if(keys.digit3Key.wasPressedThisFrame)gun.Select(3);if(keys.fKey.wasPressedThisFrame)gun.Reload();if(keys.rKey.wasPressedThisFrame)gun.TryUltimate();if(keys.tKey.wasPressedThisFrame)actor.ResetVitals();if(keys.f1Key.wasPressedThisFrame)GASHud.ShowDebug=!GASHud.ShowDebug;}
            bool active=Application.isFocused&&mouse!=null&&!GASHud.PointerOverHud()&&!PlayerProgression.ChoiceOpen;
            if(mouse==null||!mouse.rightButton.isPressed)gun.RightReleased();
            gun.SetBrace(active&&!gun.SuppressRight&&mouse.rightButton.isPressed&&gun.Mode==1);
            if(!active)return;if(!gun.SuppressRight&&gun.Mode==1&&mouse.rightButton.isPressed)gun.TryFire(true);else if(!gun.SuppressRight&&mouse.rightButton.wasPressedThisFrame)gun.TryFire(true);else if(mouse.leftButton.isPressed&&(gun.Mode<3||mouse.leftButton.wasPressedThisFrame))gun.TryFire();
        }
        private Vector3 Aim()
        {
            var direction=combat.LastAim;
            if(Mouse.current!=null&&Camera.main)
            {
                var screen=Mouse.current.position.ReadValue();var ray=Camera.main.ScreenPointToRay(new Vector3(screen.x,screen.y,0));float distance;
                if(new Plane(Vector3.up,transform.position+Vector3.up*1.05f).Raycast(ray,out distance)){direction=ray.GetPoint(distance)-transform.position;direction.y=0;}
            }
            return direction.sqrMagnitude>0.001f?direction.normalized:Vector3.back;
        }
    }
}
