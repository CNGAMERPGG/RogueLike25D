using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        readonly Dictionary<string,Texture2D> glyphs=new();
        void Icon(string id,Rect r)
        {
            if(!glyphs.TryGetValue(id,out var tex))
            {
                tex=MakeIcon(id);
                glyphs.Add(id,tex);
            }
            GUI.DrawTexture(r,tex,ScaleMode.ScaleToFit,true);
        }

        static Texture2D MakeIcon(string id)
        {
            string[] rows=(id switch
            {
                "astral"=>".k.........k./.klk.....klk./.klpkkkkkplk./hyyllyyyllyyh/.klvlllllvlk./klllvlllvlllk/klkccklkccklk/kwlktlpltklwk/.kwwlppplwwk./..kkwwwwwkk../..tttycyttt../.ttktyyytktt./tt..kbbbk....",
                "cat"=>".k.........k./.kbk.....kbk./.kppkkkkkppk./.kbppbbbppbk./.kbbbbbbbbbk./kbbbbbbbbbbbk/kbbwgbbbgwbbk/kbbbybbbybbbk/.kbbbbpbbbbk./..kkbbbbkkk../..rrrRRrrr.../.rrkrrrrrkk../rr..kbbbk....",
                "post"=>"....kkkkk..../...khhhhhk.../...koxoxok.../...krrrrrk.../...khhhohk.../.kkkkkkkkkkk./khhkwrrrwkhhk/kkkkrwwwrkkkk/...krwrwrk.../...kwrrrwk.../....koxok..../...khhhhhk.../..kbbtttbbk..",
                "guard"=>".y..kkkkk..y./.oykhhyhhkyo./..yythhhtyy../...oyyyyy o.../.okkkgbgkkko./khhokyyyko hhk/kttokrrrkottk/.kbybtttbybk./..koyyyyyok../.whktttttkh../w..kbkkkbk.../..koo...ook..".Replace(" ",""),
                "fire"=>"......r..../.....rr..../....rro..../...roor..r./.r.rooyr.rr/.rrooyyoror/rooyyyyoorr/rooywwyyoor/rroywwyyorr/.rroyyyorr./..rrrrrrr..",
                "frost"=>".....w...../....wcc..../.w..wct..w./.cc.wct.wc./.wctwctwct./.wccwcccct./..wctwcct../...ctwct.../....twt..../....ctt..../...ccttt...",
                "thunder"=>".....yyyyy./....yyyyy../...ywwyy.../..ywwyy..../.ywwyyyyyy./yyyyyyyyy../....oyyy.../...oyyy..../...oyy...../..oy......./.o.........",
                "wind"=>"...ttttt.../.ttggggtt../.tgggttggt./tggt...tggt/tgt..gggtgt/gg..g..gtgt/g..tg.ggtgt/...ttggttgg/.....ttggt./....gggtt../..ggttt....",
                _=>".rrr..rrr./rRRrrrrrrr/rRrrrrrrrr/rrrrrrrrrr/.rrrrrrrr./..rrrrrr../...rrrr.../....rr...."
            }).Split('/');
            int h=rows.Length,w=0;
            foreach(var row in rows) w=Mathf.Max(row.Length,w);
            var result=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<rows[y].Length;x++)
            {
                char code=rows[y][x];
                if(code=='.')continue;
                pixels[(h-1-y)*w+x]=id=="lost"?Faint:code switch
                {
                    'v'=>C(0x544974),'l'=>C(0x9996bc),'k'=>C(0x030916),'b'=>C(0x293653),'p'=>C(0xdd8c74),'r'=>C(0xe3403a),
                    'R'=>C(0xffafa0),'o'=>C(0xee852c),'y'=>C(0xffdf68),'c'=>C(0x68cbff),
                    't'=>C(0x188290),'g'=>C(0x93f4a4),'h'=>C(0xf3be65),'x'=>C(0x9c5123),_=>Light
                };
            }
            result.SetPixels32(pixels);result.Apply(false,true);return result;
        }
    }
}
