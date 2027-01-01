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
            string migrated=old.Replace(",\\\"atlas\\\":\\\"\\\"","");
            Require(migrated!=old,"Old fixture");
            File.WriteAllText(file,migrated);
            using(var book=new MoonForgeDrafts(folder))
                Require(book.Layout.atlas=="" && book.Layout.jade && book.Layout.set==layout.set,"Draft migration");
            Require(room.Preview(null),"End atlas preview");
            Object.Destroy(layout);
            Debug.Log($"ECLIPSE ATLAS OK pixels={changed} slices=36 publish duplicate missing bounds legacy restore");
        }
    }
}
