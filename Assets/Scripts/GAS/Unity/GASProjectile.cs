using UnityEngine;
using RogueLike25D.GAS.Core;

namespace RogueLike25D.GAS
{
    public sealed class GASProjectile : MonoBehaviour
    {
        private AbilitySystemComponent owner;
        private GameplayAbilityAsset definition;
        private Vector3 direction;
        private float damage, remaining;
        private Material material;
        public static void Spawn(AbilitySystemComponent source, GameplayAbilityAsset ability, Vector3 direction, float damage)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            item.name = "Ember Projectile"; item.transform.position = source.transform.position + Vector3.up * 0.85f + direction * 0.45f;
            item.transform.localScale = Vector3.one * 0.26f;
            item.GetComponent<Collider>().enabled = false;
            var shot = item.AddComponent<GASProjectile>(); shot.owner = source; shot.definition = ability;
            shot.direction = direction; shot.damage = damage; shot.remaining = ability.range;
            shot.material = GASVisuals.Material(ability.cueColor);
            item.GetComponent<Renderer>().sharedMaterial = shot.material;
        }
        private void Update()
        {
            if (!owner || owner.Model == null) {Destroy(gameObject); return;}
            if(PlayerProgression.ChoiceOpen)return;
            float distance = Mathf.Min(definition.projectileSpeed * Time.deltaTime, remaining);
            var hits = Physics.SphereCastAll(transform.position, 0.12f, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            RaycastHit? closest = null;
            foreach (var hit in hits)
            {
                var actor = hit.collider.GetComponentInParent<AbilitySystemComponent>();
                if (actor && (actor == owner || actor.isPlayer == owner.isPlayer || actor.Model.Tags.Has("State.Dead"))) continue;
                if (!closest.HasValue || hit.distance < closest.Value.distance) closest = hit;
            }
            if (closest.HasValue)
            {
                var hit = closest.Value;
                var target = hit.collider.GetComponentInParent<AbilitySystemComponent>();
                if (target && target.Model != null)
                {
                    DamageExecution.Apply(owner.Model, target.Model, damage, "Damage.Fire");
                    foreach (var effect in definition.targetEffects) if (effect) target.Model.ApplyEffect(effect.Build(), owner.Model);
                }
                GASVisuals.Ring(hit.point, definition.cueColor, 0.7f);
                Destroy(gameObject); return;
            }
            transform.position += direction * distance; remaining -= distance;
            if (remaining <= 0f) Destroy(gameObject);
        }
        private void OnDestroy() {if (material) Destroy(material);}
    }
}
