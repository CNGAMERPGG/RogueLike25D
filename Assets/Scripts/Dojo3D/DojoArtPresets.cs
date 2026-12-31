using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        internal readonly struct ArtSample
        {
            public readonly string label;
            public readonly DojoSlot[] bar;
            public readonly DojoArt art;
            public readonly bool fusion;
            public ArtSample(string label,DojoArt art,string element,DojoSlot slot,bool wave=false,string prep=null)
            {
                this.art=art;
                fusion=wave;
                this.label=label;
                var strike=slot.Add(element,2);
                if(wave) strike=strike.Add("wave",3);
                bar=prep==null ? One(strike) : new[]{new DojoSlot(prep),strike};
            }
        }

        const int ArtGroup=7;
        int artPage;
        static readonly string[] inks={"火","冰","雷","风"};
        internal static Rect ArtTab(int i) => new Rect(831+i*64,436,59,40);
        internal static readonly ArtSample[][] samples=
        {
            new ArtSample[]
            {
                new("火 · 横斩",DojoArt.Ember,"fire",new DojoSlot("slash")),
                new("火 · 横斩＋下劈",DojoArt.Seam,"fire",new DojoSlot("slash").Add("cleave")),
                new("火 · 闪避＋横斩",DojoArt.Wake,"fire",new DojoSlot("FH",3)),
                new("火 · 蓄力 → 上挑",DojoArt.Wedge,"fire",new DojoSlot("rise",3),false,"charge"),
                new("剑气 · 滚动火弧",DojoArt.Ember,"fire",new DojoSlot("slash"),true),
                new("剑气 · 居合火楔",DojoArt.Wedge,"fire",new DojoSlot("rise",3),true,"charge")
            },
            new ArtSample[]
            {
                new("冰 · 上挑",DojoArt.Spire,"frost",new DojoSlot("rise")),
                new("冰 · 横斩＋上挑",DojoArt.Comb,"frost",new DojoSlot("slash").Add("rise",3)),
                new("冰 · 跳跃＋突刺",DojoArt.Fan,"frost",new DojoSlot("JP",3)),
                new("冰 · 闪避＋逆横斩",DojoArt.Shatter,"frost",new DojoSlot("FR",6)),
                new("剑气 · 地涌冰棱",DojoArt.Spire,"frost",new DojoSlot("rise"),true),
                new("剑气 · 双弧碎冰",DojoArt.Shatter,"frost",new DojoSlot("FR",6),true)
            },
            new ArtSample[]
            {
                new("雷 · 下劈",DojoArt.Bolt,"thunder",new DojoSlot("cleave",3)),
                new("雷 · 突刺",DojoArt.Wire,"thunder",new DojoSlot("thrust",3)),
                new("雷 · 蓄力 → 逆横斩",DojoArt.Flash,"thunder",new DojoSlot("reverse",3),false,"charge"),
                new("雷 · 跳跃＋下劈",DojoArt.Cross,"thunder",new DojoSlot("JD",6)),
                new("剑气 · 开口雷环",DojoArt.Bolt,"thunder",new DojoSlot("cleave",3),true),
                new("剑气 · 三叉雷裂",DojoArt.Cross,"thunder",new DojoSlot("JD",6),true)
            },
            new ArtSample[]
            {
                new("风 · 逆横斩",DojoArt.Curl,"wind",new DojoSlot("reverse")),
                new("风 · 逆横斩＋突刺",DojoArt.Hook,"wind",new DojoSlot("reverse").Add("thrust",3)),
                new("风 · 跳跃＋上挑",DojoArt.Vortex,"wind",new DojoSlot("JU",3)),
                new("风 · 闪避＋突刺",DojoArt.Tunnel,"wind",new DojoSlot("FP",3)),
                new("剑气 · 双翼风剪",DojoArt.Curl,"wind",new DojoSlot("reverse"),true),
                new("剑气 · 纵向风道",DojoArt.Tunnel,"wind",new DojoSlot("FP",3),true)
            }
        };

        void ArtPicker()
        {
            for(int i=0;i<inks.Length;i++) Button(ArtTab(i),inks[i],artPage==i,true,17);
            var row=samples[artPage];
            for(int i=0;i<row.Length;i++) Button(RecipeRect(i),row[i].label,false,true,17);
        }
    }
}
