using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        const int Visible=3;
        int mobileRow;
        bool moving;
        readonly int[] pages=new int[Slots];
        static Rect ReturnRect=>new(24,18,72,63);
        static Rect ApplyRect=>new(998,18,255,63);
        static Rect UndoRect=>new(824,18,161,63);
        static Rect PresetRect=>new(648,18,162,63);
        static Rect KeyTab(int i)=>new(24+308*i,90,308,67);
        static Rect Cell(int i)=>new(24+210*i,173,182,201);
        static Rect Grip(int i)=>new(Cell(i).x,173,182,48);
        static Rect NextRows(int i)=>new(Cell(i).x+40,173,77,48);
        static Rect LineAt(int i,int row)=>new(Cell(i).x+6,221+row*49,170,46);
        static Rect MinusRect=>new(564,387,98,71);
        static Rect PlusRect=>new(756,387,98,71);
        static Rect RemoveRect=>new(887,387,156,71);
        static Rect GroupTab(int i,int n) => new(24+i*1232f/n,468,1232f/n,63);
        static readonly string[] PhoneElements={"fire","frost","thunder","wind"};
        string TokenId(int index)=>group==2 ? PhoneElements[index] : Groups[group].cards[index].id;
        Rect Token(int i)
        {
            int n=Groups[group].cards.Length;
            int columns=n>5?(n+1)/2:n;
            float width=1244f/columns;
            return new Rect(24+width*(i%columns),543+(i/columns)*80,width-12,n>5?72:152);
        }
        static int CellAt(Vector2 p)
        {
            for(int i=0;i<Slots;i++) if(Cell(i).Contains(p))return i;
            return -1;
        }
        static int ArrowAt(Vector2 p)
        {
            for(int i=1;i<Slots;i++) if(new Rect(Cell(i).x-28,173,28,201).Contains(p))return i;
            return -1;
        }
        int ItemAt(List<DojoSlot> bar,int cell,Vector2 p)
        {
            if(cell>=0 && cell<bar.Count)
                for(int i=0;i<Visible;i++)
                {
                    int n=pages[cell]+i;
                    if(n<bar[cell].RowCount && LineAt(cell,i).Contains(p))return n;
                }
            return -1;
        }
        void FocusRow(List<DojoSlot> bar,int slot,int row)
        {
            cursor=Mathf.Clamp(slot,0,Math.Min(Slots-1,bar.Count));
            mobileRow=cursor<bar.Count?Mathf.Clamp(row,0,bar[cursor].RowCount-1):0;
            pages[cursor]=mobileRow/Visible*Visible;
        }
        bool HitPhone(Rect box)=>box.Contains(down)&&box.Contains(pointer);
        internal void StopGesture()
        {
            CancelDrag();moving=false;
        }
        internal void StartGesture(DojoLoadout data,Vector2 p)
        {
            StopGesture();
            pointer=down=p;
            if(!Open || recipes)return;
            notice=null;
            var bar=data.Bar(side);
            int i=CellAt(p);
            if(i>=0 && i<bar.Count)
            {
                var slot=bar[i];
                if(slot.RowCount>Visible && NextRows(i).Contains(p))return;
                source=i;
                if(Grip(i).Contains(p)) DragItem=slot;
                else
                {
                    sourceRow=ItemAt(bar,i,p);
                    if(sourceRow<0){source=-1;return;}
                    var row=slot.Row(sourceRow);
                    DragItem=new DojoSlot(row.id,row.rank).WithProfile(data.Profile);
                }
                return;
            }
            for(int j=0;j<Groups[group].cards.Length;j++)
                if(Token(j).Contains(p))
                {
                    action=j;
                    DragItem=new DojoSlot(TokenId(j)).WithProfile(data.Profile);
                    return;
                }
        }
        internal void MoveGesture(Vector2 p)
        {
            pointer=p;
            if((down-p).sqrMagnitude>13*13)moving=true;
        }
        internal PhoneCommand FinishGesture(DojoLoadout data,Vector2 p,int count)
        {
            MoveGesture(p);
            try
            {
                if(Paused)return SessionTap(count);
                if(!Open)
                {
                    if(HitPhone(GearRect))return PhoneCommand.Training;
                    if(HitPhone(EditRect))return PhoneCommand.Weave;
                    if(HitPhone(StopRect))return PhoneCommand.Back;
                    return PhoneCommand.None;
                }
                if(HitPhone(ApplyRect))return PhoneCommand.Back;
                if(HitPhone(PhoneHeroRect)){SwitchHero?.Invoke();return PhoneCommand.None;}
                if(HitPhone(ReturnRect))return MobileBack();
                if(HitPhone(UndoRect))
                {
                    Undo(data);recipes=false;Array.Clear(pages,0,Slots);
                    FocusRow(data.Bar(side),0,0);return PhoneCommand.None;
                }
                if(HitPhone(PresetRect))
                {
                    recipes=!recipes;
                    recipeGroup=InitialRecipe(data.Profile);
                    return PhoneCommand.None;
                }
                for(int i=0;i<4;i++)if(HitPhone(KeyTab(i)))
                {
                    Selected=i;Array.Clear(pages,0,Slots);
                    FocusRow(data.Bar(side),0,0);return PhoneCommand.None;
                }
                if(recipes)TapRecipe(data);
                else EditPhone(data);
                return PhoneCommand.None;
            }
            finally{StopGesture();}
        }

        void EditPhone(DojoLoadout data)
        {
            var bar=data.Bar(side);
            int target=CellAt(pointer);
            if(moving)
            {
                if(!Held)return;
                bool remove=RemoveRect.Contains(pointer);
                int boundary=ArrowAt(pointer),to=ItemAt(bar,target,pointer);
                if(!remove && target<0 && boundary<0)return;
                if(target==source && !Whole && to<0)return;
                int prev=source;
                var row=DragItem.Row(0);
                int focus=target;
                if(target>=bar.Count)focus=bar.Count;
                if(boundary>=0)focus=Math.Min(bar.Count,boundary);
                if(prev>=0 && prev<focus && (Whole?boundary>=0:bar[prev].RowCount==1))focus--;
                Drop(data,pointer,source,sourceRow,DragItem,Whole,target,boundary,false,remove,to);
                FocusItem(bar,remove?prev:focus,row.id);
                return;
            }
            if(target>=0 && CellAt(down)==target)
            {
                if(target<bar.Count && bar[target].RowCount>Visible && HitPhone(NextRows(target)))
                {
                    int start=pages[target]+Visible;
                    FocusRow(bar,target,start>=bar[target].RowCount?0:start);
                }
                else FocusRow(bar,target,Math.Max(pages[target],ItemAt(bar,target,pointer)));
                return;
            }
            for(int i=0;i<Groups.Length;i++)if(HitPhone(GroupTab(i,Groups.Length))){Group=i;return;}
            if(cursor<0)cursor=0;
            if(action>=0 && HitPhone(Token(action)))
            {
                var item=DragItem;
                int selected=cursor;
                Drop(data,pointer,-1,-1,item,false,selected,-1,false,false,-1);
                FocusItem(bar,selected,item.Row(0).id);
                return;
            }
            bool removeAll=HitPhone(RemoveRect),add=HitPhone(PlusRect);
            if(cursor>=bar.Count || (!add && !removeAll && !HitPhone(MinusRect)))return;
            var edit=new List<DojoSlot>(bar);
            var slot=bar[cursor];
            var change=add ? slot.Add(slot.Row(mobileRow).id) : slot.Reduce(mobileRow,removeAll);
            if(change==null && add){Say("同名最多 ×6");return;}
            int sel=cursor;
            if(change==null) edit.RemoveAt(sel);
            else edit[sel]=change;
            Commit(bar,edit);
            FocusRow(bar,sel,mobileRow);
        }

        void FocusItem(List<DojoSlot> bar,int index,string id)
        {
            Array.Clear(pages,0,Slots);
            if(index>=0 && index<bar.Count)
                for(int i=0;i<bar[index].RowCount;i++)
                    if(bar[index].Row(i).id==id){FocusRow(bar,index,i);return;}
            FocusRow(bar,index,0);
        }

        void PaintWeave(DojoLoadout data)
        {
            Frame(new Rect(6,4,1268,712),Rim,Ink);
            Pad(ReturnRect,"<",false,38);
            Txt(new Rect(104,12,293,75),WeaveTitle,44,Light);
            Pad(PhoneHeroRect,HeroName+" / 换人",false,26);
            Pad(PresetRect,recipes?"返回编织":"预设");
            Pad(UndoRect,"撤销",false,27,history.Count>0);
            Pad(ApplyRect,"完成并试招",true);
            for(int i=0;i<4;i++)Strip(KeyTab(i),MobileTabs[i],side==i,35);
            if(recipes){PaintRecipes(data);return;}
            var bar=data.Bar(side);
            if(cursor<0 || cursor>bar.Count || cursor>=Slots)FocusRow(bar,0,0);
            for(int i=0;i<Slots;i++)
            {
                var box=Cell(i);
                bool chosen=moving && Held?CellAt(pointer)==i:i==cursor;
                Frame(box,chosen?Mint:Faint,chosen?C(0x102d38):Panel);
                Txt(new Rect(box.x+5,175,36,42),(i+1).ToString(),24,Light);
                if(i>0)
                {
                    bool link=HasStarLink(bar,i);
                    if(link) Txt(new Rect(box.x-29,223,30,32),"连",19,Mint);
                    Txt(new Rect(box.x-30,244,32,55),"→",29,link || moving && ArrowAt(pointer)==i?Mint:Light);
                }
                if(i>=bar.Count){Txt(box,"＋",48,i==bar.Count?Light:Faint);continue;}
                var s=bar[i];
                if(pages[i]>=s.RowCount)pages[i]=0;
                for(int j=0;j<3;j++)Fill(box.xMax-51,186+8*j,34,4,Sub);
                if(s.RowCount>Visible)
                {
                    var pg=NextRows(i);
                    Frame(pg,Faint,Ink);
                    Txt(pg,$"{1+pages[i]/Visible}/{(s.RowCount+2)/3} ›",19,Mint);
                }
                else if(Mage && s.HasStrike)
                    Txt(NextRows(i),s.Plan.WandCast.Tier+"阶",21,Sub);
                for(int k=0;k<Visible && pages[i]+k<s.RowCount;k++)
                {
                    int row=pages[i]+k;
                    var line=LineAt(i,k);
                    bool selected=cursor==i && mobileRow==row;
                    bool lifted=moving && source==i && (Whole||sourceRow==row);
                    Frame(line,selected?Mint:Faint,selected?C(0x13604e):Slate);
                    var entry=s.Row(row);
                    bool active=Enabled(s,entry.id);
                    Txt(line,active ? Part(entry) : "备  "+Part(entry),23,lifted?Faint:!active?Sub:Light);
                }
            }
            bool valid=cursor<bar.Count;
            if(valid)mobileRow=Mathf.Clamp(mobileRow,0,bar[cursor].RowCount-1);
            bool dragging=moving && Held;
            if(dragging || (notice!=null && Time.unscaledTime<noticeUntil))
                Txt(new Rect(30,384,841,77),dragging?"松手放入格中，拖到箭头可拆出一招":notice,23,Sub);
            else if(valid)
            {
                var part=bar[cursor].Row(mobileRow);
                var hint=RowHelp(bar[cursor],part.id);
                string title=Name(part.id);
                if(Mage && bar[cursor].HasStrike)
                    title=bar[cursor].Dominant==part.id && !bar[cursor].Plan.WandCast.Fused
                        ? CastStage(bar[cursor]) : title+"    /    "+CastStage(bar[cursor]);
                Txt(new Rect(28,383,520,38),title,26,Light);
                Txt(new Rect(22,421,532,39),hint,18,Sub);
                Pad(MinusRect,"−",false,38);
                Txt(new Rect(660,385,94,73),part.rank.ToString(),32,Light);
                Pad(PlusRect,"＋",false,36,part.rank<DojoSlot.MaxRank);
            }
            else Txt(new Rect(40,387,815,70),Mage ? "同格双攻融合　·　分格连招　·　同名攻击 ×3、×6 升阶" : "选好格子，点下方词条添加　·　同格融合，分格连招",24,Sub);
            if(dragging || valid) Pad(RemoveRect,dragging&&Whole?"删整格":"移除",dragging&&RemoveRect.Contains(pointer));
            if(dragging) Txt(new Rect(1046,388,210,68),"松手取消",21,Faint);
            else if(Mage && valid && bar[cursor].HasStrike)
            {
                Txt(new Rect(1046,388,210,34),"×3、×6 升阶",20,Sub);
                Txt(new Rect(1046,422,210,34),"顺接三次触发星雨",20,Sub);
            }
            else Txt(new Rect(1046,388,210,68),"拖把手换整格",22,Sub);
            for(int i=0;i<Groups.Length;i++)Strip(GroupTab(i,Groups.Length),i==0?"动作":i==1?"修饰":"元素",group==i,30);
            for(int i=0;i<Groups[group].cards.Length;i++)
            {
                var r=Token(i);
                var id=TokenId(i);
                Frame(r,action==i?Mint:Faint,Slate);
                if(group==2)
                {
                    Icon(id,new Rect(r.x+25,r.y+33,85,85));
                    Txt(new Rect(r.x+114,r.y,r.width-132,r.height),Name(id),36,Light);
                }
                else if(Mage && group==1)
                {
                    Txt(new Rect(r.x,r.y+26,r.width,54),Name(id),32,Light);
                    Txt(new Rect(r.x,r.y+79,r.width,41),Groups[group].cards[i].caption,22,Sub);
                }
                else Txt(r,Name(id),29,Light);
            }
            if(dragging)
            {
                var drag=new Rect(Mathf.Clamp(pointer.x-109,10,1050),Mathf.Clamp(pointer.y-94,15,620),218,63);
                Frame(drag,Mint,Ink);
                Txt(drag,Whole?"整格 "+(source+1):Part(DragItem.Row(0)),27,Mint);
            }
        }
        void Strip(Rect r,string title,bool selected,int size)
        {
            Frame(r,Faint,Slate);
            if(selected)Fill(r.x+3,r.yMax-6,r.width-6,6,Mint);
            Txt(r,title,size,Light);
        }
    }
}
