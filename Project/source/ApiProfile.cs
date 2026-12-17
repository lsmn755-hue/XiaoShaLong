using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace TwinDragon {
    // Credentials never travel through preferences, clipboard helpers, CLI or notebook.
    internal sealed class ApiProfile {
        internal const string OpenAIModel="gpt-6.1-terra",DeepSeekModel="deepseek-flash";
        internal const int Count=4;
        internal readonly string Endpoint,Model,Key;
        internal readonly bool ShareMemory;
        internal readonly int Slot;
        static readonly string[] Presets={
            "https://api.openai.com/v1/chat/completions",
            "https://api.deepseek.com/chat/completions",
            "http://127.0.0.1:11434/v1/chat/completions"
        };
        static readonly string[] Labels={"OpenAI","DeepSeek","Ollama","自定义"};
        internal string Name{get{return Labels[Slot];}}
        internal string Host{get{return new Uri(Endpoint).Authority;}}
        ApiProfile(string endpoint,string model,string key,bool share,int slot){
            Endpoint=endpoint;Model=model;Key=key;ShareMemory=share;Slot=slot;
        }
        internal static ApiProfile Create(string address,string model,string key,bool share,int slot){
            if(slot<0||slot>=Count)throw new InvalidOperationException("请选择 API 服务。");
            address=(address??"").Trim();model=(model??"").Trim();key=(key??"").Trim();
            Uri u;
            if(address.Length>1024||!Regex.IsMatch(address,@"\Ahttps?://[A-Za-z0-9._:\[\]-]+(?:/[A-Za-z0-9._~/-]*)?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)
               ||!Uri.TryCreate(address,UriKind.Absolute,out u)||!u.IsWellFormedOriginalString()
               ||String.IsNullOrEmpty(u.Host)||u.Port<=0||u.HostNameType==UriHostNameType.Unknown
               ||address.Contains("/../")||address.Contains("/./")||address.EndsWith("/..")||address.EndsWith("/."))
                throw new InvalidOperationException("请输入完整的 API 地址。请勿附带账号、密钥、查询参数或锚点。");
            bool local=u.IsLoopback&&(u.Host=="127.0.0.1"||u.Host=="[::1]"||u.Host=="localhost");
            if(u.Scheme!="https"&&!(u.Scheme=="http"&&local))
                throw new InvalidOperationException("远程服务须使用 HTTPS。只有本机回环地址可使用 HTTP。");
            string endpoint=u.AbsoluteUri.TrimEnd('/');
            if(!endpoint.EndsWith("/chat/completions",StringComparison.Ordinal)){
                if(endpoint.EndsWith("/responses",StringComparison.OrdinalIgnoreCase)||endpoint.EndsWith("/messages",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("请使用兼容 Chat Completions 的地址。");
                endpoint+="/chat/completions";
            }
            if(endpoint.Length>1024)throw new InvalidOperationException("接口地址太长。");
            if(slot<Presets.Length&&!String.Equals(endpoint,Presets[slot],StringComparison.Ordinal))
                throw new InvalidOperationException("预设地址与服务不匹配。如需其他地址，请选择自定义。");
            if(!Regex.IsMatch(model,@"\A[A-Za-z0-9_][A-Za-z0-9.:/@_+\-]{0,191}\z")||Notebook.Sensitive(model))
                throw new InvalidOperationException("请填写服务商提供的模型 ID，不能包含空格或密钥。");
            if(String.IsNullOrEmpty(key)&&!local)throw new InvalidOperationException("请填入这个服务的 API Key。");
            if(!Regex.IsMatch(key,@"\A[!-~]{0,4096}\z"))
                throw new InvalidOperationException("密钥格式有误，请直接粘贴密钥，不要加 Bearer 或空格。");
            if(Notebook.Sensitive(address)||(key.Length>=8&&(model.Contains(key)||address.Contains(key))))
                throw new InvalidOperationException("密钥只能填在专门的 API Key 输入框里。");
            return new ApiProfile(endpoint,model,key,share,slot);
        }
    }

    // The entire routing tuple is authenticated together so that an edited URL
    // cannot receive a saved key. Only ciphertext ever reaches the staging file.
    internal sealed class ApiVault {
        static readonly byte[] Purpose=Encoding.UTF8.GetBytes("TwinDragon/API/v1");
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        const int Magic=0x31415054;
        readonly string folder,path;
        ApiProfile[] profiles=new ApiProfile[ApiProfile.Count];
        byte[] previous;
        internal string Warning {get;private set;}
        internal ApiVault(string directory){
            folder=directory;Warning="";
            if(String.IsNullOrWhiteSpace(folder)){Warning="无法读取本机配置目录，暂时不能保存 API。";return;}
            path=Path.Combine(directory,"api.v1.bin");
            byte[] plain=null;
            try{
                var f=new FileInfo(path);if(!f.Exists)return;
                if(f.Length<1||f.Length>65536)throw new InvalidDataException();
                previous=File.ReadAllBytes(path);
                plain=ProtectedData.Unprotect(previous,Purpose,DataProtectionScope.CurrentUser);
                var loaded=new ApiProfile[ApiProfile.Count];
                using(var r=new BinaryReader(new MemoryStream(plain,false),Utf8)){
                    if(r.ReadInt32()!=Magic)throw new InvalidDataException();
                    for(int i=0;i<loaded.Length;i++)if(r.ReadBoolean())
                        loaded[i]=ApiProfile.Create(r.ReadString(),r.ReadString(),r.ReadString(),r.ReadBoolean(),i);
                    if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
                }
                profiles=loaded;
            }catch{Warning="当前 Windows 用户无法读取 API 配置。已保留原文件，请检查 api.v1.bin。";}
            finally{if(plain!=null)Array.Clear(plain,0,plain.Length);}
        }
        internal ApiProfile Get(int slot){return slot<0||slot>=profiles.Length?null:profiles[slot];}
        internal bool ContainsSecret(string text){
            if(String.IsNullOrEmpty(text))return false;
            foreach(var p in profiles)if(p!=null&&p.Key.Length>=8&&text.Contains(p.Key))return true;
            return false;
        }
        internal string Put(ApiProfile p){return Change(p.Slot,p);}
        internal string Remove(int slot){return Change(slot,null);}
        bool Unchanged(){
            var f=new FileInfo(path);
            if(!f.Exists)return previous==null;
            if(previous==null||f.Length!=previous.Length||(f.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            byte[] bytes=File.ReadAllBytes(path);
            if(bytes.Length!=previous.Length)return false;
            for(int i=0;i<bytes.Length;i++)if(bytes[i]!=previous[i])return false;
            return true;
        }
        string Change(int slot,ApiProfile profile){
            if(!String.IsNullOrEmpty(Warning))return Warning;
            if(slot<0||slot>=profiles.Length)return "无效服务。";
            string temp=null;
            try{
                var next=(ApiProfile[])profiles.Clone();
                next[slot]=profile;
                Directory.CreateDirectory(folder);
                if(!Unchanged())return "API 文件已在别处更改，请重启桌宠后再试。";
                if(!Array.Exists(next,p=>p!=null)){
                    if(previous!=null)File.Delete(path);
                    profiles=next;previous=null;return null;
                }
                byte[] cipher;
                using(var buf=new MemoryStream()){
                    try{
                        using(var w=new BinaryWriter(buf,Utf8,true)){
                            w.Write(Magic);
                            foreach(var p in next){
                                w.Write(p!=null);
                                if(p!=null){w.Write(p.Endpoint);w.Write(p.Model);w.Write(p.Key);w.Write(p.ShareMemory);}
                            }
                        }
                        byte[] data=buf.ToArray();
                        try{cipher=ProtectedData.Protect(data,Purpose,DataProtectionScope.CurrentUser);}
                        finally{Array.Clear(data,0,data.Length);}
                    }finally{Array.Clear(buf.GetBuffer(),0,buf.Capacity);}
                }
                temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    s.Write(cipher,0,cipher.Length);s.Flush(true);
                }
                if(previous==null)File.Move(temp,path);else File.Replace(temp,path,null);
                temp=null;profiles=next;previous=cipher;return null;
            }catch{return "无法保存 API 配置。请检查当前 Windows 账户和文件夹写入权限。";}
            finally{if(temp!=null)try{File.Delete(temp);}catch{}}
        }
    }
}
