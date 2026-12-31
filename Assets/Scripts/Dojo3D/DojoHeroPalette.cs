using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        internal Action SwitchHero {get; set;}
        bool mage;
        internal bool Mage
        {
            get => mage;
            set
            {
                if (mage==value) return;
                mage=value;
                // Keep the current screen open, but never apply an old undo entry
                // or a pending drag to the other hero's bars.
                StopGesture();
                history.Clear();
                Array.Clear(firstRows,0,Slots);
                Array.Clear(pages,0,Slots);
                Array.Clear(labels,0,labels.Length);
                recipes=false;
                side=group=mobileRow=recipeGroup=0;
                cursor=-1;
                notice=TouchFeedback=null;
                feedbackUntil=0;
            }
        }

        internal static Rect HeroRect => new Rect(20,17,212,51);
        static Rect PhoneHeroRect => new Rect(399,18,237,63);
        static Rect TrainingHeroRect => new Rect(503,69,324,64);
        string HeroName => Mage ? "星轨术士" : "太刀剑士";
        string SwitchTitle => Mage ? "换人  ·  切换到太刀剑士" : "换人  ·  切换到星轨术士";
        string WeaveTitle => Mage ? "法术编织" : "武技编织";
        int InitialRecipe(DojoWeaponRules profile) => Mage ? 0 : KatanaPresets(profile) ? ArtGroup : 2;

        // Display names are role-specific. Never mutate the shared terms or
        // translate IDs in the authored rows and saved setups.
        static readonly Dictionary<string,DojoTerms.Card> Spells = new()
        {
            ["slash"]=Spell("slash","推射","向前发射直线飞弹"),
            ["reverse"]=Spell("reverse","横挥","横向挥杖，释放扇形弧波"),
            ["rise"]=Spell("rise","上托","从目标位置升起法柱"),
            ["cleave"]=Spell("cleave","下压","从上空砸向目标区域，造成范围伤害"),
            ["thrust"]=Spell("thrust","握爆","聚拢目标，引发内爆"),
            ["charge"]=Spell("charge","聚能","强化下一次攻击法术"),
            ["guard"]=Spell("guard","护盾","开启持续吸收伤害的魔法护盾"),
            ["jump"]=Spell("jump","飞行","同格叠加延长飞行，分格连按飞得更高，消耗更快"),
            ["dash"]=Spell("dash","跃迁","地面瞬移，飞行中改为空中冲刺"),
            ["expand"]=Spell("expand","扩大","法术与元素范围首份 +50%，满级 3 倍","法术范围"),
            ["pull"]=Spell("pull","吸附","命中或结束时牵引附近目标","牵引目标"),
            ["multi"]=Spell("multi","多重","每份额外施法一次，伤害降低并继承元素","追加施法")
        };
        static DojoTerms.Card Spell(string id,string name,string help,string caption=null) =>
            new DojoTerms.Card { id=id, name=name, help=help, caption=caption };
        static string TitleFor(string id,bool isMage) =>
            isMage && Spells.TryGetValue(id,out var card) ? card.name : DojoTerms.Lookup(id)?.name ?? "缺失词条";

        DojoTerms.Group[] spellGroups;
        DojoTerms.Group[] Groups => !Mage ? DojoTerms.Groups : spellGroups ??= new[]
        {
            new DojoTerms.Group
            {
                name="施法动作", help="分格连续施法    /    同格叠加强度    /    拖动词条更改顺序",
                note="同格只释放首个动作，标「备」的行暂不生效",
                cards=Array.ConvertAll(DojoTerms.Groups[0].cards,card=>Spells[card.id])
            },
            new DojoTerms.Group
            {
                name="法术修饰", help="选中攻击法术，再点击修饰词条",
                note="同名最多 ×6    ·    修饰与攻击法术放在同一格",
                cards=new[] { Spells["expand"], Spells["pull"], Spells["multi"] }
            },
            DojoTerms.Groups[2]
        };

        readonly DojoSlot[][] SpellRecipes =
        {
            new[] { new DojoSlot("slash"), new DojoSlot("reverse"), new DojoSlot("rise"), new DojoSlot("cleave"), new DojoSlot("thrust") },
            new[] { new DojoSlot("charge"), new DojoSlot("slash").Add("multi").Add("thunder") },
            new[] { new DojoSlot("rise").Add("pull").Add("frost"), new DojoSlot("cleave").Add("fire").Add("expand") },
            new[] { new DojoSlot("thrust").Add("wind"), new DojoSlot("reverse").Add("thunder") },
            new[] { new DojoSlot("jump",2), new DojoSlot("dash"), new DojoSlot("cleave") },
            new[] { new DojoSlot("jump"), new DojoSlot("jump"), new DojoSlot("slash") }
        };
        static readonly string[] SpellTitles =
        {
            "推射 → 横挥 → 上托 → 下压 → 握爆", "聚能 → 多重雷电推射", "吸附寒霜上托 → 扩大火焰下压",
            "飓风握爆 → 雷电横挥", "飞行 ×2 → 跃迁 → 下压", "飞行 → 飞行 → 推射"
        };
    }
}
