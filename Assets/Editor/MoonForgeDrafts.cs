using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using RogueLike25D.Rooms;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RogueLike25D.Editor
{
    // Local drafts may be incomplete. Validate only when publishing or playing.
    internal sealed class MoonForgeDrafts : IDisposable
    {
        [Serializable] sealed class Page
        {
            public string title, data;
            [NonSerialized] public List<string> undo=new(), redo=new();
        }
        [Serializable] sealed class Book
        {
            public int version=1,index;
            public List<Page> pages=new();
        }
        Book book=new();
        readonly string path;
        public readonly EclipseLayout Layout;
        Page Current=>book.pages[book.index];
        public string Title=>Layout.Custom && !string.IsNullOrWhiteSpace(Layout.plan.房间名) ? Layout.plan.房间名 : Current.title;
        public int Index=>book.index;
        public string[] Names=>book.pages.Select((p,i)=>(i+1)+" · "+(i==Index ? Title : p.title)).ToArray();
        public bool CanUndo=>Current.undo.Count>0;
        public bool CanRedo=>Current.redo.Count>0;
        public bool HasBackup=>File.Exists(path+".bak");
        public bool Recovered {get;private set;}
        public bool Pending {get;private set;}

        public MoonForgeDrafts(string folder)
        {
            Directory.CreateDirectory(folder);
            path=Path.Combine(folder,"drafts.json");
            Layout=ScriptableObject.CreateInstance<EclipseLayout>();
            Layout.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                if(File.Exists(path))
                {
                    try { book=Read(path); }
                    catch when(HasBackup) { book=Read(path+".bak"); Recovered=true; }
                }
                else if(HasBackup) { book=Read(path+".bak"); Recovered=true; }
                else
                {
                    book.pages.Add(new Page{title="新房间",data=JsonUtility.ToJson(Layout)});
                }
                ShowPage();
            }
            catch { Dispose(); throw; }
        }

        static Book Read(string source)
        {
            var raw=File.ReadAllText(source);
            var result=JsonUtility.FromJson<Book>(raw);
            if(result==null || result.version!=1 || result.pages==null ||
                result.index<0 || result.index>=result.pages.Count || JsonUtility.ToJson(result)!=raw)
                throw new InvalidDataException("草稿格式无效，已保留原文件");
            var check=ScriptableObject.CreateInstance<EclipseLayout>();
            try
            {
                foreach(var page in result.pages)
                {
                    if(page==null || string.IsNullOrWhiteSpace(page.title) || string.IsNullOrEmpty(page.data))
                        throw new InvalidDataException("草稿缺少内容");
                    check.atlas="";
                    check.teammates=Array.Empty<Vector2>();
                    check.reserves=Array.Empty<EclipseReserve>();
                    check.plan=new EclipsePlan();
                    JsonUtility.FromJsonOverwrite(page.data,check);
                    string canonical=JsonUtility.ToJson(check);
                    // Legacy pages have no plan, and earlier ones ended at posts or atlas.
                    string prior=canonical.Substring(0,canonical.LastIndexOf(",\"plan\":",StringComparison.Ordinal))+"}";
                    const string addition=",\"teammates\":[],\"reserves\":[]}";
                    string previous=page.data.Substring(0,page.data.Length-1);
                    const string options=",\"房间名\":\"\",\"房间类型\":\"战斗\",\"物件规则\":[]}}";
                    string p08=canonical.EndsWith(options,StringComparison.Ordinal)
                        ? canonical.Substring(0,canonical.Length-options.Length)+"}}" : canonical;
                    const string area=",\"区域\":[]}}";
                    string p07=p08.EndsWith(area,StringComparison.Ordinal)
                        ? p08.Substring(0,p08.Length-area.Length)+"}}" : p08;
                    if(canonical!=page.data && p08!=page.data && p07!=page.data && prior!=page.data && prior!=previous+addition &&
                        prior!=previous+",\"atlas\":\"\""+addition)
                        throw new InvalidDataException("草稿字段不完整");
                    page.data=canonical;
                    page.undo=new(); page.redo=new();
                }
            }
            finally { Object.DestroyImmediate(check); }
            return result;
        }

        void ShowPage()=>JsonUtility.FromJsonOverwrite(Current.data,Layout);

        public void Flush()
        {
            if(!Pending) return;
            var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            var data=JsonUtility.ToJson(book);
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                byte[] bytes=Encoding.UTF8.GetBytes(data);
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            if(File.Exists(path))
                File.Replace(temp,path,Recovered ? temp+".damaged" : path+".bak");
            else File.Move(temp,path);
            Pending=Recovered=false;
        }

        public void RestoreBackup()
        {
            var previous=Read(path+".bak");
            book=previous;
            ShowPage();
            Pending=true;
            Flush();
        }

        public void Add(string title,EclipseLayout source=null)
        {
            if(string.IsNullOrWhiteSpace(title)) throw new ArgumentException("请填写房间名称");
            var value=source ? source : ScriptableObject.CreateInstance<EclipseLayout>();
            try { book.pages.Add(new Page{title=title.Trim(),data=JsonUtility.ToJson(value)}); }
            finally { if(!source) Object.DestroyImmediate(value); }
            Switch(book.pages.Count-1);
        }

        public void Switch(int index)
        {
            if(index<0 || index>=book.pages.Count) throw new ArgumentOutOfRangeException(nameof(index));
            book.index=index;
            ShowPage();
            Pending=true;
            Flush();
        }

        public void Record()
        {
            Current.title=Title;
            string data=JsonUtility.ToJson(Layout);
            if(data==Current.data) return;
            Current.undo.Add(Current.data);
            if(Current.undo.Count>50) Current.undo.RemoveAt(0);
            Current.redo.Clear();
            Current.data=data;
            Pending=true;
        }

        public void History(bool redo)
        {
            var from=redo ? Current.redo : Current.undo;
            var to=redo ? Current.undo : Current.redo;
            if(from.Count==0) return;
            to.Add(Current.data);
            Current.data=from[from.Count-1];
            from.RemoveAt(from.Count-1);
            ShowPage();
            Pending=true;
            Flush();
        }

        public string Publish(string folder)
        {
            string data=EclipseLayoutFile.Export(Layout);
            var invalid=Path.GetInvalidFileNameChars();
            var label=new string(Title.Take(40).Select(c=>invalid.Contains(c) ? '_' : c).ToArray());
            Directory.CreateDirectory(folder);
            string output=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+label+".json");
            using(var file=new FileStream(output,FileMode.CreateNew,FileAccess.Write))
            using(var writer=new StreamWriter(file)) writer.Write(data);
            return output;
        }

        public void Dispose()
        {
            if(Layout) Object.DestroyImmediate(Layout);
        }
    }
}
