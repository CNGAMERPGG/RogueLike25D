using System;

namespace RogueLike25D.Moonwell
{
    public static class CourtNavigation
    {
        // Cache the visibility graph once per collision radius. Dynamic endpoints only need
        // a line-of-sight test to each visible corner, even for paths around both ponds.
        sealed class Navigation
        {
            readonly V[] nodes;
            readonly float[,] costs;
            readonly float radius;
            internal Navigation(float size)
            {
                radius = size;
                var corners = new System.Collections.Generic.List<V> { Court.Shrine };
                for (int k = 1; k < Court.Walls.Length; k++)
                {
                    var wall = Court.Walls[k];
                    V center = default;
                    foreach (var p in wall) center += p * (1f / wall.Length);
                    foreach (var p in wall)
                    {
                        var corner = p + (p - center).Unit * (radius * 1.4f + 6);
                        if (Court.Open(corner, radius)) corners.Add(corner);
                    }
                }
                nodes = corners.ToArray();
                int n = nodes.Length;
                costs = new float[n, n];
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < i; j++)
                        costs[i, j] = costs[j, i] = Court.Clear(nodes[i], nodes[j], radius) ? (nodes[i] - nodes[j]).Length : float.PositiveInfinity;
                for (int k = 0; k < n; k++)
                    for (int i = 0; i < n; i++)
                        for (int j = 0; j < n; j++) costs[i, j] = Math.Min(costs[i, j], costs[i, k] + costs[k, j]);
            }
            public V Next(V pos, V goal)
            {
                float best = float.PositiveInfinity;
                V result = goal;
                Span<float> tails = stackalloc float[nodes.Length];
                bool nearWall = !Court.Open(goal, radius);
                for (int j = 0; j < nodes.Length; j++)
                {
                    float distance = (nodes[j] - goal).Length;
                    tails[j] = Court.Clear(nodes[j], goal, nearWall ? 3 : radius) ? distance : 1000 + distance;
                }
                for (int i = 0; i < nodes.Length; i++)
                {
                    float start = (pos - nodes[i]).Length;
                    if (start < 4 || !Court.Clear(pos, nodes[i], radius)) continue;
                    for (int j = 0; j < nodes.Length; j++)
                    {
                        float sum = start + costs[i, j] + tails[j];
                        if (sum < best) { best = sum; result = nodes[i]; }
                    }
                }
                return result;
            }
        }
        static readonly Navigation HeroRoute = new Navigation(12), SmallRoute = new Navigation(EnemyProfile.GuardRadius),
            BossRoute = new Navigation(EnemyProfile.BossRadius);
        public static V Waypoint(V pos, V goal, float radius)
        {
            if (Court.Clear(pos, goal, radius)) return goal;
            return (radius == 12 ? HeroRoute : radius == EnemyProfile.GuardRadius ? SmallRoute : BossRoute).Next(pos, goal);
        }
    }
}
