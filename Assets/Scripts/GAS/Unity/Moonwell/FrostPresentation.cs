using UnityEngine;

namespace RogueLike25D.GAS
{
    // Rendering ports can be implemented by a preview canvas without a running game.
    public interface IStatusCanvas
    {
        void Crystal(Vector2 at, Color color, float width, float height);
        void Stroke(Vector2 start, Vector2 end, float thickness, Color color);
        void Spark(Vector2 at, Color color, float radius);
        void Circle(Vector2 at, float radius, float thickness, Color color, float squash);
        void Debris(Vector2 center, Color color, float progress, int count, float range);
    }

    public static class FrostPresentation
    {
        public const string Sound = "ice";
        public static readonly Color Ice = new Color(.34f, .87f, 1);
        public static readonly Color Tint = new Color(.34f, .87f, 1, .51f);

        public static void DrawShell(IStatusCanvas canvas, Vector2 foot, float size, float secondsLeft)
        {
            if (secondsLeft <= 0) return;
            float r = Mathf.Min(size * .52f, 78);
            float scale = Mathf.Clamp01(secondsLeft * 16);
            for (int j = -1; j <= 1; j++)
            {
                float height = size * (j == 0 ? 1.03f : .69f) * scale;
                var tip = foot + new Vector2(j * r * .84f, -height);
                var edge = foot + new Vector2(j * r * .57f, 5);
                var facet = Ice;
                facet.a = j == 0 ? .43f : .76f;
                canvas.Crystal((tip + edge) / 2, facet, r * .93f, height);
                canvas.Stroke(edge, tip, 2, new Color(1, 1, 1, .87f));
                canvas.Spark(tip, Ice, 7);
            }
            canvas.Circle(foot, r, 3, Ice, .35f);
        }

        public static void Pulse(IStatusCanvas canvas, Vector2 center, float radius, float t) =>
            canvas.Circle(center, radius * (.5f + .5f * t), 16, new Color(.39f, .97f, .86f, Mathf.Clamp01(1 - t)), 1);

        public static void Shatter(IStatusCanvas canvas, Vector2 center, float t) =>
            canvas.Debris(center, Ice, t, 13, 61);
    }
}
