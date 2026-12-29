using System;
using System.Collections.Generic;

namespace RogueLike25D.Moonwell
{
    public enum RewardPage { Fork, Skills, Shop }
    public enum Loot { Coins, SkillDraft, Boon }
    public enum Blessing { Edge, Tempo, Mercy, Reprisal, Breaker, Spring, Heart, Tide, Current, Focus, Precision, Eclipse, Haste, Sorcery, Plate, Remedy }
    public static class Blessings
    {
        public static readonly string[] Names = { "磨锋", "追潮", "斩尽", "回身一剑", "击破", "逢春", "莲心", "归潮", "踏浪", "共鸣", "鹰眼", "蚀月", "轻羽", "引星", "甲胄", "滋养" };
        public static readonly string[] Effects ={
            "攻击力 +4，普攻和武器技均受益。",
            "每第三次普攻额外造成 25% 伤害。",
            "对生命低于 35% 的敌人额外造成 15% 伤害。",
            "成功闪避或格挡后，下一次普攻伤害提高 45%。",
            "对僵直、破甲或虚弱的敌人额外造成 18% 伤害。",
            "生命降至两颗心或更低时，回复半颗心。每关一次。",
            "生命上限增加半颗心，立即补满新增的半颗心。",
            "每击败一名敌人，武器技能剩余冷却缩短 0.35 秒。",
            "闪避冷却缩短 0.1 秒。",
            "使用主动技后，接下来 3 秒伤害提高 10%。",
            "暴击率增加 5 个百分点，最高 25%。",
            "暴击伤害增加 12 个百分点，最高 198%。",
            "基础攻击速度提高 9 个百分点。",
            "法术强度提高 14 点。",
            "每次受击额外积累 7 点防御。",
            "每秒额外积累 1.5 点生命回复。"
        };
        public static bool Rare(Blessing b) => b == Blessing.Precision || b == Blessing.Eclipse;
        public static int Limit(Blessing b) => Rare(b) ? 4 : b == Blessing.Spring ? 2 : b == Blessing.Edge || b == Blessing.Heart ? 5 : 3;
    }

    public sealed partial class BladeSession
    {
        public static int RankCap(int floor) => floor < 6 ? 2 : floor < 11 ? 3 : floor < 15 ? 4 : 5;
        public static int Cost(Blessing b) => Blessings.Rare(b) ? 62 : b == Blessing.Heart ? 42 : 34;
        public static int Tuition(int rank) => 26 + rank * 8;
        public const int RefreshCost = 10, Stipend = 10;
        int BoonCap(Blessing b) => Math.Min(Blessings.Limit(b), room < 6 ? 1 : room < 11 ? 2 : room < 15 ? 3 : 5);
        bool Available(Fighter f, Blessing b) => f.Stack(b) < BoonCap(b) && (b != Blessing.Heart || f.HpMax < 10)
            && (f.Forge?.Loom == null || b != Blessing.Tide)
            && (!Blessings.Rare(b) || room >= 8) && (b < Blessing.Haste || room >= 6);
        List<Blessing> Pool(Fighter f, bool rare)
        {
            var pool = new List<Blessing>();
            for (int i = 0; i < Blessings.Names.Length; i++)
            {
                var b = (Blessing)i;
                if (Blessings.Rare(b) == rare && Available(f, b)) pool.Add(b);
            }
            return pool;
        }
        void OpenReward(Fighter f)
        {
            f.Gold += Stipend;
            if (f.Forge != null) { ForgeDeal(f); return; }
            OrdinaryFork(f);
        }
        void OrdinaryFork(Fighter f)
        {
            if (f.Forge == null && rooms.Plan.SkillReward) { OpenSkills(f); return; }
            f.Page = RewardPage.Fork;
            if (f.Forge?.Loom != null)
            {
                f.Prize = Loot.Coins;
                f.BonusGold = 18 + Roll(10) + room / 5;
                return;
            }
            int die = Roll(100);
            f.Prize = die < 40 ? Loot.Coins : die < (room < 6 ? 55 : 78) ? Loot.SkillDraft : Loot.Boon;
            if (room >= 6 && f.DraftWait >= 2) f.Prize = Loot.SkillDraft;
            f.DraftWait = f.Prize == Loot.SkillDraft ? 0 : f.DraftWait + 1;
            var pool = Pool(f, false);
            if (f.Forge != null && f.Prize == Loot.SkillDraft) f.Prize = Loot.Coins;
            if (f.Prize == Loot.Boon && pool.Count == 0) f.Prize = Loot.Coins;
            if (f.Prize == Loot.Coins) f.BonusGold = 22 + Roll(10) + room / 5;
            if (f.Prize == Loot.Boon) f.Choices = new[] { pool[Roll(pool.Count)] };
        }
        void OpenSkills(Fighter f)
        {
            f.DraftWait = 0;
            f.Page = RewardPage.Skills;
            f.Offers = Deal(f);
        }
        Fighter Customer(int owner, int revision, RewardPage page)
        {
            if (phase != Phase.Reward || revision != room) return null;
            return players.Find(p => p.Id == owner && !p.Chosen && p.Page == page);
        }
        public bool Claim(int owner, int revision, bool recover)
        {
            var f = Customer(owner, revision, RewardPage.Fork);
            if (f == null) return false;
            if (recover)
            {
                if (f.Hp >= f.HpMax) f.NextShield = true;
                else f.Hp = Math.Min(f.HpMax, f.Hp + 2);
            }
            else if (f.Prize == Loot.SkillDraft) { OpenSkills(f); return true; }
            else if (f.Prize == Loot.Coins) f.Gold += f.BonusGold;
            else if (!Grant(f, f.Choices[0])) return false;
            return Complete(f);
        }
        static void PreferUnseen(List<Blessing> pool, Fighter f, int count)
        {
            foreach (var mask in new[] { f.LastShelf, f.OlderShelf })
                if (pool.FindAll(b => (mask & (1UL << (int)b)) == 0).Count >= count)
                    pool.RemoveAll(b => (mask & (1UL << (int)b)) != 0);
        }
        void OpenShop(Fighter f)
        {
            f.Page = RewardPage.Shop;
            f.Sold = 0;
            var pool = Pool(f, false);
            var rare = Pool(f, true);
            bool special = rare.Count > 0 && (f.DryRolls >= 2 || Roll(100) < (room >= 13 ? 46 : 30));
            if (rare.Count > 0) f.DryRolls = special ? 0 : f.DryRolls + 1;
            PreferUnseen(pool, f, special ? 2 : 3);
            PreferUnseen(rare, f, 1);
            var shelf = new List<Blessing>();
            // Feature a continuation of an existing build when tier limits permit.
            var owned = pool.FindAll(b => f.Stack(b) > 0);
            if (owned.Count > 0) { var b = owned[Roll(owned.Count)]; shelf.Add(b); pool.Remove(b); }
            while (shelf.Count < (special ? 2 : 3) && pool.Count > 0)
            {
                int pick = Roll(pool.Count); shelf.Add(pool[pick]); pool.RemoveAt(pick);
            }
            if (special) shelf.Add(rare[Roll(rare.Count)]);
            f.OlderShelf = f.LastShelf;
            f.LastShelf = 0;
            foreach (var item in shelf) f.LastShelf |= 1UL << (int)item;
            f.Choices = shelf.ToArray();
        }
        public bool Refresh(int owner, int revision)
        {
            var f = Customer(owner, revision, RewardPage.Shop);
            if (f == null || f.Gold < RefreshCost || f.Refreshed) return false;
            f.Gold -= RefreshCost; f.Refreshed = true;
            OpenShop(f); return true;
        }
        public bool Buy(int owner, int revision, int index)
        {
            var f = Customer(owner, revision, RewardPage.Shop);
            if (f == null || index < 0 || index >= f.Choices.Length || (f.Sold & (1 << index)) != 0) return false;
            var b = f.Choices[index];
            if (f.Gold < Cost(b) || !Grant(f, b)) return false;
            f.Gold -= Cost(b); f.Sold |= 1 << index; return true;
        }
        public bool Train(int owner, int revision, int slot)
        {
            var f = Customer(owner, revision, RewardPage.Shop);
            if (f == null || f.Trained || slot < 1 || slot > 4) return false;
            if (f.Forge?.Loom != null) return Smith(f, slot);
            if (f.Forge != null)
            {
                if (slot > 2) return false;
                int level = slot == 1 ? f.Forge.Level : f.Forge.StepLevel;
                if (level >= Math.Min(3,RankCap(room)) || f.Gold < Tuition(level)) return false;
                f.Gold -= Tuition(level); f.Trained = true;
                if (slot == 1) f.Forge.Level++; else f.Forge.StepLevel++;
                return true;
            }
            var id = f.Slots[slot]; int rank = f.Rank(id);
            if (id == Skill.None || rank >= RankCap(room) || f.Gold < Tuition(rank)) return false;
            f.Gold -= Tuition(rank); f.Levels[(int)id]++; f.Trained = true; return true;
        }
        bool Grant(Fighter f, Blessing b)
        {
            if (!Available(f, b)) return false;
            int level = ++f.Boons[(int)b];
            CombatAttributes.ApplyBlessing(f, b, level);
            return true;
        }
    }
}
