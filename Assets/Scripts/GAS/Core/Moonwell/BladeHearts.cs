namespace RogueLike25D.Moonwell
{
    public sealed partial class BladeSession
    {
        // Body bumps still separate units. Attack hitboxes are handled independently.
        internal bool ContactDamageEnabled { get; set; }

        void Contacts()
        {
            foreach (var e in enemies)
            {
                if (e.Hp <= 0 || e.Stun > 0 || e.Air > 0 || e.Travel > 0 || e.ContactLock > 0 ||
                   e.Vulnerable > 0 || e.Feint > 0 || e.Windup > 0 && e.Attack == Pattern.Thrust) continue;
                foreach (var f in players)
                {
                    var delta = f.Pos - e.Pos;
                    if (f.Hp <= 0 || f.Dash > 0 || f.Immunity > 0 || f.ContactGrace > 0 ||
                        delta.Length > e.Radius + 12 || !Court.Clear(f.Pos, e.Pos)) continue;
                    var n = delta.Length < .01f ? e.Dir : delta.Unit;
                    if (ContactDamageEnabled) combat.Vitals.Hurt(f, .5f, n, true);
                    if (!e.Boss && e.Windup <= 0)
                        EnemyAttacks.Travel(e, Court.Move(e.Pos, n * (-17), e.Radius, false), .13f, true);
                    e.ContactLock = .8f;
                }
            }
        }
    }
}
