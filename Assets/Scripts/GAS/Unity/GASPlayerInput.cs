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
            if(VictoryScreen.IsOpen||UpgradeSelectionUI.ConsumedInputThisFrame)return;
            bool right=Application.isFocused&&Mouse.current!=null&&Mouse.current.rightButton.isPressed;
            if(PlayerProgression.ChoiceOpen){if(combat.IsCharging&&!right)combat.CancelCharge();return;}
            if(!Application.isFocused){combat.CancelCharge();return;}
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
