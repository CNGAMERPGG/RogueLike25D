using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        static readonly string[] RecipeGroups = { "基础连段", "剑气试招", "元素反应", "同格融合", "收刀居合", "位移攻击", "位移双攻", "元素招式" };
        readonly DojoSlot[][] BasicRecipes =
        {
            new[] { new DojoSlot("slash"), new DojoSlot("reverse"), new DojoSlot("rise",3), new DojoSlot("cleave",3) },
            new[] { new DojoSlot("slash"), new DojoSlot("charge",3), new DojoSlot("reverse",6) },
            new[] { new DojoSlot("charge",3), new DojoSlot("rise",6), new DojoSlot("cleave",6) },
            new[] { new DojoSlot("thrust",6), new DojoSlot("slash",3) },
            new[] { new DojoSlot("FC",3), new DojoSlot("reverse",3) },
            new[] { new DojoSlot("JU"), new DojoSlot("cleave",3) }
        };
        readonly DojoSlot[][] WaveRecipes =
        {
            new[] { new DojoSlot("slash").Add("wave").Add("thunder") },
            new[] { new DojoSlot("reverse").Add("wave").Add("frost") },
            new[] { new DojoSlot("cleave").Add("wave").Add("fire").Add("expand",2) },
            new[] { new DojoSlot("thrust").Add("wave").Add("wind") },
            new[] { new DojoSlot("slash").Add("wave").Add("sunder"), new DojoSlot("reverse").Add("multi",2) },
            new[] { new DojoSlot("rise").Add("pull",2), new DojoSlot("cleave",3).Add("wave").Add("poise").Add("delay") }
        };
        static readonly string[] WaveTitles =
        {
            "雷电剑气  ·  横斩", "寒霜剑气  ·  逆横斩", "火焰剑气  ·  下劈＋扩大",
            "飓风剑气  ·  突刺", "破甲剑气  →  多重逆横斩", "吸附上挑  →  强韧延迟下劈"
        };
        readonly DojoSlot[][] ReactionRecipes =
        {
            Pair("thunder","frost"), Pair("thunder","fire"), Pair("frost","fire"),
            Pair("thunder","wind"), Pair("frost","wind"), Pair("fire","wind")
        };
        readonly DojoSlot[][] FusionRecipes =
        {
            new[] { new DojoSlot("slash").Add("cleave"), new DojoSlot("charge"), new DojoSlot("reverse") },
            new[] { new DojoSlot("reverse",6).Add("cleave"), new DojoSlot("slash") },
            new[] { new DojoSlot("slash").Add("rise",3), new DojoSlot("cleave") },
            new[] { new DojoSlot("reverse").Add("thrust",3), new DojoSlot("slash") },
            new[] { new DojoSlot("thrust").Add("cleave",6), new DojoSlot("rise") },
            new[] { new DojoSlot("slash"), new DojoSlot("cleave") }
        };
        readonly DojoSlot[][] DrawRecipes =
        {
            new[] { new DojoSlot("charge"), new DojoSlot("reverse"), new DojoSlot("slash") },
            new[] { new DojoSlot("FC"), new DojoSlot("reverse",3), new DojoSlot("slash") },
            new[] { new DojoSlot("JC"), new DojoSlot("reverse"), new DojoSlot("cleave") },
            new[] { new DojoSlot("charge"), new DojoSlot("rise"), new DojoSlot("cleave") },
            new[] { new DojoSlot("FC"), new DojoSlot("rise",6), new DojoSlot("cleave") },
            new[] { new DojoSlot("JC"), new DojoSlot("rise",3), new DojoSlot("cleave") }
        };
        readonly DojoSlot[][] MobileRecipes =
        {
            new[] { new DojoSlot("FR",6), new DojoSlot("slash") },
            new[] { new DojoSlot("JD",6), new DojoSlot("rise") },
            new[] { new DojoSlot("FP",6), new DojoSlot("slash") },
            new[] { new DojoSlot("JR",6), new DojoSlot("slash") },
            new[] { new DojoSlot("FU",6), new DojoSlot("cleave") },
            new[] { new DojoSlot("JP",6), new DojoSlot("slash") }
        };
        readonly DojoSlot[][] MobilePairs =
        {
            new[] { new DojoSlot("FH",6).Add("cleave"), new DojoSlot("charge"), new DojoSlot("reverse") },
            new[] { new DojoSlot("FR",6).Add("cleave"), new DojoSlot("slash") },
            new[] { new DojoSlot("FP",3).Add("reverse"), new DojoSlot("slash") },
            new[] { new DojoSlot("JU",6).Add("slash"), new DojoSlot("cleave") },
            new[] { new DojoSlot("JD",6).Add("reverse"), new DojoSlot("slash") },
            new[] { new DojoSlot("JP",6).Add("cleave"), new DojoSlot("rise") }
        };
        static DojoSlot[] Pair(string a,string b) => new[] { new DojoSlot("slash").Add("wave").Add(a).Add(b) };
        int group, recipeGroup;
        internal int Group
        {
            get => group;
            set => group = Mathf.Clamp(value,0,Groups.Length-1);
        }
        static bool KatanaPresets(DojoWeaponRules profile) => profile.Id==DojoWeaponRules.Default.Id;
        int GroupCount(DojoWeaponRules profile) =>
            !recipes ? Groups.Length : Mage ? 1 : KatanaPresets(profile) ? RecipeGroups.Length : 3;
        DojoSlot[][] ActiveRecipes => Mage ? SpellRecipes : recipeGroup switch
        {
            1 => WaveRecipes, 2 => ReactionRecipes, 3 => FusionRecipes, 4 => DrawRecipes,
            5 => MobileRecipes, 6 => MobilePairs, _ => BasicRecipes
        };

        string Name(string id) => TitleFor(id,Mage);
        string Part(string id, int rank) => Name(id) + " ×" + rank;
        string Part(DojoRow row) => Part(row.id, row.rank);

        static string PairPart(DojoSlot s, string id)
        {
            for (int i=0;i<s.RowCount;i++)
                if (s.Row(i).id==id) return TitleFor(id,s.Profile.Wand)+" ×"+s.Row(i).rank;
            return TitleFor(id,s.Profile.Wand);
        }

        static bool Enabled(DojoSlot s,string id) => s.Plan.Enabled(id);

        static string ElementSummary(DojoSlot s)
        {
            var payload=DojoAffixes.Read(s).infusion;
            string first=DojoElements.Name(payload.At(0) | payload.At(1));
            if (payload.Count<=2) return first;
            return first+"＋"+DojoElements.Name(payload.At(2) | payload.At(3));
        }

        // Cache compact labels while a slot is unchanged. Drag/undo operations
        // replace rather than mutate slots, so the HUD updates on the next draw.
        readonly (DojoSlot slot,string main,string detail)[,] labels=new (DojoSlot,string,string)[4,Slots];
        void DrawBinding(int tab,int i,float x,float y,DojoSlot s)
        {
            if (labels[tab,i].slot!=s)
            {
                string main=s.Playable ? Part(s.First,s.FirstRank) : "暂存";
                string detail=ElementSummary(s);
                string mod=null;
                int mods=0;
                for (int r=0; r<s.RowCount; r++)
                {
                    string id=s.Row(r).id;
                    if (!DojoTerms.Modifier(id) || !Enabled(s,id)) continue;
                    if (mods++==0 || DojoTerms.EffectOf(id)==DojoEffect.Wave) mod=id;
                }
                if (mods>0)
                {
                    if (detail.Length==0 || detail.Length<=2 && DojoTerms.EffectOf(mod)==DojoEffect.Wave)
                    {
                        detail=detail.Length==0 ? Name(mod) : detail+Name(mod);
                        mods--;
                    }
                    if (mods>0) detail+="+"+mods;
                }
                if (s.Profile.Wand && s.HasStrike)
                {
                    main=CastName(s);
                    detail=s.Plan.WandCast.Tier+"阶"+(detail.Length==0?"":" "+detail);
                }
                else if (s.IsPair && s.Fused)
                {
                    main=Part(s.First,s.FirstRank);
                    detail=(PairPart(s,s.Plan.Pair.left)+"+"+PairPart(s,s.Plan.Pair.right)).Replace(" ×","");
                }
                else if (s.IsPair)
                {
                    // Both actions occupy the compact HUD. The editor still lists
                    // the individual modifier and element rows below them.
                    main=PairPart(s,s.Plan.Pair.left);
                    detail=PairPart(s,s.Plan.Pair.right);
                }
                else if (s.Fused)
                {
                    if (detail.Length==0) detail=Part(s.Second,s.rank);
                    else main=Name(s.First)+s.FirstRank+"+"+Name(s.Second)+s.rank;
                }
                labels[tab,i]=(s,main,detail);
            }
            var cached=labels[tab,i];
            bool split=cached.detail.Length>0;
            Text(x+1,y,87,split?22:43,cached.main,15,s.Playable?Light:Sub,false,TextAnchor.MiddleCenter);
            if (split) Text(x+1,y+21,87,22,cached.detail,s.IsPair && s.Fused ? 12 : 15,Sub,false,TextAnchor.MiddleCenter);
        }

        public static string Summary(DojoSlot s)
        {
            if (!s.Playable) return "暂存，补入动作后生效";
            string Part(string id,int rank) => TitleFor(id,s.Profile.Wand)+" ×"+rank;
            string text=s.Profile.Wand && s.HasStrike ? CastStage(s) :
                s.IsPair ? PairPart(s,s.Plan.Pair.left)+"＋"+PairPart(s,s.Plan.Pair.right)
                : Part(s.First,s.FirstRank)+(s.Fused?"＋"+Part(s.Second,s.rank):"");
            if(s.IsPair && s.Fused) text=Part(s.First,s.FirstRank)+"＋"+text;
            string elements=ElementSummary(s);
            return elements.Length>0 ? text+" · "+elements : text;
        }

        string RowHelp(DojoSlot s,string id)
        {
            if (!DojoTerms.Known(id)) return "缺失词条 " + id + "，已保留数量，恢复配置后生效";
            if (!s.Playable) return "暂存格，加入基础动作后才会出招";
            if (!Enabled(s,id))
            {
                if (DojoTerms.Basic(id)) return "备选动作，当前配方未使用";
                if (DojoTerms.EffectOf(id)==DojoEffect.RecipeOnly) return "尚未凑齐对应配方";
                if (s.HasStrike && DojoSlot.Element(id)) return "该武器只附着一种元素，本格以"+DojoElements.Name(s.Plan.Primary)+"为主";
                if (!s.HasStrike) return Name(id)+" 需与攻击动作同格";
                return "当前配方未使用这条词条";
            }
            if (Mage && Spells.TryGetValue(id,out var spell)) return spell.help;
            if (id=="expand")
            {
                var size=DojoAffixes.Read(s).infusion;
                return $"本格刀压 ×{size.BladeScale:0.##}   ·   剑气与元素 ×{size.Scale:0.##}   ·   位移距离不变";
            }
            if (id=="wave" && KatanaPresets(s.Profile)) return "随刀路出波  ·  ×3 预警后回程  ·  ×6 合拢  ·  每招对同一目标只命中一次";
            return DojoTerms.Lookup(id)?.help ?? "";
        }

        string PaletteHelp(List<DojoSlot> bar)
        {
            if (Held) return "";
            int over=SlotAt(pointer);
            if (over>=0 && over<bar.Count)
            {
                int row=RowAt(over,bar[over],pointer);
                if (row>=0) return RowHelp(bar[over],bar[over].Row(row).id);
            }
            if (Mage || group!=0)
                for (int i=0; i<Groups[group].cards.Length; i++)
                    if (CardRect(i).Contains(pointer)) return Groups[group].cards[i].help;
            return "";
        }

        internal static Rect GroupRect(int i) => new Rect(38+99*i,436,92,40);
        internal static Rect ActionRect(int index,int group=0) => CardBounds(index,DojoTerms.Groups[group].cards.Length);
        Rect CardRect(int index) => CardBounds(index,Groups[group].cards.Length);
        static Rect CardBounds(int index,int count)
        {
            float step=1053f/count;
            return new Rect(38+step*index,487,step-9,66);
        }
        internal static Rect RecipeRect(int i) => new Rect(38+351*(i%3),485+54*(i/3),342,46);

        void Palette(List<DojoSlot> bar,int count,DojoWeaponRules profile)
        {
            Frame(new Rect(20,427,1080,179),Rim,Ink);
            for (int i=0; i<GroupCount(profile); i++)
                Button(GroupRect(i),recipes ? Mage ? "法术预设" : RecipeGroups[i] : Groups[i].name,i==(recipes?recipeGroup:group),true,18);
            if (recipes)
            {
                if (recipeGroup==ArtGroup) { ArtPicker(); return; }
                bool waves=recipeGroup==1 && KatanaPresets(profile);
                if (waves) WavePicker();
                if (waves && wavePage<wavePages.Length)
                {
                    var row=wavePages[wavePage];
                    for (int i=0; i<row.Length; ++i) Button(RecipeRect(i),row[i].label,false,true,17);
                    return;
                }
                if (!waves) Text(830,434,254,45,Mage ? "替换本栏  ·  可撤销" : "＋ 同格   → 分格   可撤销",16,Sub,false,TextAnchor.MiddleRight);
                var list=ActiveRecipes;
                for (int i=0; i<list.Length; i++)
                {
                    var s=list[i][0];
                    string title=Mage ? SpellTitles[i] : recipeGroup>=3 ? string.Join(" → ",Array.ConvertAll(list[i],slot=>Summary(slot).Replace(" ×1","")))
                        : recipeGroup==0 ? string.Join(" → ",Array.ConvertAll(list[i],Summary))
                        : recipeGroup==1 ? WaveTitles[i] : ElementSummary(s)+"    "+Name(s.Row(2).id)+"＋"+Name(s.Row(3).id);
                    Button(RecipeRect(i),title,false,true,recipeGroup==0?15:recipeGroup>=3?16:18);
                }
                return;
            }
            string help=PaletteHelp(bar);
            if (help.Length==0) help=Groups[group].help;
            Text(450,434,627,45,help,17,Sub,false,TextAnchor.MiddleRight);
            for (int i=0; i<Groups[group].cards.Length; i++)
            {
                var card=Groups[group].cards[i];
                Rect rect=CardRect(i);
                bool active=i==action || (!Held && rect.Contains(pointer));
                Frame(rect,active ? Light : Rim,active ? Slate : Panel);
                Text(rect.x,rect.y+(group==0?0:3),rect.width,group==0?rect.height:33,card.name,21,Light,true,TextAnchor.MiddleCenter);
                if (group!=0) Text(rect.x+4,rect.y+34,rect.width-8,26,card.caption,15,Sub,false,TextAnchor.MiddleCenter);
            }
            Text(38,560,45,36,TargetName,16,Sub);
            Button(Fewer,"−",false,count>1);
            Text(120,561,77,34,count+" / "+TargetLimit,16,Light,false,TextAnchor.MiddleCenter);
            Button(More,"＋",false,count<TargetLimit);
            Button(Reset,Fighting ? "重置对练" : "复位木桩",false,true,15);
            Text(357,560,722,36,Groups[group].note,16,Sub,false,TextAnchor.MiddleRight);
        }
    }
}
