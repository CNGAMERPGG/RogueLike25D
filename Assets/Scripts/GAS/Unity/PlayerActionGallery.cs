using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    public sealed class PlayerActionGallery:MonoBehaviour
    {
        private Font font;private Text title;
        public void Configure(List<PlayerCombatAnimator> actors)
        {
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Arial"},20);
            var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=Camera.main;canvas.planeDistance=0.7f;canvas.sortingOrder=350;
            var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1440,900);
            title=Label("猫猫战士 · 8方向技能动作",new Vector2(0,405),new Vector2(1380,42),26);
            string[] names={"S 正面","SE 右前","E 右侧","NE 右后","N 背面","NW 左后","W 左侧","SW 左前"};
            for(int i=0;i<actors.Count;i++)
            {
                var point=Camera.main.WorldToViewportPoint(actors[i].transform.position);
                Label(names[i],new Vector2((point.x-0.5f)*1440,(point.y-0.5f)*900-26),new Vector2(260,34),20);
            }
        }
        private Text Label(string value,Vector2 point,Vector2 size,int fontSize)
        {
            var item=new GameObject("Player pose label",typeof(RectTransform),typeof(Text));item.transform.SetParent(transform,false);
            var rect=item.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0.5f,0.5f);rect.anchoredPosition=point;rect.sizeDelta=size;
            var label=item.GetComponent<Text>();label.font=font;label.fontSize=fontSize;label.fontStyle=FontStyle.Bold;label.alignment=TextAnchor.MiddleCenter;label.color=new Color(0.96f,0.91f,0.8f);label.text=value;label.raycastTarget=false;
            var outline=item.AddComponent<Outline>();outline.effectColor=new Color(0.05f,0.06f,0.05f);outline.effectDistance=new Vector2(1,-1);return label;
        }
        public void SetTitle(string value){title.text="猫猫战士 · "+value+" · 8方向";}
        private void OnDestroy(){if(font)Destroy(font);}
    }
}
