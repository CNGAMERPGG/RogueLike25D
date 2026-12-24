using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(20)]
    public sealed class GASPlayerInput : MonoBehaviour
    {
        private AbilitySystemComponent actor;
        private void Awake() {actor = GetComponent<AbilitySystemComponent>();}
        private void Update()
        {
            if (!actor || actor.Model == null||PlayerProgression.ChoiceOpen) return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if(keyboard.fKey.wasPressedThisFrame)ActivateArc();
                if (keyboard.qKey.wasPressedThisFrame) Activate(1);
                if (keyboard.spaceKey.wasPressedThisFrame) Activate(2);
                if (keyboard.eKey.wasPressedThisFrame) Activate(3);
                if (keyboard.rKey.wasPressedThisFrame) Activate(4);
                if (keyboard.tKey.wasPressedThisFrame) actor.ResetVitals();
                if (keyboard.f1Key.wasPressedThisFrame) GASHud.ShowDebug = !GASHud.ShowDebug;
            }
            ProcessPrimaryInput(Application.isFocused&&Mouse.current!=null&&Mouse.current.leftButton.isPressed,GASHud.PointerOverHud(),Aim(SwordAimHeight()));
        }
        public bool ProcessPrimaryInput(bool held,bool overHud,AbilityTargetData aim)
        {
            if(!held||overHud||PlayerProgression.ChoiceOpen||!actor||actor.Model==null||actor.abilities.Length==0)return false;
            var ability=actor.abilities[0];if(!ability)return false;
            if(!actor.CanActivate(ability.abilityId,null,aim).Succeeded)return false;
            return actor.TryActivate(ability.abilityId,null,aim).Succeeded;
        }
        public bool ActivateArc()
        {
            return !PlayerProgression.ChoiceOpen&&actor&&actor.Model!=null&&actor.TryActivate("CrescentSlash").Succeeded;
        }
        public void Activate(int index)
        {
            if (PlayerProgression.ChoiceOpen||!actor || actor.Model == null || index < 0 || index >= actor.abilities.Length) return;
            var asset = actor.abilities[index];
            if(asset.executionKind==AbilityExecutionKind.ArcSlash){ActivateArc();return;}
            var aim = Aim(asset.executionKind==AbilityExecutionKind.SwordSlash?SwordAimHeight():0);
            AbilitySystemComponent target = null;
            float best = float.PositiveInfinity;
            foreach (var candidate in AbilitySystemComponent.Actors)
            {
                if(asset.executionKind==AbilityExecutionKind.SwordSlash)break;
                if (!candidate || candidate.isPlayer || candidate.Model == null || candidate.Model.Tags.Has("State.Dead")) continue;
                float sourceDistance = Vector3.Distance(transform.position, candidate.transform.position);
                if (sourceDistance > asset.range + 0.2f) continue;
                float score = asset.executionKind == AbilityExecutionKind.Melee ? sourceDistance : Vector3.Distance(aim.point, candidate.transform.position);
                if (score < best) {best = score; target = candidate;}
            }
            actor.TryActivate(asset.abilityId, target, aim);
        }
        private float SwordAimHeight(){var sword=GetComponent<SwordCombat>();return sword?sword.slashHeight:1.05f;}
        private AbilityTargetData Aim(float height=0)
        {
            Vector3 point = transform.position + actor.LastMoveDirection * 6;
            if (Mouse.current != null && Camera.main)
            {
                var position = Mouse.current.position.ReadValue();
                var ray = Camera.main.ScreenPointToRay(new Vector3(position.x, position.y, 0));
                float distance;
                if (new Plane(Vector3.up, transform.position+Vector3.up*height).Raycast(ray, out distance)) point = ray.GetPoint(distance);
            }
            Vector3 direction = point - transform.position; direction.y = 0;
            return new AbilityTargetData(point, direction.sqrMagnitude > 0.01f ? direction.normalized : actor.LastMoveDirection);
        }
    }
}
