using UnityEngine;
namespace RogueLike25D.GAS
{
    public sealed class WarriorRingEffect : MonoBehaviour
    {
        private const int Segments = 128;
        private Mesh mesh;
        private Material material;
        private float age;
        private Color tint;
        private readonly Vector3[] vertices = new Vector3[(Segments + 1) * 4];
        private readonly Color[] colors = new Color[(Segments + 1) * 4];
        public float Radius { get; private set; }
        public bool Ultimate { get; private set; }
        public float Duration => Ultimate ? 0.65f : 0.36f;

        public static void Spawn(Vector3 point, float radius, Color color, bool ultimate = false)
        {
            var root = new GameObject("Warrior radial slash", typeof(MeshFilter), typeof(MeshRenderer));
            root.transform.position = point + Vector3.up * 0.55f;
            var ring = root.AddComponent<WarriorRingEffect>();
            ring.Radius = radius; ring.tint = color; ring.Ultimate = ultimate;
            ring.mesh = new Mesh { name = "Radial slash ring" };
            ring.mesh.MarkDynamic();
            var indices = new int[Segments * 3 * 6]; int k = 0;
            for (int i = 0; i < Segments; i++)
                for (int b = 0; b < 3; b++)
                {
                    int a = i * 4 + b, c = (i + 1) * 4 + b;
                    indices[k++] = a; indices[k++] = c; indices[k++] = a + 1;
                    indices[k++] = a + 1; indices[k++] = c; indices[k++] = c + 1;
                }
            ring.mesh.vertices = ring.vertices;
            ring.mesh.triangles = indices;
            root.GetComponent<MeshFilter>().sharedMesh = ring.mesh;
            ring.material = new Material(Resources.Load<Material>("Gameplay/SwordSlash"));
            root.GetComponent<MeshRenderer>().sharedMaterial = ring.material;
            root.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.Render();
            if (ultimate) GASVisuals.Ring(point, new Color(1, 0.76f, 0.36f), radius * 0.72f);
        }

        private void Render()
        {
            float t = Mathf.Clamp01(age / Duration);
            float r = Radius * (Ultimate ? Mathf.Lerp(0.55f, 1, Mathf.Clamp01(t * 5)) : 0.82f + 0.18f * Mathf.Clamp01(t * 4));
            for (int i = 0; i <= Segments; i++)
                for (int b = 0; b < 4; b++)
                {
                    float angle = i * Mathf.PI * 2 / Segments;
                    float factor = b == 0 ? 0.65f : b == 1 ? 0.89f : b == 2 ? 0.98f : 1;
                    vertices[i * 4 + b] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * r * factor;
                    var color = b == 2 ? Color.white : tint;
                    color.a = (1 - t) * (b == 0 || b == 3 ? 0 : b == 1 ? 0.5f : 1);
                    colors[i * 4 + b] = color;
                }
            mesh.vertices = vertices; mesh.colors = colors; mesh.RecalculateBounds();
        }

        private void Update()
        {
            if (PlayerProgression.ChoiceOpen) return;
            age += Time.deltaTime; Render();
            if (age >= Duration) Destroy(gameObject);
        }

        private void OnDestroy() { if (mesh) Destroy(mesh); if (material) Destroy(material); }
    }
}
