using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    public sealed class EnemyAnimationGallery:MonoBehaviour
    {
        private Canvas canvas;
        private Font font;
        private Text heading;
        private readonly List<Text> labels=new List<Text>();
        public void Configure(List<EnemyPaperAnimator> actors)
        {
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Arial"},18);
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=Camera.main;canvas.planeDistance=0.7f;canvas.sortingOrder=350;
            var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1440,900);
            heading=Label("M1 / R1 · 8 directions · paper animation",new Vector2(0,400),new Vector2(1300,40),26);
            string[] directions={"S","SE","E","NE","N","NW","W","SW"};
            for(int i=0;i<actors.Count;i++)
            {
                var point=Camera.main.WorldToViewportPoint(actors[i].Visual.position);
                labels.Add(Label((i<8?"M1 ":"R1 ")+directions[i%8],new Vector2((point.x-0.5f)*1440,(point.y-0.5f)*900-23),new Vector2(150,30),18));
            }
        }
        private Text Label(string value,Vector2 point,Vector2 size,int fontSize)
        {
            var item=new GameObject("Preview label",typeof(RectTransform),typeof(Text));item.transform.SetParent(transform,false);
            var rect=item.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0.5f,0.5f);rect.anchoredPosition=point;rect.sizeDelta=size;
            var text=item.GetComponent<Text>();text.font=font;text.fontSize=fontSize;text.fontStyle=FontStyle.Bold;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(0.95f,0.91f,0.8f);text.text=value;text.raycastTarget=false;
            var outline=item.AddComponent<Outline>();outline.effectColor=new Color(0.08f,0.08f,0.07f);outline.effectDistance=new Vector2(1,-1);
            return text;
        }
        public void SetMode(string mode){if(heading)heading.text="M1 荆棘鬣犬 / R1 余烬鸦巫 · 8 directions · "+mode;}
        private void OnDestroy(){if(font)Destroy(font);}
    }
}
