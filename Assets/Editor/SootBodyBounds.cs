using System;
using System.Collections.Generic;
using UnityEngine;
namespace RogueLike25D.Editor
{
    // Use the connected body silhouette instead of stray ink from a neighbouring atlas cell.
    public static class SootBodyBounds
    {
        private struct Region { public int left,right,bottom,top,count; }
        public static Rect Find(Color32[] pixels,int width,int height)
        {
            int x0=width/3,x1=2*width/3,y0=height-height/3,y1=height;
            int cellWidth=x1-x0,cellHeight=y1-y0;
            var visited=new bool[cellWidth*cellHeight];var queue=new int[visited.Length];var regions=new List<Region>();
            for(int row=0;row<cellHeight;row++)for(int column=0;column<cellWidth;column++)
            {
                int start=row*cellWidth+column;if(visited[start])continue;visited[start]=true;
                if(pixels[(y0+row)*width+x0+column].a<20)continue;
                var region=new Region{left=x1,right=x0,bottom=y1,top=y0};
                int head=0,tail=0;queue[tail++]=start;
                while(head<tail)
                {
                    int item=queue[head++],cx=item%cellWidth,cy=item/cellWidth;
                    int x=x0+cx,y=y0+cy;region.left=Mathf.Min(region.left,x);region.right=Mathf.Max(region.right,x);
                    region.bottom=Mathf.Min(region.bottom,y);region.top=Mathf.Max(region.top,y);region.count++;
                    for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                    {
                        int nx=cx+dx,ny=cy+dy;if(nx<0||nx>=cellWidth||ny<0||ny>=cellHeight)continue;
                        int next=ny*cellWidth+nx;if(visited[next])continue;visited[next]=true;
                        if(pixels[(y0+ny)*width+x0+nx].a>=20)queue[tail++]=next;
                    }
                }
                regions.Add(region);
            }
            if(regions.Count==0)throw new InvalidOperationException("Torso silhouette missing.");
            int largest=0;for(int i=1;i<regions.Count;i++)if(regions[i].count>regions[largest].count)largest=i;
            var body=regions[largest];if(body.count<100)throw new InvalidOperationException("Torso silhouette too small.");
            var union=body;
            foreach(var region in regions)
            {
                int gapX=Mathf.Max(0,Mathf.Max(body.left-region.right,region.left-body.right));
                int gapY=Mathf.Max(0,Mathf.Max(body.bottom-region.top,region.bottom-body.top));
                if(gapX>12||gapY>12)continue;
                union.left=Mathf.Min(union.left,region.left);union.right=Mathf.Max(union.right,region.right);
                union.bottom=Mathf.Min(union.bottom,region.bottom);union.top=Mathf.Max(union.top,region.top);
            }
            int left=Mathf.Max(x0,union.left-2),right=Mathf.Min(x1-1,union.right+2);
            int bottom=Mathf.Max(y0,union.bottom-2),top=Mathf.Min(y1-1,union.top+2);
            return new Rect(left,bottom,right-left+1,top-bottom+1);
        }
    }
}
