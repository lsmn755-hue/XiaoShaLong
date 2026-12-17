using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace TwinDragon {
    // Only the official Windows package can supply the executable. No search
    // in the current folder, user PATH, npm shims or user-supplied command lines.
    internal sealed class DragonAI {
        const string Family="OpenAI.Codex_2p2nqsd0c76g0";
        const string Exe=@"app\resources\codex.exe";
        const string DefaultModel="Codex 默认模型";
        const string PlainChat="--no-daemon -a never exec --ignore-user-config --skip-git-repo-check "+
            "--ephemeral --sandbox read-only --color never --json -c model_reasoning_effort=low "+
            "-c web_search=disabled -c project_doc_max_bytes=0 "+
            "--disable shell_tool --disable unified_exec --disable shell_snapshot --disable computer_use "+
            "--disable apps --disable hooks --disable plugins --disable memories --disable code_mode_host "+
            "--disable image_generation --disable view_image --disable multi_agent --disable browser_use "+
            "--disable remote_plugin --disable in_app_browser --disable skill_mcp_dependency_install "+
            "--disable in_app_local_automation --disable daemon_auto_start -";
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false);
        readonly object gate=new object();
        readonly List<Process> active=new List<Process>();
        volatile string model=DefaultModel;
        int epoch;
        internal string Model {get{return model;}}
        internal DragonAI(){}

        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackagesByPackageFamily(string family,ref uint count,IntPtr names,ref uint size,IntPtr buffer);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int GetPackagePathByFullName(string name,ref uint size,StringBuilder path);

        static bool ValidName(string name){
            return Regex.IsMatch(name,@"\AOpenAI\.Codex_\d+\.\d+\.\d+\.\d+_(x64|x86|arm64|neutral)__2p2nqsd0c76g0\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }
        static string Candidate(string root){
            if(String.IsNullOrEmpty(root)||!Path.IsPathRooted(root))return null;
            string path=Path.GetFullPath(root).TrimEnd('\\');
            if(!ValidName(Path.GetFileName(path)))return null;
            string program=Path.Combine(path,Exe);
            return File.Exists(program)?program:null;
        }
        static string Registered(){
            uint count=0,size=0;
            int result=GetPackagesByPackageFamily(Family,ref count,IntPtr.Zero,ref size,IntPtr.Zero);
            if(result!=122||count==0||count>100||size==0||size>65536)return null;
            IntPtr names=IntPtr.Zero,buffer=IntPtr.Zero;
            try{
                names=Marshal.AllocHGlobal(checked((int)count*IntPtr.Size));
                buffer=Marshal.AllocHGlobal(checked((int)size*2));
                if(GetPackagesByPackageFamily(Family,ref count,names,ref size,buffer)!=0)return null;
                for(int i=0;i<count;i++){
                    string full=Marshal.PtrToStringUni(Marshal.ReadIntPtr(names,i*IntPtr.Size));
                    if(!ValidName(full))continue;
                    uint len=0;
                    if(GetPackagePathByFullName(full,ref len,null)!=122||len==0||len>32768)continue;
                    var path=new StringBuilder((int)len);
                    if(GetPackagePathByFullName(full,ref len,path)!=0)continue;
                    string found=Candidate(path.ToString());
                    if(found!=null)return found;
                }
            }finally{
                if(names!=IntPtr.Zero)Marshal.FreeHGlobal(names);
                if(buffer!=IntPtr.Zero)Marshal.FreeHGlobal(buffer);
            }
            return null;
        }
        internal static string Locate(){
            try{string found=Registered();if(found!=null)return found;}catch{}
            try{
                string programs=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if(String.IsNullOrEmpty(programs)||!Path.IsPathRooted(programs))return null;
                string root=Path.Combine(programs,"WindowsApps");
                foreach(string name in new[]{"codex","ChatGPT"}){
                    foreach(var process in Process.GetProcessesByName(name))using(process){
                        try{
                            var d=new FileInfo(process.MainModule.FileName).Directory;
                            if(name=="codex")d=d.Parent;
                            if(d==null||d.Parent==null||d.Parent.Parent==null||
                                !String.Equals(d.Parent.Parent.FullName,root,StringComparison.OrdinalIgnoreCase))continue;
                            string found=Candidate(d.Parent.FullName);
                            if(found!=null)return found;
                        }catch{}
                    }
                }
                Version latest=new Version(0,0);
                string best=null;
                foreach(string dir in Directory.GetDirectories(root,"OpenAI.Codex_*__2p2nqsd0c76g0")){
                    string found=Candidate(dir);
                    if(found==null)continue;
                    Version ver;
                    if(Version.TryParse(Path.GetFileName(dir).Split('_')[1],out ver)&&ver>latest){
                        latest=ver;best=found;
                    }
                }
                return best;
            }catch{return null;}
        }

        internal sealed class Reply {
            internal string Text,ModelName,Error;
            internal bool ChatGPT;
            internal int Exit=-1;
            readonly JavaScriptSerializer json=new JavaScriptSerializer();
            static string Field(Dictionary<string,object> map,string key){
                object value;
                return map!=null&&map.TryGetValue(key,out value)?value as string:null;
            }
            internal void NoteError(string s){
                if(String.IsNullOrEmpty(s))return;
                if(Regex.IsMatch(s,"not logged in|unauthorized|invalid_grant|refresh_token|sign in again|401",RegexOptions.IgnoreCase))
                    Error="请先登录 ChatGPT，再重试。";
                else if(Regex.IsMatch(s,"usage.limit|quota|rate.limit|429",RegexOptions.IgnoreCase))
                    Error="当前额度或请求频率已达上限，请稍后重试。";
                else if(Regex.IsMatch(s,"unexpected argument|unknown feature|invalid value|unsupported value",RegexOptions.IgnoreCase))
                    Error="客户端版本与聊天参数不匹配，请更新 ChatGPT 客户端。";
                else if(Error==null&&Regex.IsMatch(s,"timed out|timeout|network|failed to connect|connection|stream disconnected",RegexOptions.IgnoreCase))
                    Error="暂时连不上 ChatGPT，请检查网络后重试。";
            }
            internal void ReadLine(string line,bool isError,bool chat){
                if(String.IsNullOrEmpty(line))return;
                lock(this){
                    if(!chat){
                        if(Regex.IsMatch(line.Trim(),@"\ALogged in (using|with) ChatGPT(?:\s|$)",RegexOptions.IgnoreCase))
                            ChatGPT=true;
                        return;
                    }
                    if(isError){NoteError(line);return;}
                    if(line.Length>1048576)return;
                    try{
                        var obj=json.DeserializeObject(line) as Dictionary<string,object>;
                        string type=Field(obj,"type");
                        if(type=="item.completed"){
                            object item;
                            if(!obj.TryGetValue("item",out item))return;
                            var message=item as Dictionary<string,object>;
                            if(Field(message,"type")=="agent_message"&&Field(message,"phase")!="commentary"){
                                string text=Field(message,"text");
                                if(!String.IsNullOrWhiteSpace(text))Text=text.Trim();
                            }
                        }else if(type=="error"||type=="turn.failed"){
                            NoteError(line);
                            if(type=="turn.failed")Text=null;
                        }else if(type=="thread.started"||type=="turn.started"||type=="turn.completed"||type=="session.configured"){
                            string name=Field(obj,"model")??Field(obj,"model_slug")??Field(obj,"model_id");
                            if(name!=null&&Regex.IsMatch(name,@"\A[A-Za-z0-9][A-Za-z0-9 ._:/-]{0,74}\z"))ModelName=name;
                        }
                    }catch(ArgumentException){}catch(InvalidOperationException){}
                }
            }
        }

        // Enclose exec in a Windows job so a cancelled request cannot leave
        // behind a CLI helper. Login is separate so the user's browser is safe.
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
        static extern IntPtr CreateJobObject(IntPtr security,string name);
        [DllImport("kernel32.dll")]static extern bool SetInformationJobObject(IntPtr job,int info,IntPtr data,uint size);
        [DllImport("kernel32.dll")]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        static IntPtr OwnTree(Process p){
            IntPtr handle=CreateJobObject(IntPtr.Zero,null);
            if(handle==IntPtr.Zero)return IntPtr.Zero;
            int length=IntPtr.Size==8?144:112;
            IntPtr block=Marshal.AllocHGlobal(length);
            try{
                Marshal.Copy(new byte[length],0,block,length);
                Marshal.WriteInt32(block,16,0x2000); // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                if(SetInformationJobObject(handle,9,block,(uint)length)&&AssignProcessToJobObject(handle,p.Handle))return handle;
            }catch{}finally{Marshal.FreeHGlobal(block);}
            CloseHandle(handle);
            return IntPtr.Zero;
        }
        static void Stop(Process p){
            try{if(!p.HasExited)p.Kill();}catch{}
        }
        internal void Cancel(){
            Process[] running;
            lock(gate){epoch++;running=active.ToArray();}
            foreach(var p in running)Stop(p);
        }
        void Check(int token){
            if(Volatile.Read(ref epoch)!=token)throw new InvalidOperationException("已取消。");
        }
        static ProcessStartInfo Settings(string path,string args,string folder){
            var info=new ProcessStartInfo(path,args){
                WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,
                WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,
                RedirectStandardOutput=true,RedirectStandardError=true,
                StandardErrorEncoding=Utf8,StandardOutputEncoding=Utf8
            };
            // Preserve the Windows sign-in environment and system proxy.
            // Never pass API-key or custom provider overrides to the CLI.
            var env=info.EnvironmentVariables;
            var keys=new string[env.Count];env.Keys.CopyTo(keys,0);
            foreach(string key in keys){
                if(Regex.IsMatch(key,@"^(OPENAI_|CODEX_|MCP_|ANTHROPIC_|RUST_|NODE_|AZURE_OPENAI_|BROWSER$)",RegexOptions.IgnoreCase))env.Remove(key);
            }
            env["PATH"]=Path.GetDirectoryName(path)+";"+Environment.SystemDirectory+";"+Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            env["NO_COLOR"]="1";
            return info;
        }
        Reply Run(string path,string args,string input,int milliseconds,int token){
            Check(token);
            string folder=Path.Combine(Path.GetTempPath(),"TwinDragon-"+Guid.NewGuid().ToString("N"));
            var reply=new Reply();
            var outputClosed=new ManualResetEventSlim();
            var errorClosed=new ManualResetEventSlim();
            bool chat=input!=null;
            IntPtr job=IntPtr.Zero;
            using(var p=new Process()){
                try{
                    Directory.CreateDirectory(folder);
                    p.StartInfo=Settings(path,args,folder);
                    p.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){
                        if(e.Data==null)outputClosed.Set();
                        else try{reply.ReadLine(e.Data,false,chat);}catch{}
                    };
                    p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){
                        if(e.Data==null)errorClosed.Set();
                        else try{reply.ReadLine(e.Data,true,chat);}catch{}
                    };
                    Check(token);
                    if(!p.Start())throw new IOException();
                    lock(gate){Check(token);active.Add(p);}
                    if(chat)job=OwnTree(p);
                    p.BeginOutputReadLine();p.BeginErrorReadLine();
                    if(chat){
                        var raw=p.StandardInput.BaseStream;
                        ThreadPool.QueueUserWorkItem(delegate(object ignored){
                            try{
                                byte[] bytes=Utf8.GetBytes(input);
                                raw.Write(bytes,0,bytes.Length);raw.Flush();
                            }catch{}finally{try{raw.Close();}catch{}}
                        });
                    }else p.StandardInput.Close();
                    if(!p.WaitForExit(milliseconds)){
                        Stop(p);
                        throw new TimeoutException();
                    }
                    reply.Exit=p.ExitCode;
                    if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}
                    outputClosed.Wait(1800);errorClosed.Wait(1800);
                    Check(token);
                    return reply;
                }finally{
                    Stop(p);
                    if(job!=IntPtr.Zero)CloseHandle(job);
                    lock(gate)active.Remove(p);
                    try{Directory.Delete(folder,false);}catch{}
                }
            }
        }
        static bool Ready(Reply response){return response.Exit==0&&response.ChatGPT;}
        internal string Status(){
            int token=Volatile.Read(ref epoch);
            string path=Locate();if(path==null)return "missing";
            try{return Ready(Run(path,"login status",null,10000,token))?"ready":"login";}
            catch{return "missing";}
        }
        internal bool Login(){
            int token=Volatile.Read(ref epoch);
            string path=Locate();if(path==null)return false;
            try{
                if(Ready(Run(path,"login status",null,10000,token)))return true;
                if(Run(path,"login",null,240000,token).Exit!=0)return false;
                return Ready(Run(path,"login status",null,10000,token));
            }catch{return false;}
        }
        internal string Ask(string prompt){
            int token=Volatile.Read(ref epoch);
            if(String.IsNullOrWhiteSpace(prompt))throw new InvalidOperationException("请输入想说的话。");
            string path=Locate();
            if(path==null)throw new InvalidOperationException("未找到 ChatGPT 客户端，请先安装或更新。");
            Reply response;
            try{
                if(!Ready(Run(path,"login status",null,10000,token)))
                    throw new InvalidOperationException("请先登录 ChatGPT，再重试。");
                response=Run(path,PlainChat,prompt,120000,token);
            }catch(TimeoutException){
                throw new InvalidOperationException("等待 ChatGPT 回复超时，请稍后重试。");
            }catch(InvalidOperationException ex){
                Check(token);
                if(ex.Message=="请先登录 ChatGPT，再重试。")throw;
                throw new InvalidOperationException("无法启动 ChatGPT 对话，请稍后再试。");
            }catch{
                Check(token);
                throw new InvalidOperationException("暂时无法连接 ChatGPT 客户端，请检查安装和登录状态。");
            }
            Check(token);
            if(response.Exit!=0||String.IsNullOrWhiteSpace(response.Text))
                throw new InvalidOperationException(response.Error??"ChatGPT 没有返回有效回复，请稍后重试。");
            model=response.ModelName??DefaultModel;
            return response.Text;
        }
    }
}
