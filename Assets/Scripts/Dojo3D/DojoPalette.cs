using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        // Labels, help and trial builds live together. The actual equipped rows
        // still belong to each DojoSlot, independently of the active palette.
        readonly struct Card
        {
            public readonly string id, name, caption, help;
            public Card(string id, string name, string caption = "", string help = "")
            {
                this.id = id;
                this.name = name;
                this.caption = caption;
                this.help = help;
            }
        }

        static readonly string[] Groups = { "基础动作", "动作修饰", "元素属性" };
        static readonly Card[][] Cards =
        {
            new[]
            {
                new Card("slash","横斩"), new Card("reverse","逆横斩"), new Card("rise","上挑"),
                new Card("cleave","下劈"), new Card("thrust","突刺"), new Card("charge","蓄力"),
                new Card("guard","格挡"), new Card("jump","跳跃"), new Card("dash","闪避")
            },
            new[]
            {
                new Card("wave","剑气","随招式变化","横斩飞弧、突刺直射、下劈震地，剑气继承同格元素。"),
                new Card("expand","扩大","剑气与元素范围","每份扩大 15% 剑气或元素范围，刀身长度不变。"),
                new Card("poise","强韧","抵抗僵直","任意动作期间，每份抵抗一次受击僵直。按 F 模拟受击。"),
                new Card("pull","吸附","牵引目标","把附近目标拉向攻击落点，按 R 可复位。"),
                new Card("delay","延迟","延后增伤","短暂延迟后在原位置结算，提升本次伤害。"),
                new Card("sunder","破甲","后续增伤","击中后削弱目标防御，让后续攻击造成更多伤害。"),
                new Card("multi","多重","追加打击","每份追加一次较弱的打击，追加段不触发剑气和元素。")
            },
            new[]
            {
                new Card("thunder","雷电","追加电击 · 短暂麻痹","配寒霜出碎冰，配火焰出超载，配飓风出雷暴。"),
                new Card("frost","寒霜","减速 · 重复命中冻结","配雷电出碎冰，配火焰出蒸爆，配飓风出冰刃风暴。"),
                new Card("fire","火焰","持续灼烧","配雷电出超载，配寒霜出蒸爆，配飓风出火龙卷。"),
                new Card("wind","飓风","推开目标","配雷电出雷暴，配寒霜出冰刃风暴，配火焰出火龙卷。")
            }
        };

        static Card Lookup(string id)
        {
            foreach (var group in Cards)
                foreach (var card in group)
                    if (card.id == id) return card;
            return new Card(id,"待配动作");
        }

        static readonly string[] RecipeGroups = { "基础连段", "剑气试招", "元素反应" };
        static readonly DojoSlot[][] BasicRecipes =
        {
            new[] { new DojoSlot("slash"), new DojoSlot("reverse"), new DojoSlot("rise",3), new DojoSlot("cleave",3) },
            new[] { new DojoSlot("slash"), new DojoSlot("charge",3), new DojoSlot("reverse",6) },
            new[] { new DojoSlot("charge",3), new DojoSlot("rise",6), new DojoSlot("cleave",6) },
            new[] { new DojoSlot("thrust",6), new DojoSlot("slash",3) },
            new[] { new DojoSlot("FC",3), new DojoSlot("reverse",3) },
            new[] { new DojoSlot("JU"), new DojoSlot("cleave",3) }
        };
        static readonly DojoSlot[][] WaveRecipes =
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
        static readonly DojoSlot[][] ReactionRecipes =
        {
            Pair("thunder","frost"), Pair("thunder","fire"), Pair("frost","fire"),
            Pair("thunder","wind"), Pair("frost","wind"), Pair("fire","wind")
        };
        static DojoSlot[] Pair(string a,string b) => new[] { new DojoSlot("slash").Add("wave").Add(a).Add(b) };
        int group, recipeGroup;
        internal int Group
        {
            get => group;
            set => group = Mathf.Clamp(value,0,Cards.Length-1);
        }
        DojoSlot[][] ActiveRecipes => recipeGroup == 0 ? BasicRecipes : recipeGroup == 1 ? WaveRecipes : ReactionRecipes;

        static string Name(string id) => Lookup(id).name;
        static string Part(string id, int rank) => Name(id) + " ×" + rank;
        static string Part(DojoRow row) => Part(row.id, row.rank);

        static bool Enabled(DojoSlot s,string id)
        {
            if (!s.Playable) return false;
            if (DojoSlot.Basic(id)) return s.First==id || s.Second==id;
            if (id=="poise") return true;
            if (!s.HasStrike) return false;
            if (id!="expand") return true;
            for (int i=0; i<s.RowCount; i++)
            {
                string tag=s.Row(i).id;
                if (tag=="wave" || DojoSlot.Element(tag)) return true;
            }
            return false;
        }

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
                    if (!DojoSlot.Modifier(id) || !Enabled(s,id)) continue;
                    if (mods++==0 || id=="wave") mod=id;
                }
                if (mods>0)
                {
                    if (detail.Length==0 || detail.Length<=2 && mod=="wave")
                    {
                        detail=detail.Length==0 ? Name(mod) : detail+"剑气";
                        mods--;
                    }
                    if (mods>0) detail+="+"+mods;
                }
                if (s.Fused)
                {
                    if (detail.Length==0) detail=Part(s.Second,s.rank);
                    else main=Name(s.First)+s.FirstRank+"+"+Name(s.Second)+s.rank;
                }
                labels[tab,i]=(s,main,detail);
            }
            var cached=labels[tab,i];
            bool split=cached.detail.Length>0;
            Text(x+1,y,87,split?22:43,cached.main,15,s.Playable?Light:Sub,false,TextAnchor.MiddleCenter);
            if (split) Text(x+1,y+21,87,22,cached.detail,15,Sub,false,TextAnchor.MiddleCenter);
        }

        public static string Summary(DojoSlot s)
        {
            if (!s.Playable) return "暂存，补入动作后生效";
            string text=Part(s.First,s.FirstRank)+(s.Fused?"＋"+Part(s.Second,s.rank):"");
            string elements=ElementSummary(s);
            return elements.Length>0 ? text+" · "+elements : text;
        }

        string RowHelp(DojoSlot s,string id)
        {
            if (!s.Playable) return "暂存格，加入基础动作后才会出招";
            if (!Enabled(s,id))
            {
                if (DojoSlot.Basic(id)) return "备选动作，拖到同格上方可改变优先顺序";
                if (!s.HasStrike) return Name(id)+" 需与攻击动作同格";
                return "扩大需与剑气或元素同格";
            }
            return Lookup(id).help;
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
            if (group!=0)
                for (int i=0; i<Cards[group].Length; i++)
                    if (ActionRect(i,group).Contains(pointer)) return Cards[group][i].help;
            return "";
        }

        internal static Rect GroupRect(int i) => new Rect(38+134*i,436,125,40);
        internal static Rect ActionRect(int index,int group=0)
        {
            float step=1053f/Cards[group].Length;
            return new Rect(38+step*index,487,step-9,66);
        }
        internal static Rect RecipeRect(int i) => new Rect(38+351*(i%3),485+54*(i/3),342,46);

        void Palette(List<DojoSlot> bar,int count)
        {
            Frame(new Rect(20,427,1080,179),Rim,Ink);
            for (int i=0; i<Groups.Length; i++)
                Button(GroupRect(i),recipes ? RecipeGroups[i] : Groups[i],i==(recipes?recipeGroup:group),true,18);
            if (recipes)
            {
                string message=recipeGroup==2 ? "横斩＋剑气＋双元素    /    点选替换当前按键，可撤销" : "点选整套替换当前按键，可撤销";
                Text(450,434,627,45,message,17,Sub,false,TextAnchor.MiddleRight);
                var list=ActiveRecipes;
                for (int i=0; i<list.Length; i++)
                {
                    var s=list[i][0];
                    string title=recipeGroup==0 ? string.Join(" → ",Array.ConvertAll(list[i],Summary))
                        : recipeGroup==1 ? WaveTitles[i] : ElementSummary(s)+"    "+Name(s.Row(2).id)+"＋"+Name(s.Row(3).id);
                    Button(RecipeRect(i),title,false,true,recipeGroup==0?15:18);
                }
                return;
            }
            string help=PaletteHelp(bar);
            if (help.Length==0) help=group switch
            {
                0=>"同格融合    /    分格连段    /    右键点一行减少一份",
                1=>"与攻击同格    /    强韧适用所有动作    /    鼠标悬停看说明",
                _=>"拖入攻击格，按元素顺序两两反应，拖动行可改顺序"
            };
            Text(450,434,627,45,help,17,Sub,false,TextAnchor.MiddleRight);
            for (int i=0; i<Cards[group].Length; i++)
            {
                var card=Cards[group][i];
                Rect rect=ActionRect(i,group);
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
            string note=group switch
            {
                0=>"同名最多 ×6    ·    同格叠加跳高或闪避距离，分格连续释放",
                1=>"同名最多 ×6    ·    标「备」的行暂不生效，悬停查看原因",
                _=>"单元素命中留印 3 秒，再用另一种命中也能触发反应"
            };
            Text(357,560,722,36,note,16,Sub,false,TextAnchor.MiddleRight);
        }
    }
}
