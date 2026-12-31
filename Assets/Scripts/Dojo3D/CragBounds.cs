using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    // World-space footprint shared by the motor, sight tests and enemy steering.
    // The ordered rim is convex. Boulders leave room for an actor between them.
    internal sealed class CragBounds
    {
        const float Skin = .0005f;
        const int Samples = 12;
        readonly Vector3[] normals, rocks;
        readonly float[] planes, sizes;
        readonly int walls;

        // Reuse the visibility graph for all pursuers of the same size.
        readonly Vector3[] nodes;
        readonly float[,] edges;
        readonly float[] cost;
        readonly bool[] closed;
        int nodeCount;
        float graphRadius = -1;

        internal CragBounds(Vector3[] rim, Vector3[] centers, float[] radii)
        {
            normals = new Vector3[rim.Length];
            planes = new float[rim.Length];
            var inside = Vector3.zero;
            foreach (var p in rim) inside += p;
            inside /= rim.Length;
            for (int i = 0; i < rim.Length; i++)
            {
                var edge = rim[(i+1)%rim.Length] - rim[i];
                var n = new Vector3(-edge.z,0,edge.x).normalized;
                if (n.sqrMagnitude < .5f) continue;
                if (Vector3.Dot(n,inside-rim[i]) < 0) n = -n;
                normals[walls] = n;
                planes[walls++] = Vector3.Dot(n,rim[i]);
            }
            rocks = new Vector3[centers.Length];
            for (int i = 0; i < centers.Length; i++) rocks[i] = Flat(centers[i]);
            sizes = (float[])radii.Clone();
            int count = Samples*rocks.Length;
            nodes = new Vector3[count];
            edges = new float[count,count];
            cost = new float[count];
            closed = new bool[count];
        }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x,0,p.z);

        internal bool Contains(Vector3 pos, float radius) => Clear(pos,pos,radius);

        internal bool Clear(Vector3 from, Vector3 to, float radius)
        {
            for (int i = 0; i < walls; i++)
            {
                float limit = planes[i]+radius-Skin;
                if (Vector3.Dot(from,normals[i]) < limit || Vector3.Dot(to,normals[i]) < limit)
                    return false;
            }
            return Visible(Flat(from),Flat(to),radius);
        }

        // Both endpoints have already been checked against the convex rim.
        bool Visible(Vector3 from, Vector3 to, float radius)
        {
            Vector3 delta = to-from;
            float length2 = delta.sqrMagnitude;
            for (int i = 0; i < rocks.Length; i++)
            {
                var offset = rocks[i]-from;
                float t = length2 > 0 ? Clamp01(Vector3.Dot(offset,delta)/length2) : 0;
                float r = sizes[i]+radius-Skin;
                if ((offset-delta*t).sqrMagnitude < r*r) return false;
            }
            return true;
        }

        // Resolve an invalid spawn, map switch or target with a smaller body.
        Vector3 Project(Vector3 pos, float radius)
        {
            pos.y = 0;
            for (int pass = 0; pass < 16; pass++)
            {
                bool moved = false;
                for (int i = 0; i < walls; i++)
                {
                    float gap = planes[i]+radius-Vector3.Dot(pos,normals[i]);
                    if (gap <= 0) continue;
                    pos += normals[i]*(gap+Skin);
                    moved = true;
                }
                for (int i = 0; i < rocks.Length; i++)
                {
                    var d = pos-rocks[i];
                    float r = sizes[i]+radius;
                    if (d.sqrMagnitude >= r*r) continue;
                    pos = rocks[i] + (d.sqrMagnitude < 1e-8f ? Vector3.right : d.normalized)*(r+Skin);
                    moved = true;
                }
                if (!moved) break;
            }
            return pos;
        }

        // Sweep the full displacement, then slide the remainder along the contact
        // tangent. A long dash cannot tunnel through even the smallest rock.
        internal Vector3 Move(Vector3 from, Vector3 to, float radius)
        {
            var p = Project(from,radius);
            var step = Flat(to)-p;
            for (int pass = 0; pass < 5 && step.sqrMagnitude > 1e-10f; pass++)
            {
                float t = 1;
                var normal = Vector3.zero;
                for (int i = 0; i < walls; i++)
                {
                    float speed = -Vector3.Dot(step,normals[i]);
                    if (speed <= 0) continue;
                    float gap = Vector3.Dot(p,normals[i])-planes[i]-radius;
                    if (gap >= speed*t) continue;
                    t = Max(0,gap/speed);
                    normal = normals[i];
                }
                for (int i = 0; i < rocks.Length; i++)
                {
                    var offset = rocks[i]-p;
                    float along = Vector3.Dot(step,offset);
                    if (along <= 0) continue;
                    float r = sizes[i]+radius;
                    float disc = along*along-step.sqrMagnitude*(offset.sqrMagnitude-r*r);
                    if (disc <= 0) continue;
                    float hit = Max(0,(along-Sqrt(disc))/step.sqrMagnitude);
                    if (hit >= t) continue;
                    t = hit;
                    normal = (step*t-offset).normalized;
                }
                p += step*t;
                if (t >= 1) break;
                p += normal*Skin;
                step = (step-normal*Vector3.Dot(step,normal))*(1-t);
            }
            p = Project(p,radius);
            p.y = to.y;
            return p;
        }

        void BuildGraph(float radius)
        {
            graphRadius = radius;
            nodeCount = 0;
            for (int i = 0; i < rocks.Length; i++)
            {
                // Circumscribe each expanded circle so adjacent chords are walkable.
                float ring = (sizes[i]+radius+.035f)/Cos(PI/Samples);
                for (int j = 0; j < Samples; j++)
                {
                    float a = j*(2*PI/Samples);
                    var p = rocks[i] + new Vector3(Cos(a),0,Sin(a))*ring;
                    if (Contains(p,radius)) nodes[nodeCount++] = p;
                }
            }
            for (int i = 0; i < nodeCount; i++)
                for (int j = 0; j < i; j++)
                    edges[i,j] = edges[j,i] = Visible(nodes[i],nodes[j],radius)
                        ? Vector3.Distance(nodes[i],nodes[j]) : float.PositiveInfinity;
        }

        internal Vector3 Guide(Vector3 from, Vector3 goal, float radius)
        {
            var start = Project(from,radius);
            var end = Project(goal,radius);
            if (Visible(start,end,radius)) return new Vector3(end.x,goal.y,end.z);
            if (radius != graphRadius) BuildGraph(radius);

            // Dijkstra from the destination. The first visible hop need not be
            // on the nearest rock, so a pursuer can steer around multiple rocks.
            for (int i = 0; i < nodeCount; i++)
            {
                closed[i] = false;
                cost[i] = Visible(nodes[i],end,radius) ? Vector3.Distance(nodes[i],end) : float.PositiveInfinity;
            }
            var point = start;
            float best = float.PositiveInfinity;
            for (;;)
            {
                int k = -1;
                float distance = best;
                for (int i = 0; i < nodeCount; i++)
                    if (!closed[i] && cost[i] < distance) { k = i; distance = cost[i]; }
                if (k < 0) break;
                closed[k] = true;
                float total = distance + Vector3.Distance(start,nodes[k]);
                if (total < best-Skin && Visible(start,nodes[k],radius))
                {
                    best = total;
                    point = nodes[k];
                }
                for (int i = 0; i < nodeCount; i++)
                    if (!closed[i]) cost[i] = Min(cost[i],distance+edges[k,i]);
            }
            point.y = goal.y;
            return point;
        }
    }
}
