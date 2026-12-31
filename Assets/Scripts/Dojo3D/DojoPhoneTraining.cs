using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        static Rect SettingsClose=>new(952,69,76,64);
        static Rect ModeChoice(int n)=>new(255+398*n,150,370,162);
        static Rect CountButton(int n)=>new(620+244*n,330,155,67);
        static Rect SessionButton(int n)=>new(255+398*(n%2),419+105*(n/2),370,82);
        static Rect PauseItem(int i)=>new(416,201+i*108,448,86);
        internal PhoneCommand MobileBack()
        {
            StopGesture();
            if(adjust){adjust=false;return PhoneCommand.None;}
            if(Open && recipes){recipes=false;return PhoneCommand.None;}
            ShowTraining=false;
            return PhoneCommand.Back;
        }
        void PaintTraining(int count)
        {
            if(!ShowTraining)
            {
                Frame(new Rect(378,100,524,474),Rim,Panel);
                Txt(new Rect(396,116,488,70),"演武暂停",38,Light);
                Pad(PauseItem(0),"继续试招",true);
                Pad(PauseItem(1),"演武设置");
                Pad(PauseItem(2),"退出游戏");
                return;
            }
            Frame(new Rect(222,48,836,600),Rim,Panel);
            Txt(new Rect(244,64,253,72),adjust?"按键布局":"演武设置",40,Light);
            if (adjust) Txt(new Rect(743,65,176,71),"月泉台",31,Mint);
            else Pad(TrainingHeroRect,HeroName+"   /   换人",false,28);
            Pad(SettingsClose,"×",false,41);
            for(int i=0;i<2;i++)
            {
                var r=ModeChoice(i);
                bool active=adjust?layout==i:Fighting==(i==1);
                Frame(r,active?Mint:Faint,active?C(0x113637):Ink);
                if(adjust)
                {
                    var pos=r.center;
                    float mirror=i==0?1:-1;
                    Circle(pos+new Vector2(-80*mirror,-26),34,Faint);
                    Circle(pos+new Vector2(-80*mirror,-26),21,Mint);
                    for(int k=0;k<4;k++) Circle(pos+new Vector2((66+39*(k%2))*mirror,-48+40*(k/2)),14,Honey);
                }
                else Icon(i==0?"post":"guard",new Rect(r.center.x-54,r.y+4,108,108));
                Txt(new Rect(r.x,r.yMax-56,r.width,52),adjust?(i==0?"左手移动":"右手移动"):(i==0?"木桩":"月卫"),30,Light);
                if(active) Txt(new Rect(r.xMax-60,r.y,60,52),"✓",34,Mint);
                Pad(CountButton(i),i==0?"−":"＋",false,39,adjust || (i==0?count>1:count<TargetLimit));
            }
            Txt(new Rect(250,330,324,67),adjust?"技能键大小":"数量",31,Light);
            Txt(new Rect(775,330,89,67),adjust?Mathf.RoundToInt(buttonScale*100)+"%":count.ToString(),31,Light);
            if(adjust)
            {
                Pad(SessionButton(0),"恢复默认");
                Pad(SessionButton(1),"保存布局",true);
                Txt(new Rect(255,527,770,68),"移动摇杆与技能按键分居两侧",24,Sub);
            }
            else
            {
                Pad(SessionButton(0),"复位");Pad(SessionButton(1),"模拟受击");
                Pad(SessionButton(2),"按键布局");Pad(SessionButton(3),"返回试招",true);
            }
        }

        PhoneCommand SessionTap(int count)
        {
            if(!ShowTraining)
            {
                if(HitPhone(PauseItem(0)))return PhoneCommand.Close;
                if(HitPhone(PauseItem(1)))ShowTraining=true;
                else if(HitPhone(PauseItem(2)))return PhoneCommand.Exit;
                return PhoneCommand.None;
            }
            if(HitPhone(SettingsClose)) return MobileBack();
            if(!adjust && HitPhone(TrainingHeroRect)) { SwitchHero?.Invoke(); return PhoneCommand.None; }
            for(int i=0;i<2;i++)
            {
                if(HitPhone(ModeChoice(i)))
                {
                    if(adjust)layout=i;
                    else if(Fighting!=(i==1))return PhoneCommand.Mode;
                }
                if(HitPhone(CountButton(i)))
                {
                    if(adjust) buttonScale=Mathf.Clamp(buttonScale+(i==0?-.05f:.05f),.85f,1.15f);
                    else if(i==0 && count>1)return PhoneCommand.Less;
                    else if(i==1 && count<TargetLimit)return PhoneCommand.More;
                }
            }
            if(adjust)
            {
                if(HitPhone(SessionButton(0))){layout=0;buttonScale=1;}
                if(HitPhone(SessionButton(1)))
                {
                    if(!Application.isBatchMode)
                    {
                        PlayerPrefs.SetInt("Dojo.hand",layout);
                        PlayerPrefs.SetFloat("Dojo.buttons",buttonScale);
                        PlayerPrefs.Save();
                    }
                    adjust=false;
                }
            }
            else
            {
                if(HitPhone(SessionButton(0)))return PhoneCommand.Reset;
                if(HitPhone(SessionButton(1)))return PhoneCommand.Simulate;
                if(HitPhone(SessionButton(2)))adjust=true;
                if(HitPhone(SessionButton(3)))return PhoneCommand.Close;
            }
            return PhoneCommand.None;
        }
    }
}
