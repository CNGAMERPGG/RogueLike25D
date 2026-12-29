using System;
using RogueLike25D.Moonwell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RogueLike25D.GAS
{
    // Presentation only. Real time keeps a parry pulse short even during hit stop.
    internal sealed class MoonwellPadFeedback
    {
        enum Pulse { None, Light, Heavy, Critical, Block, Evade, Hurt, Perfect }
        Pulse active;
        Vector2 peak, sent;
        float started, duration, nextStrike, nextCrit;
        int swingTick = -1;
        bool heavySwing;
        Gamepad target, unsupported;

        internal void Cue(RogueLike25D.Moonwell.Cue cue, int local, Fighter self)
        {
            if (self == null || cue.Owner != local || self.Id != local) return;
            float now = Time.unscaledTime;
            switch (cue.Kind)
            {
                // A swing is not a hit. Pair it with actual damage in the same tick
                // so whiffs and lingering bleed ticks don't produce a steady buzz.
                case "cut":
                case "slash":
                    swingTick = cue.Tick;
                    heavySwing = cue.Value == (int)Skill.Greatsword || cue.Value == (int)Skill.Hammer;
                    return;
                case "weight": // Sent once on a confirmed heavy contact.
                    if (now >= nextStrike) Start(Pulse.Heavy, .6f, .17f, .105f);
                    break;
                case "hit":
                    if (swingTick != cue.Tick || now < nextStrike) return;
                    if (heavySwing) Start(Pulse.Heavy, .6f, .17f, .105f);
                    else Start(Pulse.Light, .08f, .24f, .055f);
                    break;
                case "crit":
                    if (now < nextCrit) return;
                    nextCrit = now + .32f;
                    Start(Pulse.Critical, .49f, .67f, .105f);
                    break;
                case "hurt":
                case "fall":
                    Start(Pulse.Hurt, .69f, .44f, .17f);
                    break;
                case "parry":
                    if (cue.Value == 1) Start(Pulse.Perfect, .86f, .96f, .15f);
                    else Start(Pulse.Block, .19f, .37f, .07f);
                    break;
                case "evade":
                    if (cue.Value == 1) Start(Pulse.Evade, .07f, .32f, .14f);
                    break;
            }
        }

        void Start(Pulse kind, float low, float high, float length)
        {
            float now = Time.unscaledTime;
            if (now - started < duration && (int)kind <= (int)active) return;
            active = kind;
            started = now;
            duration = length;
            peak = new Vector2(low, high);
            nextStrike = now + length + .075f;
        }

        // Pure output query for device-free play checks. x = bass, y = treble.
        internal Vector2 Motors(Fighter self, float secondsAhead = 0)
        {
            float age = Time.unscaledTime + secondsAhead - started;
            if (age < duration)
            {
                if (active == Pulse.Evade) return age < .045f || age >= .095f ? peak : Vector2.zero;
                return peak * Mathf.Clamp01((duration - age) / (duration * .78f));
            }
            if (self == null || self.ChargeSlot != 1) return Vector2.zero;
            float power = Mathf.Clamp01(self.Charge);
            return new Vector2(.16f, .07f) * power;
        }

        internal void Tick(Gamepad pad, Fighter self)
        {
            if (target != null && target != pad) Stop();
            // Virtual gamepads can drive the full input loop without writing to hardware.
            if (pad == null || !pad.native || !pad.added || pad == unsupported || self == null)
            {
                Stop();
                return;
            }
            target = pad;
            Vector2 value = Motors(self);
            if (value == sent) return;
            try
            {
                pad.SetMotorSpeeds(value.x, value.y);
                sent = value;
            }
            catch (Exception error) when (DeviceError(error))
            {
                unsupported = pad;
                Stop();
            }
        }

        static bool DeviceError(Exception error) => error is InvalidOperationException ||
            error is NotSupportedException || error is ArgumentException;

        internal void Stop()
        {
            if (target != null && target.added && sent != Vector2.zero)
            {
                try { target.SetMotorSpeeds(0, 0); }
                catch (Exception error) when (DeviceError(error))
                {
                    // A disconnect can invalidate the handle between checking and writing.
                    unsupported = target;
                }
            }
            target = null;
            sent = peak = Vector2.zero;
            active = Pulse.None;
            started = duration = nextStrike = nextCrit = 0;
            swingTick = -1;
        }
    }
}
