using UnityEngine;using UnityEngine.UI;
namespace RogueLike25D.GAS
{
    [DefaultExecutionOrder(105)]
    public sealed class EliteDirectionIndicators:MonoBehaviour
    {
        private RectTransform root;private Canvas canvas;private Font font;private AbilitySystemComponent player;private EnemyWaveDirector waves;
        private readonly RectTransform[] markers=new RectTransform[4],arrows=new RectTransform[4];private readonly Text[] labels=new Text[4];private readonly Vector2[] used=new Vector2[4];
        public int VisibleCount{get;private set;}public RectTransform Marker(int index)=>markers[index];public float DirectionAngle(int index)=>arrows[index].localEulerAngles.z;
        private void Awake(){canvas=InkUI.Canvas(transform,"Elite direction canvas",115,out root);font=InkUI.Font();for(int i=0;i<4;i++){markers[i]=InkUI.Rect(root,"Elite pointer "+i,Vector2.zero,new Vector2(48,74));var badge=InkUI.Shape(markers[i],"Elite seal",new Vector2(0,-10),new Vector2(27,27),InkUI.Charcoal,InkGraphic.Form.Diamond);InkUI.Shape(badge.transform,"Gold heart",Vector2.zero,new Vector2(17,17),InkUI.Gold,InkGraphic.Form.Diamond);arrows[i]=InkUI.Rect(markers[i],"Direction",new Vector2(0,10),new Vector2(42,42));arrows[i].gameObject.AddComponent<ElitePointerGraphic>().raycastTarget=false;var plate=InkUI.Frame(markers[i],"Distance plate",new Vector2(0,-33),new Vector2(58,22),out _,false,1);labels[i]=InkUI.Text(plate,font,"",14,Vector2.zero,new Vector2(56,22),InkUI.Gold);markers[i].gameObject.SetActive(false);}}
        private void LateUpdate()
        {
            if(!waves)waves=FindAnyObjectByType<EnemyWaveDirector>();if(!player)player=AbilitySystemComponent.Actors.Find(a=>a&&a.isPlayer);var view=Camera.main;VisibleCount=0;
            bool active=waves&&player&&view&&!PlayerProgression.ChoiceOpen&&!waves.BossPhaseStarted&&!player.Model.Tags.Has("State.Dead");canvas.enabled=active;
            if(active)foreach(var enemy in waves.Enemies){if(VisibleCount>=4)break;if(!enemy||!enemy.elite||!enemy.actor||!enemy.gameObject.activeInHierarchy||enemy.actor.Model.Tags.Has("State.Dead"))continue;
                int index=VisibleCount;var art=enemy.GetComponent<EnemyPaperAnimator>();var eliteArt=enemy.GetComponent<ElitePaperAnimator>();Vector3 anchor=eliteArt?eliteArt.OverheadPoint:art?art.OverheadPoint:enemy.transform.position+Vector3.up*3;var sp=view.WorldToScreenPoint(anchor);var half=new Vector2(Screen.width*.5f,Screen.height*.5f);var direction=new Vector2(sp.x-half.x,sp.y-half.y);if(!view.orthographic&&sp.z<0)direction=-direction;if(direction.sqrMagnitude<.01f)direction=Vector2.up;
                bool outside=sp.z<0||sp.x<65||sp.x>Screen.width-65||sp.y<95||sp.y>Screen.height-95;Vector2 point;
                if(outside){float length=Mathf.Min((half.x-65)/Mathf.Max(.001f,Mathf.Abs(direction.x)),(half.y-95)/Mathf.Max(.001f,Mathf.Abs(direction.y)));point=half+direction*length;}
                else point=new Vector2(sp.x,sp.y+28);
                for(int previous=0;previous<index;previous++)if(Vector2.Distance(point,used[previous])<60){var tangent=outside?(Mathf.Abs(point.x-65)<1||Mathf.Abs(point.x-(Screen.width-65))<1?(point.y>half.y?Vector2.down:Vector2.up):(point.x>half.x?Vector2.left:Vector2.right)):new Vector2(-direction.y,direction.x).normalized;point+=tangent*60;point.x=Mathf.Clamp(point.x,65,Screen.width-65);point.y=Mathf.Clamp(point.y,95,Screen.height-95);}
                if(point.y>Screen.height-175&&point.x<Screen.width*.34f)point.y=Screen.height-175;if(point.y<155&&Mathf.Abs(point.x-half.x)<220)point.y=155;used[index]=point;RectTransformUtility.ScreenPointToLocalPointInRectangle(root,point,view,out var local);markers[index].anchoredPosition=local;arrows[index].localEulerAngles=new Vector3(0,0,outside?Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90:180);labels[index].text=Mathf.RoundToInt(Vector3.Distance(player.transform.position,enemy.transform.position))+"m";markers[index].gameObject.SetActive(true);VisibleCount++;
            }
            for(int i=VisibleCount;i<4;i++)markers[i].gameObject.SetActive(false);
        }
        private void OnDestroy(){if(root)Destroy(root.gameObject);if(font)Destroy(font);}
    }
}