using System;
using System.Collections.Generic;
using UnityEngine;

namespace Moonwell.Dojo3D
{
    internal sealed partial class DojoPanel
    {
        Rect ChoiceTab(int i,int count)=>new(24+i*1232f/count,181,1232f/count,79);
        static Rect FormRect(int i)=>new(25+(i%2)*622,373+i/2*103,606,90);
        static Rect ArtButton(int i)=>new(25+i*310,279,299,71);
        static Rect WaveButton(int i)=>new(25+207*i,279,191,71);
        bool WaveRoute=>recipeGroup==1 && wavePage<wavePages.Length;
        int Options=>recipeGroup==ArtGroup?samples[artPage].Length:WaveRoute?wavePages[wavePage].Length:ActiveRecipes.Length;
        DojoSlot[] Template(int i)=>recipeGroup==ArtGroup?samples[artPage][i].bar:
            WaveRoute?wavePages[wavePage][i].slots:ActiveRecipes[i];
        void TapRecipe(DojoLoadout data)
        {
            for(int i=0;i<GroupCount(data.Profile);i++)
                if(HitPhone(ChoiceTab(i,GroupCount(data.Profile))))
                {
                    recipeGroup=i;
                    if(!KatanaPresets(data.Profile))wavePage=wavePages.Length;
                    return;
                }
            if(recipeGroup==ArtGroup)
                for(int i=0;i<4;i++)if(HitPhone(ArtButton(i)))artPage=i;
            if(recipeGroup==1 && KatanaPresets(data.Profile))
            {
                int pagesCount=wavePages.Length+1;
                if(HitPhone(WaveButton(0)))wavePage=(wavePage+pagesCount-1)%pagesCount;
                if(HitPhone(WaveButton(2)))wavePage=(wavePage+1)%pagesCount;
                if(WaveRoute)
                    for(int i=0;i<3;i++)if(HitPhone(WaveButton(i+3)))sampleRank=SampleRanks[i];
            }
            for(int i=0;i<Options;i++)
            {
                if(!HitPhone(FormRect(i)))continue;
                var result=new List<DojoSlot>();
                var template=Template(i);
                for(int j=0;j<template.Length;j++)
                {
                    var slot=template[j].WithProfile(data.Profile);
                    if(WaveRoute && j==template.Length-1)slot=slot.Add("wave",sampleRank);
                    result.Add(slot);
                }
                var bar=data.Bar(side);
                Commit(bar,result);
                Array.Clear(pages,0,Slots);
                FocusRow(bar,0,0);
                recipes=false;
                Say("已替换"+MobileTabs[side]+"，可撤销");
                return;
            }
        }
        void PaintRecipes(DojoLoadout data)
        {
            int n=GroupCount(data.Profile);
            for(int i=0;i<n;i++)Strip(ChoiceTab(i,n),Mage ? "法术预设" : RecipeGroups[i],recipeGroup==i,25);
            if(recipeGroup==ArtGroup)
                for(int i=0;i<4;i++)Pad(ArtButton(i),inks[i],artPage==i);
            else if(recipeGroup==1 && KatanaPresets(data.Profile))
            {
                Pad(WaveButton(0),"<");
                Txt(WaveButton(1),$"{wavePage+1} / {wavePages.Length+1}",26,Light);
                Pad(WaveButton(2),">");
                if(WaveRoute)for(int i=0;i<3;i++) Pad(WaveButton(i+3),"剑气 ×"+SampleRanks[i],sampleRank==SampleRanks[i]);
                else Txt(WaveButton(4),"元素混搭",25,Sub);
            }
            else Txt(new Rect(24,272,1232,75),Mage ? "同格双攻融合　·　同名攻击 ×3、×6 升阶　·　替换后可撤销" : "选择预设替换当前技能　·　可撤销",25,Sub);
            for(int i=0;i<Options;i++)
            {
                var title=Mage?SpellTitles[i]:recipeGroup==ArtGroup?samples[artPage][i].label:WaveRoute?wavePages[wavePage][i].label:
                    recipeGroup==1?WaveTitles[i]:recipeGroup==2?ElementSummary(Template(i)[0]):
                    string.Join(" → ",Array.ConvertAll(Template(i),s=>Summary(s).Replace(" ×1","")));
                Pad(FormRect(i),title,false,26);
            }
        }
    }
}
