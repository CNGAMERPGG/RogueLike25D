using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
namespace RogueLike25D.GAS
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WoodlandEnvironment:MonoBehaviour
    {
        public const int ChunkSize=12,ChunkRadius=2;
        public static WoodlandEnvironment Current{get;private set;}
        public WoodlandLibrary library;public bool streaming=true;
        public Transform Player{get;private set;}
        public int ChunkCount=>chunks.Count;
        public int PropCount=>GetComponentsInChildren<WoodlandProp>(true).Length;
        public Transform Content=>content;
        private Transform content;private readonly Dictionary<Vector2Int,Transform> chunks=new Dictionary<Vector2Int,Transform>();
        private Vector2Int centre=new Vector2Int(int.MinValue,int.MinValue);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetCurrent(){Current=null;}
        private void Awake(){Current=this;}
        public static WoodlandEnvironment Ensure(PlayerController25D movement)
        {
            var environment=FindAnyObjectByType<WoodlandEnvironment>();
            if(!environment)environment=new GameObject("Pine woodland").AddComponent<WoodlandEnvironment>();
            environment.Initialize(movement.transform);return environment;
        }
        public void Initialize(Transform player)
        {
            Current=this;Player=player;if(!library)library=Resources.Load<WoodlandLibrary>("Environments/Pine/WoodlandLibrary");
            if(!library||!library.IsReady){Debug.LogError("Pine woodland assets missing.");return;}
            PrepareGround();RebuildAt(player?player.position:Vector3.zero);
        }
        private void PrepareGround()
        {
            var floor=GameObject.Find("Arena Ground")??GameObject.Find("Ground");
            if(floor){floor.GetComponent<Renderer>().sharedMaterial=library.ground;floor.transform.localScale=new Vector3(256,floor.transform.localScale.y,256);}
            var trail=GameObject.Find("Trail");if(trail&&trail.GetComponent<BoxCollider>())trail.SetActive(false);
            for(int i=1;i<=6;i++){var rock=GameObject.Find("Rock_"+i);if(rock&&rock.GetComponent<BoxCollider>())rock.SetActive(false);}
        }
        public void RebuildAt(Vector3 position)
        {
            if(content){content.gameObject.SetActive(false);Remove(content.gameObject);}
            else{var old=transform.Find("Generated woodland");if(old){old.gameObject.SetActive(false);Remove(old.gameObject);}}
            chunks.Clear();content=new GameObject("Generated woodland").transform;content.SetParent(transform,false);
            centre=new Vector2Int(int.MinValue,int.MinValue);OpeningClearing();FocusAt(position);
        }
        private static void Remove(GameObject item){if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
        private void Update(){if(streaming&&Player&&library&&content&&content.gameObject.activeSelf)FocusAt(Player.position);}
        public void SetFixtureHidden(bool hidden){if(content)content.gameObject.SetActive(!hidden);}
        public void FocusAt(Vector3 position)
        {
            if(!library||!content)return;var target=new Vector2Int(Mathf.FloorToInt(position.x/ChunkSize),Mathf.FloorToInt(position.z/ChunkSize));
            if(target==centre)return;centre=target;
            var remove=new List<Vector2Int>();
            foreach(var entry in chunks)if(Mathf.Abs(entry.Key.x-centre.x)>ChunkRadius||Mathf.Abs(entry.Key.y-centre.y)>ChunkRadius)remove.Add(entry.Key);
            foreach(var key in remove){chunks[key].gameObject.SetActive(false);Remove(chunks[key].gameObject);chunks.Remove(key);}
            for(int z=centre.y-ChunkRadius;z<=centre.y+ChunkRadius;z++)for(int x=centre.x-ChunkRadius;x<=centre.x+ChunkRadius;x++)
            {
                var key=new Vector2Int(x,z);if(chunks.ContainsKey(key))continue;
                var root=new GameObject("Woodland chunk "+x+","+z).transform;root.SetParent(content,false);chunks.Add(key,root);
                var random=new System.Random(unchecked(48109+x*73856093^z*19349663));
                for(int cell=0;cell<9;cell++)
                {
                    var point=new Vector3(x*ChunkSize+2+(cell%3)*4+(float)(random.NextDouble()-0.5)*1.1f,0,z*ChunkSize+2+(cell/3)*4+(float)(random.NextDouble()-0.5)*1.1f);
                    int index=cell==0||cell==8?random.Next(0,3):cell==4?random.Next(3,6):random.Next(6,9);
                    float scale=0.86f+(float)random.NextDouble()*0.28f;bool mirror=random.Next(2)==0;
                    if(index<6&&point.sqrMagnitude<110)continue;
                    if(index>=6&&point.sqrMagnitude<9)continue;
                    CreateProp(index,point,scale,mirror,root);
                }
            }
        }
        private void OpeningClearing()
        {
            var root=new GameObject("Opening clearing").transform;root.SetParent(content,false);
            int[] types={0,1,2,0,1,2,0,1,3,4,5,3,6,6,7,8,8,8};
            Vector3[] positions={new Vector3(-7.8f,0,4.5f),new Vector3(8.8f,0,4.8f),new Vector3(5.5f,0,6.7f),new Vector3(-9.2f,0,-4),new Vector3(8.8f,0,-5.7f),new Vector3(-5.9f,0,6.6f),new Vector3(-6.7f,0,-7),new Vector3(6.2f,0,-7.6f),new Vector3(-6.6f,0,0.7f),new Vector3(7.1f,0,1.5f),new Vector3(5.8f,0,-2.2f),new Vector3(-8.3f,0,-1.8f),new Vector3(-5.6f,0,5),new Vector3(7.3f,0,-4),new Vector3(-7.8f,0,2.3f),new Vector3(3.4f,0,4.8f),new Vector3(-3.6f,0,-3.4f),new Vector3(4.4f,0,-4.4f)};
            for(int i=0;i<types.Length;i++)CreateProp(types[i],positions[i],i%3==0?1.05f:1,i%2==0,root);
        }
        public WoodlandProp CreateProp(int index,Vector3 point,float scale,bool mirror,Transform parent)
        {
            var item=library.props[index].prefab?Instantiate(library.props[index].prefab,point,Quaternion.identity,parent):new GameObject();
            if(!item.transform.parent)item.transform.SetParent(parent,true);item.transform.position=point;item.transform.localScale=Vector3.one*scale;
            var prop=item.GetComponent<WoodlandProp>();if(!prop)prop=item.AddComponent<WoodlandProp>();prop.Configure(library,index);prop.SetMirrored(mirror);return prop;
        }
        public string LayoutSignature()
        {
            var items=new List<string>();foreach(var prop in content.GetComponentsInChildren<WoodlandProp>(true))
                items.Add(prop.definitionIndex+":"+prop.transform.position.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+":"+prop.transform.position.z.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+":"+prop.transform.localScale.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
            items.Sort(StringComparer.Ordinal);uint hash=2166136261;foreach(var item in items)foreach(char value in item)hash=unchecked((hash^value)*16777619);return hash.ToString("x8");
        }
        private void OnDestroy(){if(Current==this)Current=null;}
    }
}
