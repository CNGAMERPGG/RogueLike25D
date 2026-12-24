using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed class GASVisuals : MonoBehaviour
    {
        private float lifetime = 0.65f;
        private Material ownedMaterial;
        public static Material Material(Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor", color); return material;
        }
        public static void Ring(Vector3 point, Color color, float radius)
        {
            var item = new GameObject("Ability ring", typeof(LineRenderer));
            var effect = item.AddComponent<GASVisuals>(); effect.ownedMaterial = Material(color);
            var line = item.GetComponent<LineRenderer>(); line.sharedMaterial = effect.ownedMaterial;
            int segments = Mathf.Clamp(Mathf.CeilToInt(radius * 20), 32, 160);
            line.positionCount = segments + 1; line.widthMultiplier = 0.035f; line.useWorldSpace = true;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                line.SetPosition(i, new Vector3(point.x + Mathf.Cos(angle) * radius, 0.04f, point.z + Mathf.Sin(angle) * radius));
            }
        }
        public static void Text(Vector3 point, string value, Color color)
        {
            CombatTextPresenter.Spawn(point, value, color);
        }
        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0) Destroy(gameObject);
        }
        private void OnDestroy() {if (ownedMaterial) Destroy(ownedMaterial);}
    }
}
