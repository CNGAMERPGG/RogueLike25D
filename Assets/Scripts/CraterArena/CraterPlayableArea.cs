using UnityEngine;

namespace RogueLike25D.CraterArena
{
    public sealed class CraterPlayableArea : MonoBehaviour
    {
        [SerializeField] private float outerRadius = 10.55f;
        [SerializeField] private Vector3 center = Vector3.zero;

        public float OuterRadius { get => outerRadius; set => outerRadius = Mathf.Max(1f, value); }
        public Vector3 Center { get => center; set => center = value; }

        public Vector3 Clamp(Vector3 position, float padding = 0.35f)
        {
            var flat = position - center;
            flat.y = 0f;
            var radius = Mathf.Max(0.25f, outerRadius - padding);
            if (flat.magnitude <= radius) return position;
            var clamped = center + flat.normalized * radius;
            clamped.y = position.y;
            return clamped;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.36f, 0.58f, 0.28f, 0.7f);
            Gizmos.DrawWireSphere(transform.position + center, outerRadius);
        }
    }
}
