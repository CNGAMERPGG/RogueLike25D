using System;
using RogueLike25D.Moonwell;
using UnityEngine;

namespace RogueLike25D.GAS
{
    internal sealed partial class MoonwellView
    {
        static readonly string[] smithLabels = { "武器升品", "右键精工", "空格精工" };
        static readonly string[] rewardBars = { "左键", "右键", "空格", "武器词条" };
        internal int loomTargetBar;
        ForgeBuild previewSource;
        ForgeBuild[] gearPreview;
        ForgeBuild[][] slotPreview;
        int previewIndex;

        Color RankInk(int grade) => SlotColor(grade);

        // Category answers what the choice does. Only the frame, title and socket
        // preview use rarity colours. The badge has its own silhouette and palette.
        static bool UnlocksSkill(LoomPerk perk) =>
            (int)perk >= (int)LoomPerk.Blades && (int)perk <= (int)LoomPerk.Loop;

        static (string name, WeaveMove icon, Color tint) RewardBadge(LoomDeal deal)
        {
            if (deal.IsWeapon) return ("装备", WeaveMove.Weapon, new Color(1f, .66f, .32f));
            var p = deal.Perk;
            if (deal.NeedsChoice || p == LoomPerk.Gild || p == LoomPerk.Temper)
                return ("编织", WeaveMove.Blades, new Color(1f, .52f, .75f));
            if (UnlocksSkill(p))
                return ("技能", WeaveMove.Storm, new Color(.38f, .86f, 1f));
            return ("被动", WeaveMove.Native, new Color(.43f, 1f, .72f));
        }

        internal static string RewardCategory(LoomDeal deal) => RewardBadge(deal).name;

        string RewardBand(LoomDeal deal, ForgeBuild build, ForgeBuild gear, float left, float top)
        {
            var badge = RewardBadge(deal);
            string detail, action;
            var perk = deal.Perk;
            if (deal.IsWeapon)
            {
                detail = gear.Card(0).Tag;
                action = "查看装备与拆解";
            }
            else if (deal.NeedsChoice)
            {
                detail = "指定格位";
                action = "选择编织格";
            }
            else if (perk == LoomPerk.Gild || perk == LoomPerk.Temper)
            {
                detail = perk == LoomPerk.Gild ? "限下一关" : "全部初阶格";
                action = "强化编织格";
            }
            else if (UnlocksSkill(perk))
            {
                string part = (int)perk <= (int)LoomPerk.Nova ? "动作" :
                    (int)perk <= (int)LoomPerk.Pierce ? "修饰" : "衔接";
                detail = part + "  ·  需编织";
                action = "解锁" + part;
            }
            else
            {
                int rank = build.Loom.Rank(perk);
                detail = perk == LoomPerk.Reverse ? "改变出招顺序" :
                    perk == LoomPerk.Signal || perk == LoomPerk.Call || perk == LoomPerk.Auto ? "自动化组件" :
                    LoomCards.MaxRank(perk) > 1 ? $"层数  {rank} → {rank + 1}" : "本局生效";
                action = rank > 0 ? "强化被动" : "获得被动";
            }
            if (!layoutOnly)
            {
                Box(left + 3, top, 362, 40, ink);
                Box(left + 3, top, 128, 40, Fade(badge.tint, .19f));
                Box(left + 3, top, 5, 40, badge.tint);
                Emblem(badge.icon, left + 22, top + 6, 3, badge.tint);
                Text(badge.name, left + 55, top, 65, 40, 21, badge.tint);
                Text(detail, left + 137, top, 222, 40, 17, ivory);
            }
            return action;
        }

        // All variants are carried by the server offer. Preview only copies of
        // the current frame, once per hand, never by advancing the combat RNG.
        void PrepareRewards(ForgeBuild b)
        {
            if (previewSource != b)
            {
                previewSource = b;
                gearPreview = new ForgeBuild[b.Deals.Length];
                for (int i = 0; i < b.Deals.Length; i++)
                {
                    var deal = new LoomDeal(b.Deals[i]);
                    if (!deal.IsWeapon) continue;
                    var gear = b.Copy();
                    gear.Loom.Equip(gear, deal.Weapon, deal.Grade, deal.Variant);
                    gearPreview[i] = gear;
                }
                previewIndex = -1;
            }
            if (replacing == previewIndex) return;
            previewIndex = replacing;
            if (replacing < 0 || gearPreview[replacing] != null) return;
            var perk = new LoomDeal(b.Deals[replacing]).Perk;
            slotPreview = new ForgeBuild[4][];
            loomTargetBar = -1;
            for (int bar = 0; bar < 4; ++bar)
            {
                slotPreview[bar] = new ForgeBuild[b.Loom.Size(bar)];
                for (int i = 0; i < slotPreview[bar].Length; ++i)
                {
                    var clone = b.Copy();
                    if (!clone.Loom.Take(clone, perk, bar * 100 + i)) continue;
                    slotPreview[bar][i] = clone;
                    if (loomTargetBar < 0) loomTargetBar = bar;
                }
            }
            loomTargetBar = Math.Max(0, loomTargetBar);
        }

        void RankLine(WeaveLoom loom, int bar, float center, float y, float width)
        {
            int count = loom.Size(bar);
            if (count == 0) return;
            float stride = Mathf.Min(33, width / count);
            float first = center - stride * count * .5f;
            for (int i = 0; i < count; i++)
            {
                int grade = loom.Grade(bar, i);
                float x = first + i * stride;
                Box(x + 2, y, stride - 4, 21, RankInk(grade));
            }
        }
        void LoomChoice(float x, float y, ForgeBuild b)
        {
            PrepareRewards(b);
            Text("月 泉 祭 坛    /    第 " + State.Room + " 关", x - 506, y - 344, 1012, 55, 29, ivory);
            Text(b.Card(0).Name +
                (b.Loom.Reverse ? "     逆序  ←" : "     正序  →"), x - 472, y - 288, 944, 36, 19, RankInk(b.Loom.WeaponGrade));
            RankLine(b.Loom, 0, x, y - 241, 415);
            for (int j = 0; j < b.Deals.Length; j++)
            {
                int index = j;
                var deal = new LoomDeal(b.Deals[j]);
                var gear = gearPreview[j];
                var tone = RankInk(deal.Grade);
                float left = x - 576 + j * 392;
                Panel(left, y - 195, 368, 292, replacing == j ? ivory : tone);
                string choose = RewardBand(deal, b, gear, left, y - 192);
                Text(deal.IsWeapon ? gear.Card(0).Name : LoomCards.Title(deal.Perk),
                    left + 14, y - 146, 340, 44, 26, tone);
                if (deal.IsWeapon)
                {
                    RankLine(gear.Loom, 0, left + 184, y - 94, 320);
                    Text(gear.Card(0).Text, left + 22, y - 70, 324, 97, 17, ivory);
                }
                else Text(LoomCards.Description(deal.Perk), left + 24, y - 100, 320, 118, 19, ivory);
                Button(padMode ? choose : "[ " + (j + 1) + " ]    " + choose, left + 23, y + 28, 322, 49,
                    () => menu.Pick(index), replacing == index, 18);
            }
            if (replacing >= 0)
            {
                var chosen = new LoomDeal(b.Deals[replacing]);
                if (chosen.IsWeapon) GearOptions(b, chosen, x, y);
                else TargetOptions(x, y);
                Button(padMode ? "返回    B" : "返回    Esc", x - 114, y + 282, 228, 50, () => replacing = -1, false, 18);
            }
            else
            {
                string hint = "技能需在下一关按 B 编织    /    装备可换装或拆解    /    被动无需装配";
                if (b.Loom.IsJourney)
                {
                    switch (State.Room)
                    {
                        case 1: hint = "按 B 可更换三段连击或打开词条商店。精工能提高一格的品质。"; break;
                        case 2: hint = "下一关词条商店上新，右键和闪避的首格、末格可装入更高品质的招式。"; break;
                        case 3: hint = "下一关开放剑气、钩刃、附雷和寒霜。换装或熔炼可激活武器特性。"; break;
                        case 4: hint = "右键可改为蓄力攻击，按满 1 秒再松开，后招可高一阶。"; break;
                        case 5: hint = "下一关开放旋风斩、冰环与震地，按 B 编入连击。"; break;
                        case 7: hint = "下一关开放三重与回响，右键和空格的末格自动提升。"; break;
                        case 20: if (b.Loom.Reverse) hint = "双刀末尾三格连续起手，按 B 放入高阶动作，留意每招的战意消耗。"; break;
                    }
                }
                foreach (int id in b.Deals)
                    if (id == (int)LoomPerk.Reverse) hint = "逆序会先打末段。战意不够时，昂贵的起手会退回普攻。";
                if (padMode) hint = hint.Replace("按 B", "按 Y").Replace("右键", "LT");
                Text(hint, x - 575, y + 133, 1150, 50, 19, gold);
                Text(BladeSession.SkillRoom(State.Room) ? (State.Room % 3 == 0 ? "选择后前往集市" : "选择后进入下一关") :
                    "选择后还可疗伤或领取金币", x - 458, y + 187, 916, 37, 17, muted);
                Button("跳过    X", x - 128, y + 247, 256, 51, menu.Skip, false, 18);
            }
        }
        void GearOptions(ForgeBuild b, LoomDeal deal, float x, float y)
        {
            var gear = gearPreview[replacing];
            bool canSmelt = LoomDeal.CanSmelt(b, State.Room);
            var salvage = deal.Salvage(b);
            bool learned = !LoomCards.CanTake(b, salvage);
            string reward = learned ? LoomDeal.ScrapGold + " 金" : LoomCards.Title(salvage);
            string hint = "换装后会适配新格位，请按 B 检查连击。    " + Info(gear.Card(0), 0);
            if (padMode) hint = hint.Replace("按 B", "按 Y");
            Button((padMode ? "换上 " : "[ 1 ]  换上 ") + gear.Card(0).Name, x - 543, y + 132, 348, 59, () => menu.Pick(replacing, 0), false, 19);
            if (Button((padMode ? "拆出 " : "[ 2 ]  拆出 ") + reward, x - 174, y + 132, 348, 59, () => menu.Pick(replacing, 1), false, 19))
                hint = learned ? "可拆解的组件都已满级，折成金币。" : LoomCards.Description(salvage);
            if (Button(canSmelt ? (padMode ? "熔炼 · 升级当前武器" : "[ 3 ]  熔炼 · 升级当前武器") : "当前武器已达阶段上限",
                x + 195, y + 132, 348, 59, canSmelt ? (Action)(() => menu.Pick(replacing, 2)) : null, false, 19))
                hint = b.Loom.IsStarter ? "熔炼为 " + ForgeCatalog.Get(0, b.Weapon).Name + "，激活武器特性并强化格位。" :
                    "保留 " + b.Card(0).Name + " 和已强化的格位，再提升一阶。";
            Text(hint, x - 551, y + 200, 1102, 61, 18, mint);
        }
        void TargetOptions(float x, float y)
        {
            for (int i = 0; i < 4; i++)
            {
                int row = i;
                bool enabled = Array.Exists(slotPreview[i], item => item != null);
                Button(padMode && i < 3 ? bindings[i] : rewardBars[i], x - 328 + 166 * i, y + 111, 158, 38,
                    enabled ? (Action)(() => loomTargetBar = row) : null, loomTargetBar == i, 17);
            }
            var options = slotPreview[loomTargetBar];
            ForgeBuild preview = null;
            for (int i = 0; i < options.Length; ++i)
            {
                int dest = loomTargetBar * 100 + i;
                float left = x - 43 * options.Length + 86 * i;
                int grade = Self.Forge.Loom.Grade(loomTargetBar, i);
                if (Button((i + 1).ToString(), left, y + 165, 80, 47,
                    options[i] == null ? null : (Action)(() => menu.Pick(replacing, dest)), false, 17))
                    preview = options[i];
                Box(left + 4, y + 165, 72, 4, RankInk(grade));
            }
            if (preview == null) Text(padMode ? "选择格位    /    方向键预览，A 确认" : "选择格位    /    悬停预览，点击确认", x - 417, y + 220, 834, 45, 17, muted);
            else RankLine(preview.Loom, loomTargetBar, x, y + 234, 420);
        }

        int perkPage;
        void AcquiredPerks(ForgeBuild build, float x, float y)
        {
            var loom = build.Loom;
            const int perPage = 12;
            var list = Array.FindAll((LoomPerk[])Enum.GetValues(typeof(LoomPerk)), loom.Has);
            int pages = Math.Max(1, (list.Length + perPage - 1) / perPage);
            perkPage = Math.Min(perkPage, pages - 1);
            Text("本局强化   " + list.Length + "   /   " + build.Card(0).Name + (loom.Reverse ? "  ·  逆序" : "  ·  正序"),
                x + 38, y + 326, 638, 40, 19, RankInk(loom.WeaponGrade), true);
            if (pages > 1)
            {
                Button("‹", x + 807, y + 325, 53, 38, () => perkPage = (perkPage + pages - 1) % pages);
                Text((perkPage + 1) + " / " + pages, x + 865, y + 325, 105, 38, 18, ivory);
                Button("›", x + 976, y + 325, 53, 38, () => perkPage = (perkPage + 1) % pages);
            }
            string detail = list.Length == 0 ? "每关在祭坛选择新组件、提升品质或获得武器。" : padMode ? "方向键查看效果，按 Y 编织。" : "悬停查看效果。已获得的动作、修饰或衔接按 B 装配。";
            for (int i = 0; i < perPage && perkPage * perPage + i < list.Length; ++i)
            {
                var perk = list[perkPage * perPage + i];
                float left = x + 38 + (i % 4) * 251, top = y + 377 + (i / 4) * 47;
                var label = LoomCards.Title(perk);
                if (loom.Rank(perk) > 1) label += " × " + loom.Rank(perk);
                PadTarget(new Rect(left, top, 243, 40));
                bool hot = new Rect(left, top, 243, 40).Contains(pointer);
                if (hot) detail = LoomCards.Description(perk);
                Box(left, top, 243, 40, hot ? teal : ink);
                Text(label, left, top, 243, 40, 17, RankInk(LoomCards.Grade(perk)));
            }
            Text(detail, x + 38, y + 519, 1000, 75, 18, ivory, true);
        }

        void ForgeSmith(float x, float y)
        {
            var b = Self.Forge;
            Text("锻造    /    每次集市限一次", x - 499, y + 54, 998, 44, 20, ivory);
            for (int i = 1; i <= 3; i++)
            {
                int slot = i;
                int price = LoomDeal.SmithCost(b, slot);
                int target = slot == 1 ? -1 : LoomDeal.PolishSlot(b, slot - 1);
                bool available = slot == 1 ? LoomDeal.CanSmelt(b, State.Room) : target >= 0;
                string text = slot == 1 ? b.Card(0).Name : "第 " + (target + 1) + " 格";
                float left = x - 484 + (i - 1) * 325;
                int current = slot == 1 ? b.Loom.WeaponGrade : b.Loom.Grade(slot - 1, target);
                if (slot == 1 && b.Loom.IsStarter && available) text = "激活 " + ForgeCatalog.Get(0, b.Weapon).Name;
                Text((padMode && i > 1 ? bindings[i - 1] + " 精工" : smithLabels[i - 1]) + "    " + (available ? text : ""), left, y + 101, 315, 38, 18,
                    available ? RankInk(current + 1) : muted);
                string action = Self.Trained ? "已锻造" : available ? "提升一级    " + price + " 金" : "已达阶段上限";
                Button(action, left, y + 151, 315, 48, !Self.Trained && available && Self.Gold >= price
                    ? (Action)(() => menu.Pick(slot + 2)) : null, false, 18);
            }
        }
    }
}
