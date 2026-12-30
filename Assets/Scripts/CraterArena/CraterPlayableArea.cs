using UnityEngine;

namespace RogueLike25D.CraterArena
{
    public sealed class CraterPlayableArea : MonoBehaviour
    {
        [SerializeField] private float outerRadius = 10.55f;
        [SerializeField] private Vector3 center = Vector3.zero;
        [SerializeField] private Vector2 halfExtents = new Vector2(11.3f, 6.15f);

        public float OuterRadius { get => outerRadius; set => outerRadius = Mathf.Max(1f, value); }
        public Vector3 Center { get => center; set => center = value; }
        public Vector2 HalfExtents { get => halfExtents; set => halfExtents = new Vector2(Mathf.Max(1f, value.x), Mathf.Max(1f, value.y)); }

        public Vector3 Clamp(Vector3 position, float padding = 0.35f)
        {
            var flat = position - center;
            flat.y = 0f;
            var extents = new Vector2(Mathf.Max(0.25f, halfExtents.x - padding), Mathf.Max(0.25f, halfExtents.y - padding));
            var clamped = new Vector3(Mathf.Clamp(flat.x, -extents.x, extents.x), 0f, Mathf.Clamp(flat.z, -extents.y, extents.y)) + center;
            clamped.y = position.y;
            return new Vector3(clamped.x, clamped.y, clamped.z);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.36f, 0.58f, 0.28f, 0.7f);
            Gizmos.DrawWireSphere(transform.position + center, outerRadius);
        }
    }
}
