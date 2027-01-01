using System;
using System.IO;
using System.Linq;
using RogueLike25D.Rooms;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    public static partial class EclipseRoomCheck
    {
        const string AtlasKey="MoonForge.AtlasCheck";
        public static void RunAtlas()
        {
            if(!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            SessionState.SetBool(AtlasKey,true);
            RunWorkspace();
        }

        static void CheckAtlas(EclipseRoom room,Camera camera)
        {
            CheckTheme(room,camera);
            var layout=ScriptableObject.CreateInstance<EclipseLayout>();
            Require(room.TryLayout(layout),"Reference room");
            var normal=Capture(camera);
            var pillar=room.transform.Find("Moon pedestal").GetComponent<MeshRenderer>();
            var floor=room.transform.Find("floor").GetComponent<MeshFilter>().sharedMesh;
            var uv=floor.uv;
            var baseTexture=pillar.sharedMaterial.mainTexture;
            var texture=Resources.Load<Texture2D>("EclipseRoom/Jade");
            var atlas=MoonForgeAtlasPanel.Slice(texture,2,5);
            atlas.自定义柱脚=true;
            atlas.柱脚横向=.45f;
            atlas.柱脚纵向=.9f;
            atlas.柱灯增亮=.65f;
            Require(atlas.切片[0].左<atlas.图宽/2 && atlas.切片[1].左>atlas.图宽/2 &&
                atlas.切片[2].上>atlas.图高/2 && atlas.切片[3].宽>atlas.切片[3].高,"Texture origin");
            string id="Check-"+Guid.NewGuid().ToString("N");
            var path=MoonForgeAtlasPanel.Save(atlas,id);
            bool rejected=false;
            try { MoonForgeAtlasPanel.Save(atlas,id); }
            catch(IOException) { rejected=true; }
            Require(rejected && File.Exists(path),"Preserve existing atlas");
            layout.atlas=id;
            Require(room.TryLayout(layout) && pillar.sharedMaterial.mainTexture==texture,"Bind custom atlas");
            var adjust=pillar.sharedMaterial.GetVector("_AtlasAdjust");
            Require(Mathf.Abs(adjust.x-8.7f)<.01f && Mathf.Abs(adjust.y+5.8f)<.01f &&
                Mathf.Abs(adjust.z-.65f)<.01f && pillar.transform.localPosition.x==layout.posts[0].x,
                "Anchor, highlights and collision location");
            Require(!ShaderUtil.ShaderHasError(pillar.sharedMaterial.shader),"Atlas shader");
            var changed=Capture(camera,"P06-Atlas").Zip(normal,(p,q)=>Math.Abs(p.g-q.g)>10).Count(x=>x);
            Require(changed>1000 && uv.SequenceEqual(floor.uv),"Atlas pixels or geometry");
            var copy=EclipseLayoutFile.Read(EclipseLayoutFile.Export(layout));
            Require(copy.atlas==id && !copy.jade,"Custom atlas roundtrip");
            Object.Destroy(copy);
            layout.atlas="Missing-"+id;
            Require(!room.TryLayout(layout) && pillar.sharedMaterial.mainTexture==texture,"Missing atlas rollback");
            atlas.切片[0].宽=int.MaxValue;
            rejected=false;
            try { atlas.Validate(4); } catch(InvalidDataException) { rejected=true; }
            Require(rejected,"Invalid slice");
            layout.atlas="";
            Require(room.TryLayout(layout) && pillar.sharedMaterial.mainTexture==baseTexture &&
                pillar.sharedMaterial.GetVector("_AtlasAdjust")==Vector4.zero,"Restore base");
            layout.jade=true;
            Require(room.TryLayout(layout) && pillar.sharedMaterial.mainTexture==texture,"Restore Jade");
            for(int i=1;i<=8;i++)
            {
                layout.set=(EclipseLayout.Set)i;
                Require(room.TryLayout(layout) && pillar.sharedMaterial.mainTexture.name==(i<5 ? "Chambers" : "Architecture"),
                    "Prop atlas "+i);
            }
            string folder=Path.GetFullPath("Build/OldDraft-"+id);
            using(var book=new MoonForgeDrafts(folder)) book.Add("旧版",layout);
            string file=Path.Combine(folder,"drafts.json");
            string old=File.ReadAllText(file);
            var extra=",\"房间名\":\"\",\"房间类型\":\"战斗\",\"物件规则\":[]".Replace("\"","\\\"");
            string previous=old.Replace(extra,"").Replace(",\\\"区域\\\":[]","");
            Require(previous!=old,"P07 fixture");
            File.WriteAllText(file,previous);
            using(var book=new MoonForgeDrafts(folder))
                Require(!book.Recovered && book.Layout.plan.区域.Length==0 && book.Layout.set==layout.set,"P07 migration");
            string planField=(",\"plan\":"+JsonUtility.ToJson(new EclipsePlan())).Replace("\"","\\\"");
            string migrated=old.Replace(planField,"").Replace(",\\\"atlas\\\":\\\"\\\",\\\"teammates\\\":[],\\\"reserves\\\":[]","");
            Require(migrated!=old,"Old fixture");
            File.WriteAllText(file,migrated);
            using(var book=new MoonForgeDrafts(folder))
                Require(book.Layout.atlas=="" && book.Layout.jade && book.Layout.set==layout.set,"Draft migration");
            Require(room.Preview(null),"End atlas preview");
            Object.Destroy(layout);
            Debug.Log($"ECLIPSE ATLAS OK pixels={changed} slices=36 publish duplicate missing bounds legacy restore");
        }

        static void CheckTheme(EclipseRoom room,Camera camera)
        {
            var layout=EclipseLayoutFile.Read(File.ReadAllText("Design/MapEditor/Rooms/04-JadeFire.json"));
            string preset=layout.atlas;
            Require(preset=="碧火圣堂","Theme template");
            layout.atlas="";
            Require(room.TryLayout(layout),"Theme baseline");
            MeshRenderer Find(string label)=>room.transform.Find(label).GetComponent<MeshRenderer>();
            var floor=Find("floor");
            var vertices=floor.GetComponent<MeshFilter>().sharedMesh.vertices;
            var original=Capture(camera);
            layout.atlas=preset;
            Require(layout.Validate(out var reason) && room.TryLayout(layout),"Theme load "+reason);
            var theme=EclipseAtlas.Load(layout.atlas,4).场景;
            Require(floor.sharedMaterial.mainTexture.name=="JadeStone" &&
                Find("Stone steps").sharedMaterial.mainTexture.name=="JadeStone" &&
                Find("gate").sharedMaterial.color.g>Find("gate").sharedMaterial.color.r &&
                vertices.SequenceEqual(floor.GetComponent<MeshFilter>().sharedMesh.vertices),"Skin geometry");
            var fires=room.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Lamp flame").ToArray();
            Require(fires.Length==8 && fires.All(r=>r.enabled),"Lamp pool");
            var first=Capture(camera,"P06-JadeFire");
            int pixels=original.Zip(first,(a,b)=>Math.Abs(a.g-b.g)>5).Count(x=>x);
            Require(pixels>10000,"Custom stone invisible");
            var origin=fires[0].transform.localPosition;
            for(int i=0;i<=4;i++)
            {
                Require(fires[0].sharedMaterial.mainTextureOffset==theme.Frame(i).min &&
                    fires[0].transform.localPosition==origin,"Frame "+i);
                if(i==4) break;
                room.Advance(Vector2.zero,0,1f/8);
            }
            foreach(var r in fires) r.enabled=false;
            var hidden=Capture(camera);
            int flamePixels=first.Zip(hidden,(a,b)=>Math.Abs(a.g-b.g)>5).Count(x=>x);
            Require(flamePixels>100,"Flame not drawn");
            layout.lightPower=0;
            Require(room.TryLayout(layout) && fires.All(r=>!r.enabled) && !Find("Lamp aura").enabled,"Lights off");
            layout.lightPower=1;
            layout.stairs=false;
            Require(room.TryLayout(layout) && fires.Count(r=>r.enabled)==4,"Closed stairs lamps");
            layout.set=EclipseLayout.Set.Shop;
            Require(room.TryLayout(layout) && fires.All(r=>!r.enabled),"No flame on shop props");
            layout.set=EclipseLayout.Set.Default;
            layout.pattern=EclipseLayout.Pattern.Open;
            layout.stairs=true;
            Require(room.TryLayout(layout),"Theme stairs");
            room.Advance(layout.Grid.Threshold.normalized,layout.Grid.Threshold.magnitude+100);
            var position=room.DisplayFeet;
            Require(position!=room.Feet,"Step height");
            layout.atlas="";
            Require(room.ApplyLayout(layout) && room.DisplayFeet==position && fires.All(r=>!r.enabled) &&
                floor.sharedMaterial.mainTexture.name=="floor" && floor.sharedMaterial.GetFloat("_Mortar")==0 &&
                Find("Stone steps").sharedMaterial.mainTexture.name=="floor","Steps rollback");
            void Reject()
            {
                bool rejected=false;
                try { theme.Resolve(); } catch(InvalidDataException) { rejected=true; }
                Require(rejected,"Invalid theme accepted");
            }
            theme.帧数=5; Reject();
            theme.帧数=4; theme.前栏="Jade"; Reject();
            theme.前栏="rail"; theme.地砖="MissingThemeFloor"; Reject();
            Object.Destroy(layout);
            Debug.Log($"ECLIPSE THEME OK changed={pixels} fire={flamePixels} frames=4 lamps=8 stairs restore missing bounds");
        }
    }
}
