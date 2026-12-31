using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    // Bind one immutable lookup per weapon. All times are in seconds of baked
    // motion unless the field explicitly describes an input window or multiplier.
    internal sealed class DojoTransitionRules
    {
        [Serializable] sealed class Link
        {
            public string from = null, to = null;
            public float[] lead = null;
            public bool mobile = false;
        }

        [Serializable] sealed class Seat
        {
            public string from = null;
            public float[] seconds = null;
        }

        [Serializable] sealed class Draw
        {
            public string action = null, clip = null, slide = null, air = null;
        }

        [Serializable] sealed class Data
        {
            public int[] tiers = null;
            public float[] recoveryScale = null, mobileLead = null, drawDamage = null;
            public float fadeDelay = 0, mobileLimit = 0, blend = 0, drawBlend = 0;
            public float chargeReset = .28f;
            public float chargeMinimum = 0, chargeReduction = 0, chargeTail = 0, chargeHold = 0;
            public Link[] links = null;
            public Seat[] seats = null;
            public string[] finishBeforeCharge = null;
            public Draw[] draws = null;
        }

        readonly Data data;
        readonly Dictionary<(string, string), Link> links = new();
        readonly Dictionary<string, float[]> seats = new();
        readonly Dictionary<(string, string), string> draws = new();

        internal float FadeDelay => data.fadeDelay;
        internal float Blend => data.blend;
        internal float DrawBlend => data.drawBlend;
        internal float ChargeReset => data.chargeReset;
        internal float ChargeHold => data.chargeHold;

        internal static DojoTransitionRules Load(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (!asset) throw new InvalidOperationException($"Missing transitions: {resourcePath}");
            try { return FromJson(asset.text); }
            catch (ArgumentException e) { throw new ArgumentException($"{resourcePath}: {e.Message}", e); }
        }

        internal static DojoTransitionRules FromJson(string json) =>
            new DojoTransitionRules(JsonUtility.FromJson<Data>(json));

        DojoTransitionRules(Data source)
        {
            data = source;
            Require(data?.tiers != null && data.tiers.Length > 0 && data.tiers[0] == 1, "tiers must begin at rank 1");
            for (int i = 1; i < data.tiers.Length; i++)
                Require(data.tiers[i] > data.tiers[i-1] && data.tiers[i] <= DojoSlot.MaxRank, "tiers must increase within max rank");

            CheckTiers(data.recoveryScale, "recoveryScale");
            CheckTiers(data.mobileLead, "mobileLead");
            Require(NonNegative(data.fadeDelay) && data.mobileLimit >= 0 && data.mobileLimit <= 1, "fadeDelay / mobileLimit");
            Require(NonNegative(data.blend) && NonNegative(data.drawBlend), "blend / drawBlend");
            Require(NonNegative(data.chargeMinimum) && data.chargeMinimum > 0 && NonNegative(data.chargeTail)
                && NonNegative(data.chargeReset) && NonNegative(data.chargeHold) && data.chargeReduction >= 0 && data.chargeReduction <= 1, "charge timing");
            Require(data.links != null, "links");
            foreach (var link in data.links)
            {
                Require(!string.IsNullOrWhiteSpace(link?.from) && !string.IsNullOrWhiteSpace(link.to), "missing link key");
                string key = $"{link.from} -> {link.to}";
                CheckTiers(link.lead, key);
                Require(links.TryAdd((link.from, link.to), link), $"duplicate link {key}");
            }
            foreach (var seat in data.seats ?? Array.Empty<Seat>())
            {
                Require(!string.IsNullOrWhiteSpace(seat?.from), "missing seat key");
                CheckTiers(seat.seconds, seat.from);
                Require(seats.TryAdd(seat.from, seat.seconds), $"duplicate seat {seat.from}");
            }
            foreach (var draw in data.draws ?? Array.Empty<Draw>())
            {
                Require(!string.IsNullOrWhiteSpace(draw?.action) && !string.IsNullOrWhiteSpace(draw.clip), "missing draw key");
                Require(DojoTerms.Strike(draw.action), $"unknown draw action {draw.action}");
                Require(draws.TryAdd(("charge", draw.action), draw.clip), $"duplicate draw {draw.action}");
                if (!string.IsNullOrWhiteSpace(draw.slide)) draws.Add(("FC", draw.action), draw.slide);
                if (!string.IsNullOrWhiteSpace(draw.air)) draws.Add(("JC", draw.action), draw.air);
            }
            if (draws.Count > 0)
                Require(data.drawDamage?.Length == DojoSlot.MaxRank &&
                    Array.TrueForAll(data.drawDamage, v => v > 0 && !float.IsInfinity(v)), "drawDamage must cover every rank");
        }

        static bool NonNegative(float v) => v >= 0 && !float.IsInfinity(v);
        static void Require(bool valid, string message)
        {
            if (!valid) throw new ArgumentException($"Invalid transition rules: {message}");
        }

        void CheckTiers(float[] values, string field) =>
            Require(values != null && (values.Length == 1 || values.Length == data.tiers.Length) &&
                Array.TrueForAll(values, NonNegative), $"{field} requires one non-negative value or one per tier");

        internal int Tier(int rank)
        {
            int i = data.tiers.Length;
            while (i > 1 && rank < data.tiers[i-1]) i--;
            return i;
        }

        float Value(float[] values, int rank)
        {
            int i = values.Length - 1;
            while (i > 0 && rank < data.tiers[i]) i--;
            return values[i];
        }

        internal float Lead(string from, string to, int toRank) =>
            links.TryGetValue((from, to), out var link) ? Value(link.lead, toRank) : -1;

        internal float RecoveryScale(int fromRank) => Value(data.recoveryScale, fromRank);

        internal float MobileTrim(string from, string to, int fromRank, float windup) =>
            links.TryGetValue((from, to), out var link) && link.mobile
                ? Mathf.Min(Value(data.mobileLead, fromRank), windup * data.mobileLimit) : 0;

        internal bool FinishBeforeCharge(string from) =>
            data.finishBeforeCharge != null && Array.IndexOf(data.finishBeforeCharge, from) >= 0;

        // Null predecessor means a standalone or moving charge. Keep the
        // animation's own seat time unless a linked predecessor has an override.
        internal float ChargeDuration(string from, int fromRank, int rank, float bakedSeat)
        {
            float seat = from != null && seats.TryGetValue(from, out var times) ? Value(times, fromRank) : bakedSeat;
            return Mathf.Max(data.chargeMinimum, seat * (1 - (rank-1)*data.chargeReduction)) + data.chargeTail;
        }

        internal bool IsDrawKey(string key) => draws.ContainsValue(key);

        internal string DrawClip(string action, int rank, string preparation = "charge") =>
            draws.TryGetValue((preparation, action), out string key) ? key + rank : null;

        internal void ValidateDrawClips(Func<string, bool> contains)
        {
            foreach (string key in draws.Values)
                for (int rank = 1; rank <= DojoSlot.MaxRank; rank++)
                    Require(contains(key + rank), $"missing draw clip {key}{rank}");
        }

        internal float DrawDamage(int chargeRank) => data.drawDamage[chargeRank-1];
    }
}
