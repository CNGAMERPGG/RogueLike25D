using System;
using System.Linq;
using System.IO;
using MoonForge;
using UnityEngine;
using RogueLike25D.Rooms;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        static void CheckMilestone(EclipseRoom room,Camera camera)
        {
            var modules=Routes.Create();
            var independent="Design/MapEditor/routes.txt";
            string[] outside=File.Exists(independent) ? File.ReadAllLines(independent) : null;
            int count=0;
            foreach(var mode in modules.Modes)
            {
                for(int i=0;i<1000;i++)
                {
                    var c=new Recipe{模式=mode,种子=i,房间数=8+i%29,分支率=i%101};
                    var data=modules.Generate(c);
                    if(outside!=null) Require(data.Signature()==outside[count],"Standalone mismatch "+mode+i);
                    if(i<3)
                    {
                        Require(modules.Import(modules.Export(data)).Signature()==data.Signature(),"Route round trip");
                        for(int j=0;j<data.房间.Length;j++)
                        {
                            var sample=MoonForgeWindow.Template(data,j,j%2==0);
                            Require(room.TryLayout(sample),"Node template "+j);
                            Object.Destroy(sample);
                        }
                    }
                    count++;
                }
            }
            Debug.Log($"ECLIPSE ROUTES OK generated={count} external={outside?.Length ?? 0}");
            var layout=ScriptableObject.CreateInstance<EclipseLayout>();
            layout.posts=new[]{new Vector2(-195,-100),new Vector2(195,-100),new Vector2(-310,130),new Vector2(310,130)};
            layout.lightPower=1;
            layout.litter=100;
            Require(room.TryLayout(layout),"M1 layout");
            var cast=room.transform.Find("Moonwell cast").GetComponent<MeshRenderer>();
            room.Advance(Vector2.right,165);
            float a=cast.sharedMaterial.GetVector("_Cast").x;
            var pixels=Capture(camera,"M1-Shadow");
            cast.enabled=false;
            var hidden=Capture(camera);
            int shadowPixels=pixels.Zip(hidden,(p,q)=>q.b-p.b>2).Count(x=>x);
            Require(shadowPixels>40,"Projected shadow missing");
            room.Advance(Vector2.left,330);
            float b=cast.sharedMaterial.GetVector("_Cast").x;
            Require(cast.enabled && a<0 && b<0 && cast.transform.localScale.x<0,"Light or facing did not change");
            layout.lightPower=0;
            Require(room.TryLayout(layout) && !cast.enabled,"Shadow still on");
            layout.lightPower=1;
            Require(room.TryLayout(layout),"Restore power");
            var floor=room.transform.Find("floor").GetComponent<MeshFilter>().sharedMesh;
            var uv=floor.uv;
            var plain=Capture(camera,"M1-Sanctuary");
            if(File.Exists("Design/MapEditor/Targets/A-Eclipse.png"))
            {
                using var study=new MoonForgeCompare();
                study.Sample(room,camera);
                Require(study.Count==5 && Mathf.Abs(study.Center(0).x-.5f)<.001f &&
                    Mathf.Abs(study.Center(0).y-(.5f+70f/940))<.001f,"Camera comparison marker");
                Debug.Log("ECLIPSE COMPARE OK markers="+study.Count);
            }
            var pillar=room.transform.Find("Moon pedestal").GetComponent<MeshRenderer>();
            var original=pillar.sharedMaterial.mainTexture;
            layout.jade=true;
            Require(room.ApplyLayout(layout),"Skin");
            room.Advance(Vector2.zero,0);
            var painted=Capture(camera,"M1-Jade");
            int delta=plain.Zip(painted,(p,q)=>Math.Abs(q.r-p.r)>8).Count(x=>x);
            Require(delta>1500 && pillar.sharedMaterial.mainTexture.name=="Jade" &&
                floor.uv.SequenceEqual(uv) && room.Feet==Vector2.zero,"Skin changed geometry or invisible");
            layout.jade=false;
            foreach(EclipseLayout.Set set in Enum.GetValues(typeof(EclipseLayout.Set)))
            {
                layout.set=set;
                Require(room.TryLayout(layout),"Chamber "+set);
                if(set==EclipseLayout.Set.Default)
                {
                    Require(pillar.sharedMaterial.mainTexture==original && pillar.transform.localScale==Vector3.one &&
                        pillar.sharedMaterial.mainTextureScale==Vector2.one,"Restore original");
                    continue;
                }
                var props=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled && r.name=="Moon pedestal").ToArray();
                string atlas=set>=EclipseLayout.Set.Doors ? "Architecture" : "Chambers";
                Require(props.Length==4 && props.All(r=>r.sharedMaterial.mainTexture.name==atlas) &&
                    props.Select(r=>r.sharedMaterial.mainTextureOffset).Distinct().Count()==4,"Atlas slots");
                Capture(camera,"M1-"+set);
                room.Advance(layout.posts[0].normalized,layout.posts[0].magnitude);
                Require(Mathf.Abs(Vector2.Distance(room.Feet,layout.posts[0])-EclipseLayout.Clearance)<.1f,"Prop collision");
            }
            layout.set=EclipseLayout.Set.Default;
            layout.pattern=EclipseLayout.Pattern.Open;
            Require(room.TryLayout(layout),"Stair shadow test");
            room.Advance(layout.Grid.Threshold.normalized,layout.Grid.Threshold.magnitude+100);
            Vector2 step=room.Feet;
            layout.jade=true;
            Require(!cast.enabled && room.ApplyLayout(layout) && room.Feet==step && room.Feet!=room.DisplayFeet,"Skin on steps");
            layout.jade=false;
            layout.pattern=EclipseLayout.Pattern.Manual;
            Require(room.TryLayout(layout),"Reset");
            CheckParty(room,camera);
            camera.orthographicSize=620;
            Capture(camera,"M1-Wide");
            camera.orthographicSize=470;
            layout.lightPower=.32f;
            layout.litter=15;
            Require(room.TryLayout(layout),"Low light");
            Capture(camera,"M1-Dim");
            Debug.Log($"ECLIPSE SKIN OK changed={delta} shadow={shadowPixels} propSlots=32");
            Object.Destroy(layout);
        }

        [Serializable] sealed class Library { public Clip[] clips=Array.Empty<Clip>(); }
        [Serializable] sealed class Clip
        {
            public string name="";
            public int[] boxes=Array.Empty<int>(),timing=Array.Empty<int>();
        }

        // Staged camera study in the isolated Play scene only. Each route uses the
        // same controller in sequence. No network sessions or player objects persist.
        static void CheckParty(EclipseRoom room,Camera camera)
        {
            var clips=JsonUtility.FromJson<Library>(Resources.Load<TextAsset>("Moonwell/ComboFrames").text).clips;
            var hero=room.transform.Find("Moonwell runner").GetComponent<MeshRenderer>();
            var foot=room.GetComponentsInChildren<MeshRenderer>().Single(r=>r.sortingOrder==-10);
            var actors=new MeshRenderer[4];
            var shadows=new MeshRenderer[4];
            var offsets=new Vector2[]{new(-148,-54),new(148,-54),new(-130,92),new(130,92)};
            for(int i=0;i<4;i++)
            {
                room.ResetRunner();
                Vector2 d=offsets[i].normalized;
                for(int j=0;j<12;j++) room.Advance(d,offsets[i].magnitude/12,.04f);
                Require(Vector2.Distance(room.Feet,offsets[i])<.1f,"Party lane "+i);
                actors[i]=Object.Instantiate(hero,room.transform);
                actors[i].sortingOrder=i;
                shadows[i]=Object.Instantiate(foot,room.transform);
            }
            room.ResetRunner();
            hero.enabled=foot.enabled=false;
            room.transform.Find("Moonwell cast").GetComponent<MeshRenderer>().enabled=false;
            var run=Capture(camera,"M1-Party");
            for(int i=0;i<4;i++)
            {
                var clip=clips[i];
                var texture=Resources.Load<Texture2D>("Moonwell/"+clip.name);
                int[] boxes=clip.boxes;
                int k=(2*(boxes.Length/30)+1+clip.timing[1])*6;
                float x=boxes[k],y=boxes[k+1],w=boxes[k+2],h=boxes[k+3];
                float l=boxes[k+4],t=-boxes[k+5],r=l+w,b=t-h;
                float u=x/texture.width,v=1-y/texture.height;
                float right=u+w/texture.width,down=v-h/texture.height;
                actors[i].transform.localScale=new Vector3(i%2==0 ? 1.55f : -1.55f,1.55f,1);
                actors[i].material.mainTexture=texture;
                actors[i].GetComponent<MeshFilter>().sharedMesh=new Mesh{
                    vertices=new Vector3[]{new(l,t),new(r,t),new(r,b),new(l,b)},
                    uv=new Vector2[]{new(u,v),new(right,v),new(right,down),new(u,down)},
                    triangles=new[]{0,1,2,0,2,3}
                };
            }
            var skill=Capture(camera,"M1-Skills");
            int delta=run.Zip(skill,(p,q)=>Math.Abs(q.g-p.g)>4).Count(x=>x);
            Require(delta>4000,"Party attack frames");
            for(int i=0;i<4;i++)
            {
                actors[i].enabled=shadows[i].enabled=false;
                Object.Destroy(actors[i].GetComponent<MeshFilter>().sharedMesh);
                Object.Destroy(actors[i].sharedMaterial);
                Object.Destroy(actors[i].gameObject);
                Object.Destroy(shadows[i].gameObject);
            }
            hero.enabled=foot.enabled=true;
            room.ResetRunner();
            Debug.Log($"ECLIPSE PARTY OK lanes=4 skillPixels={delta} actorHeight={hero.bounds.size.y} camera={camera.orthographicSize}");
        }
    }
}
