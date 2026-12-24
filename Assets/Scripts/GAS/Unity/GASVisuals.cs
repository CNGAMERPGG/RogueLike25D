using UnityEngine;

namespace RogueLike25D.GAS
{
    public sealed class GASVisuals : MonoBehaviour
    {
        private float lifetime = 0.65f;
        private bool floating;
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
            line.positionCount = 33; line.widthMultiplier = 0.035f; line.useWorldSpace = true;
            for (int i = 0; i <= 32; i++)
            {
                float angle = i * Mathf.PI * 2f / 32f;
                line.SetPosition(i, new Vector3(point.x + Mathf.Cos(angle) * radius, 0.04f, point.z + Mathf.Sin(angle) * radius));
            }
        }
        public static void Text(Vector3 point, string value, Color color)
        {
            var item = new GameObject("Combat number", typeof(TextMesh)); item.transform.position = point;
            item.AddComponent<GASVisuals>().floating = true;
            var text = item.GetComponent<TextMesh>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = value; text.color = color; text.fontSize = 42; text.characterSize = 0.06f; text.anchor = TextAnchor.MiddleCenter;
        }
        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (floating) {transform.position += Vector3.up * Time.deltaTime; if (Camera.main) transform.rotation = Camera.main.transform.rotation;}
            if (lifetime <= 0) Destroy(gameObject);
        }
        private void OnDestroy() {if (ownedMaterial) Destroy(ownedMaterial);}
    }
}
