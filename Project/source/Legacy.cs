using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Windows;
using Microsoft.Win32;
using Obj=System.Collections.Generic.Dictionary<string,object>;

namespace TwinDragon {
    // Explicit, one-file import. No directory scanning or network client.
    internal static class Legacy {
        const int Limit=12*1024*1024;
        const string Title="导入旧存档";
        static readonly Encoding UTF=new UTF8Encoding(false,true);
        static readonly Regex Credential=new Regex(
            @"(?i)(?:\b(?:keys?|token|secret|password|authorization|cookie|api[_ -]?key|access[_ -]?token|refresh[_ -]?token)\b[""']?\s*[:=：]|Bearer\s+\S+|sk-[a-z\d_-]{7,}|-----BEGIN|密钥|密码|验证码|令牌|eyJ[a-z0-9_-]{10,}\.)",
            RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(150));
        static object Find(Obj map,params string[] names){
            foreach(var key in names)
                foreach(var pair in map)if(string.Equals(key,pair.Key,StringComparison.OrdinalIgnoreCase))return pair.Value;
            return null;
        }
        static string Clean(string s){return (s??"").Replace("\0","").Trim();}
        internal sealed class Plan {
            internal readonly List<Line> Lines=new List<Line>();
            internal readonly List<string> Notes=new List<string>();
            internal int Skipped,Duplicates;
            readonly HashSet<string> unique=new HashSet<string>(StringComparer.Ordinal);
            int chars,room,slots;
            readonly DateTime fallback;
            internal Plan(Notebook book){
                foreach(Line l in book.Lines){unique.Add(l.Role+"\0"+Clean(l.Text));chars+=l.Text.Length;}
                foreach(string n in book.Notes)unique.Add("note\0"+Clean(n));
                room=4096-book.Lines.Count;slots=100-book.Notes.Count;
                fallback=DateTime.Now;
            }
            internal int Total{get{return Lines.Count+Notes.Count;}}
            void Keep(string role,string text,object stamp=null) {
                text=Clean(text);
                if(text.Length==0||text.Length>65536||Notebook.Sensitive(text)||Credential.IsMatch(text)){
                    Skipped++;return;
                }
                if(!unique.Add(role+"\0"+text)){Duplicates++;return;}
                if(role=="note"){
                    if(Notes.Count>=slots||text.Length>512){Skipped++;return;}
                    Notes.Add(text);return;
                }
                if(Lines.Count>=room||chars+text.Length>1048576){Skipped++;return;}
                chars+=text.Length;
                DateTime when=fallback;
                if(stamp is DateTime)when=((DateTime)stamp).ToLocalTime();
                else if(stamp is string){
                    DateTime value;
                    if(DateTime.TryParse((string)stamp,CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal,out value))when=value.ToLocalTime();
                }
                if(when.Year<1980||when>fallback.AddDays(1))when=fallback;
                Lines.Add(new Line(role,text,when));
            }
            internal void Row(object item) {
                var map=item as Obj;
                if(map==null){Skipped++;return;}
                string role=Clean(Find(map,"role") as string).ToLowerInvariant();
                if(role!="assistant"&&role!="user"&&role!="local"){Skipped++;return;}
                Keep(role,Find(map,"text","content") as string,Find(map,"when","time","timestamp","created_at"));
            }
            void Facts(object value){
                if(value==null)return;
                if(value is string){
                    var pieces=((string)value).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
                    foreach(string piece in pieces)Keep("note",piece);
                    return;
                }
                var arr=value as object[];
                if(arr==null){Skipped++;return;}
                foreach(var a in arr){
                    var map=a as Obj;
                    string note=map==null?a as string:Find(map,"text","content") as string;
                    Keep("note",note);
                }
            }
            void Bucket(Obj obj) {
                foreach(string field in new[]{"Log","Messages","Recent","Lines","History","Turns","Chat","ChatLog"}){
                    var arr=Find(obj,field) as object[];
                    if(arr!=null)foreach(object row in arr)Row(row);
                }
                foreach(string field in new[]{"Notes","Memories","Facts","LongTerm","Memory","Summary","Pinned","LongMemory"})
                    Facts(Find(obj,field));
            }
            internal void Document(object json,bool encrypted) {
                var map=json as Obj;
                var arr=json as object[];
                if(!encrypted && arr!=null){foreach(object row in arr)Row(row);return;}
                if(map==null)throw new InvalidDataException();
                if(encrypted){
                    if(!(Find(map,"Log") is object[])&&!(Find(map,"Books") is object[]))throw new InvalidDataException();
                    if(Find(map,"Provider","MemoryVersion","Models","Books")==null)throw new InvalidDataException();
                    // Never transfer provider, Keys, profile paths, position, credentials or other settings.
                }else{
                    foreach(string k in map.Keys)
                        if(!Regex.IsMatch(k,@"\A(?:log|messages|lines|history|notes|memories|version|title|created_at|exported_at)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
                            throw new InvalidDataException();
                }
                Bucket(map);
                if(!encrypted)return;
                var books=Find(map,"Books") as object[];
                if(books!=null)foreach(var item in books)if(item is Obj)Bucket((Obj)item);
            }
            internal void Plain(string s){
                int at=s.IndexOfAny(new[]{':','：'});
                if(at<1||at>15)throw new InvalidDataException();
                string role=s.Substring(0,at).Trim().ToLowerInvariant();
                switch(role){
                    case "我":case "用户":case "user":role="user";break;
                    case "助手":case "小傻龙":case "assistant":role="assistant";break;
                    case "本地":case "local":role="local";break;
                    case "记忆":case "note":role="note";break;
                    default:throw new InvalidDataException();
                }
                Keep(role,s.Substring(at+1));
            }
            internal void Apply(Notebook book){
                foreach(Line l in Lines)book.Add(l.Role,l.Text,l.When);
                foreach(string n in Notes)book.Remember(n);
                book.Save();
            }
        }
        internal static Plan Scan(string filename,Notebook book){
            string ext=Path.GetExtension(filename).ToLowerInvariant();
            bool dat=ext==".dat";
            if(dat&&!string.Equals(Path.GetFileName(filename),"preferences.dat",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
            if(!dat&&ext!=".json"&&ext!=".jsonl"&&ext!=".txt")throw new InvalidDataException();
            string text;
            using(var file=new FileStream(filename,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(file.Length==0||file.Length>Limit)throw new InvalidDataException();
                using(var sr=new StreamReader(file,UTF,true))text=sr.ReadToEnd();
            }
            if(dat){
                byte[] raw=ProtectedData.Unprotect(Convert.FromBase64String(text.Trim()),null,DataProtectionScope.CurrentUser);
                try{text=UTF.GetString(raw);}finally{Array.Clear(raw,0,raw.Length);}
            }
            if(text.IndexOf('\0')>=0||text.IndexOf("\"__type\"",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidDataException();
            var plan=new Plan(book);
            var json=new JavaScriptSerializer{RecursionLimit=24,MaxJsonLength=Limit};
            if(dat||ext==".json")plan.Document(json.DeserializeObject(text),dat);
            else using(var reader=new StringReader(text)){
                string line;
                while((line=reader.ReadLine())!=null){
                    line=line.Trim();if(line=="")continue;
                    if(ext==".jsonl")plan.Row(json.DeserializeObject(line));
                    else plan.Plain(line);
                }
            }
            return plan;
        }
        internal static bool Import(Window owner,Notebook book){
            try{
                var dlg=new OpenFileDialog{Title=Title,Multiselect=false,CheckFileExists=true,AddExtension=false,
                    Filter="小傻龙旧存档或聊天记录|preferences.dat;*.json;*.jsonl;*.txt|旧版加密存档|preferences.dat|聊天记录|*.json;*.jsonl;*.txt"};
                string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"XiaoShaLong");
                foreach(string version in new[]{"v5","v4","v3"}){
                    var dir=Path.Combine(root,version);
                    if(File.Exists(Path.Combine(dir,"preferences.dat"))){dlg.InitialDirectory=dir;break;}
                }
                if(dlg.ShowDialog(owner)!=true)return false;
                var plan=Scan(dlg.FileName,book);
                string stats="识别到 "+plan.Lines.Count+" 条新消息、"+plan.Notes.Count+" 条新记忆。\n"+
                    "已跳过 "+plan.Duplicates+" 条重复内容，另有 "+plan.Skipped+" 条因格式、隐私或容量限制被忽略。";
                if(plan.Total==0){
                    MessageBox.Show(owner,stats+"\n没有可合并的内容，当前存档未改变。",Title);return false;
                }
                if(MessageBox.Show(owner,stats+"\n\n只在本机合并，不导入账号或密钥，不修改原文件。旧版各模式会合并到同一本地记录。缺少日期的消息会使用导入时间。\n\n确认导入？",
                        Title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
                plan.Apply(book);
                if(!String.IsNullOrEmpty(book.Warning))MessageBox.Show(owner,"已在当前会话中合并。"+book.Warning,Title);
                else MessageBox.Show(owner,"已合并到本机存档。",Title);
                return true;
            }catch(Exception){
                MessageBox.Show(owner,"未能完成导入。请在原 Windows 账户下选择旧版 preferences.dat，或选择包含 role 和 content 的 JSON、JSONL 聊天记录。文本文件需逐行标注“用户：”“助手：”或“记忆：”。文件不得超过 12 MB。原文件未修改。",Title);
                return false;
            }
        }
    }
}
