using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        // Presets use normal slot rows. Changing the sample tier only edits the
        // wave row, never the gesture rank, movement, element or saved loadout.
        readonly (string label,DojoSlot[] slots)[][] wavePages =
        {
            new[]
            {
                ("闪避＋逆横斩  ·  双弧夹击", One(new DojoSlot("FR",6).Add("thunder"))),
                ("跳跃＋下劈  ·  三路地裂", One(new DojoSlot("JD",6).Add("fire"))),
                ("蓄力 → 上挑  ·  双线合拢", Draw("charge","rise")),
                ("闪避＋横斩  ·  侧推", One(new DojoSlot("FH",3))),
                ("跳跃＋横斩  ·  斜落", One(new DojoSlot("JH",3))),
                ("闪避＋突刺  ·  追身", One(new DojoSlot("FP",6)))
            },
            new[]
            {
                ("横斩  ·  定宽双弧", One(new DojoSlot("slash",6))),
                ("逆横斩  ·  交叉两翼", One(new DojoSlot("reverse",6))),
                ("上挑  ·  竖弧", One(new DojoSlot("rise",3))),
                ("下劈  ·  末刀地环", One(new DojoSlot("cleave",6))),
                ("突刺  ·  五刺贯线", One(new DojoSlot("thrust",3))),
                ("突刺  ·  御剑留痕", One(new DojoSlot("thrust",6)))
            },
            new[]
            {
                ("横斩＋下劈  ·  斜落", One(new DojoSlot("slash").Add("cleave"))),
                ("逆横斩＋下劈  ·  外展", One(new DojoSlot("reverse").Add("cleave"))),
                ("横斩＋上挑  ·  翻立", One(new DojoSlot("slash").Add("rise"))),
                ("逆横斩＋突刺  ·  折刃", One(new DojoSlot("reverse").Add("thrust",3))),
                ("突刺＋下劈  ·  横裂", One(new DojoSlot("thrust").Add("cleave",6))),
                ("跳跃＋突刺  ·  贴地飞刃", One(new DojoSlot("JP",3)))
            },
            new[]
            {
                ("蓄力 → 逆横斩  ·  刃墙", Draw("charge","reverse")),
                ("闪避蓄力 → 逆横斩  ·  回切", Draw("FC","reverse")),
                ("跳跃蓄力 → 上挑  ·  竖扇", Draw("JC","rise")),
                ("蓄力 → 上挑  ·  夹道", Draw("charge","rise")),
                ("闪避蓄力 → 上挑  ·  竖弧", Draw("FC","rise")),
                ("跳跃蓄力 → 逆横斩  ·  平推", Draw("JC","reverse"))
            }
        };

        static DojoSlot[] One(DojoSlot slot) => new[] { slot };
        static DojoSlot[] Draw(string prep,string strike) => new[] { new DojoSlot(prep),new DojoSlot(strike,3) };

        int wavePage, sampleRank=3;
        internal static Rect WavePageRect(bool next) => new Rect(next?933:830,436,35,40);
        internal static Rect WaveRankRect(int i) => new Rect(974+i*40,436,37,40);
        static readonly int[] SampleRanks = { 1,3,6 };

        void WavePicker()
        {
            Button(WavePageRect(false),"<",false,true,18);
            Button(WavePageRect(true),">",false,true,18);
            Text(865,436,68,40,$"{wavePage+1} / {wavePages.Length+1}",16,Light,false,TextAnchor.MiddleCenter);
            if (wavePage==wavePages.Length)
                Text(972,436,118,40,"元素混搭",16,Sub,false,TextAnchor.MiddleCenter);
            else for(int i=0;i<SampleRanks.Length;++i)
                Button(WaveRankRect(i),"×"+SampleRanks[i],sampleRank==SampleRanks[i],true,16);
        }

        bool PickWave(System.Func<Rect,bool> click)
        {
            int pages=wavePages.Length+1;
            if (click(WavePageRect(false))) wavePage=(wavePage+pages-1)%pages;
            else if (click(WavePageRect(true))) wavePage=(wavePage+1)%pages;
            else
            {
                if (wavePage==wavePages.Length) return false;
                for(int i=0;i<SampleRanks.Length;++i)
                    if (click(WaveRankRect(i))) { sampleRank=SampleRanks[i]; return true; }
                return false;
            }
            return true;
        }
    }
}
