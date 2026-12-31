using UnityEngine;
using static UnityEngine.Mathf;

namespace Moonwell.Dojo3D
{
    internal enum SentinelPhase { Idle, Chase, Windup, Strike, Recover, Hurt, Airborne, Broken, Down, Respawn }
    internal enum SentinelSkill { Sweep, Thrust, Slam }

    // Floor cues and hit tests share a single snapshot, taken at the start of the tell.
    internal static class SentinelRules
    {
        internal const int HeroMax = 120, MaxFoes = 3, Health = 2400;
        internal const float SweepReach = 3, SweepHalfAngle = 70, ThrustRange = 5.2f, ThrustWidth = .72f;
        internal const float SlamOffset = 1.15f, SlamRadius = 2.6f, BreakTime = 1.7f;
        internal static string Name(SentinelSkill s) => s == SentinelSkill.Sweep ? "横扫" : s == SentinelSkill.Thrust ? "突刺" : "重砸";
        internal static int Power(SentinelSkill s) => s == SentinelSkill.Sweep ? 14 : s == SentinelSkill.Thrust ? 18 : 24;
        internal static float Tell(SentinelSkill s) => s == SentinelSkill.Sweep ? .50f : s == SentinelSkill.Thrust ? .62f : .85f;

        internal static bool Contains(SentinelSkill skill, Vector3 origin, Vector3 facing, Vector3 feet)
        {
            var d = feet - origin;
            if (d.y > (skill == SentinelSkill.Slam ? .46f : 1.05f)) return false;
            d.y = 0;
            float f = Vector3.Dot(d, facing);
            if (skill == SentinelSkill.Thrust)
                return f >= 0 && f <= ThrustRange && Abs(d.x*facing.z - d.z*facing.x) <= ThrustWidth;
            if (skill == SentinelSkill.Slam)
                return (d - facing*SlamOffset).sqrMagnitude <= SlamRadius*SlamRadius;
            return d.sqrMagnitude <= SweepReach*SweepReach && f >= d.magnitude*Cos(SweepHalfAngle*Deg2Rad);
        }
    }

    // One independent clock per fighter. The director only arbitrates who can start a tell.
    internal sealed class SentinelBrain
    {
        internal SentinelPhase Phase { get; private set; }
        internal SentinelSkill Skill { get; private set; }
        internal Vector3 Position, Facing, Origin;
        internal int HP { get; private set; }
        internal float Strain { get; private set; }
        internal float Progress => Clamp01(age / duration);
        internal float AnimationTime { get; private set; }
        internal bool Targetable => Phase != SentinelPhase.Down && Phase != SentinelPhase.Respawn;
        internal bool Attacking => Phase == SentinelPhase.Windup || Phase == SentinelPhase.Strike;
        internal bool Vulnerable => broken > 0;
        internal bool Armoured => Phase == SentinelPhase.Strike ||
            (Phase == SentinelPhase.Windup && Skill == SentinelSkill.Slam && Progress > .5f);
        float age, duration, cooldown, broken, lastHurt, travel;
        int beat;

        internal void Reset(int index, bool revive, bool crag)
        {
            // Approach diagonally so both silhouettes stay readable after a lunge.
            Position = Origin = crag ? FossilRim.Enemy(index) : index == 0 ? new Vector3(2.95f,0,.65f)
                : index == 1 ? new Vector3(-4.15f,0,.6f) : new Vector3(-.65f,0,3.2f);
            Facing = ((crag ? FossilRim.Spawn : new Vector3(0,0,-2.5f))-Position).normalized;
            Strain = lastHurt = broken = AnimationTime = 0;
            HP = SentinelRules.Health;
            beat = index;
            cooldown = .2f + .27f*index;
            Enter(revive ? SentinelPhase.Respawn : SentinelPhase.Idle, revive ? .65f : .75f);
        }

        void Enter(SentinelPhase p, float seconds)
        {
            Phase = p;
            duration = seconds;
            age = 0;
        }

        internal void Deflect(bool perfect, float stagger)
        {
            if (!Targetable) return;
            if (perfect) Break();
            else Enter(SentinelPhase.Recover, .43f + stagger);
        }

        internal void Disrupt() => Enter(SentinelPhase.Hurt, .24f);

        void Break()
        {
            Strain = 0;
            broken = SentinelRules.BreakTime;
            Enter(SentinelPhase.Broken, broken);
        }

        internal int Receive(int damage, bool secondary, bool launcher, bool heavy)
        {
            damage = Max(1, RoundToInt(damage * .88f * (Vulnerable ? 1.35f : 1)));
            damage = Min(HP, damage);
            HP -= damage;
            if (HP == 0)
            {
                Enter(SentinelPhase.Down, 2.2f);
                return damage;
            }

            bool inAir = launcher || Phase == SentinelPhase.Airborne;
            if (!Vulnerable)
            {
                Strain += secondary ? 3f : Clamp(12 + damage*.065f + (heavy ? 10 : 0), 14, 38);
                if (Strain >= 100) Break();
            }
            if (inAir && Phase != SentinelPhase.Airborne) Enter(SentinelPhase.Airborne, .35f);
            else if (!secondary && !Armoured && !Vulnerable && Phase != SentinelPhase.Airborne &&
                     (Phase != SentinelPhase.Windup || Progress < .4f))
                Enter(SentinelPhase.Hurt, heavy ? .31f : .18f);
            lastHurt = 0;
            return damage;
        }

        // Return true only on the one simulation step that crosses blade contact.
        internal bool Tick(float dt, Vector3 hero, bool mayAttack, bool airborne, Vector3 separation, CragBounds boundary)
        {
            if (dt <= 0) return false;
            float prev = Progress;
            age += dt;
            AnimationTime += dt;
            cooldown -= dt;
            lastHurt += dt;
            broken = Max(0, broken-dt);
            if (lastHurt > 2) Strain = Max(0, Strain-12*dt);
            var d = hero-Position;
            d.y = 0;
            float distance = d.magnitude;
            var dir = distance > .001f ? d / distance : Facing;
            switch (Phase)
            {
                case SentinelPhase.Down:
                    break; // Respawn also replaces the shared status object.
                case SentinelPhase.Airborne:
                    if (!airborne)
                    {
                        if (Vulnerable) Enter(SentinelPhase.Broken, broken);
                        else Enter(SentinelPhase.Hurt, .30f);
                    }
                    break;
                case SentinelPhase.Windup:
                    if (Progress >= 1)
                        Enter(SentinelPhase.Strike, Skill == SentinelSkill.Sweep ? .28f : Skill == SentinelSkill.Thrust ? .34f : .38f);
                    break;
                case SentinelPhase.Strike:
                    if (Skill == SentinelSkill.Thrust)
                        Position = Origin + Facing * (travel * SmoothStep(0,1,2*Progress));
                    if (prev < .5f && Progress >= .5f)
                        return SentinelRules.Contains(Skill, Origin, Facing, hero);
                    if (Progress >= 1)
                        Enter(SentinelPhase.Recover, Skill == SentinelSkill.Slam ? 1.05f : .72f);
                    break;
                case SentinelPhase.Chase:
                    if (boundary != null && !boundary.Clear(Position,hero,FossilRim.BodyRadius))
                    {
                        // A waypoint is never an attack target or a stopping point.
                        Vector3 hop = boundary.Guide(Position,hero,FossilRim.BodyRadius);
                        hop.y = 0;
                        if ((hop-Position).sqrMagnitude > .00001f)
                            Facing = Vector3.RotateTowards(Facing,(hop-Position).normalized,dt*10,0).normalized;
                        Position = Vector3.MoveTowards(Position,hop,dt*4.15f);
                        break;
                    }
                    Facing = Vector3.RotateTowards(Facing, dir, dt*10, 0).normalized;
                    bool rush = distance > 2.48f && distance <= 4.85f;
                    if (mayAttack && cooldown <= 0 && distance <= 4.85f && Vector3.Dot(dir,Facing) > .97f)
                    {
                        Skill = rush ? SentinelSkill.Thrust : (beat%3 == 1 ? SentinelSkill.Slam : SentinelSkill.Sweep);
                        if (!rush) beat++;
                        Facing = dir;
                        Origin = Position;
                        travel = Clamp(distance-1.88f,0,3);
                        Enter(SentinelPhase.Windup, SentinelRules.Tell(Skill));
                    }
                    else
                    {
                        float speed = distance > 5 ? 4.7f : 3.25f;
                        float gap = mayAttack ? 1.85f : 2.6f;
                        var step = dir * Clamp(4*(distance-gap),-2,speed) + separation;
                        if (!mayAttack && distance < 3.6f)
                            step += Vector3.Cross(Vector3.up,dir) * 1.22f;
                        Position += dt * Vector3.ClampMagnitude(step,speed);
                    }
                    break;
                default:
                    if (Progress >= 1) Enter(SentinelPhase.Chase, .6f);
                    break;
            }
            return false;
        }
    }
}
