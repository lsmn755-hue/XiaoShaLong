using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace TwinDragon {
    sealed partial class ChatDesk {
        // Drive the same handlers as a real send, without opening a window.
        internal void ExerciseEditor(string line,bool test){
            Detect();
            if(test)TestConnection();
            else{editor.Text=line;Send();}
            if(!busy)throw new InvalidDataException("Expected an API request");
        }
        internal bool WaitForReply(){
            var frame=new DispatcherFrame();
            var until=DateTime.UtcNow.AddSeconds(7);
            var pump=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(15)};
            pump.Tick+=delegate{if(!busy||DateTime.UtcNow>=until)frame.Continue=false;};
            pump.Start();try{Dispatcher.PushFrame(frame);}finally{pump.Stop();}
            return !busy;
        }
        internal bool ApiReady{get{return verified==pet.CurrentApi&&verified!=null&&state=="ready";}}
        internal bool DraftRestored(string original){return editor.Text==original&&state=="api-failed";}
    }
    sealed partial class Companion {
        void VerifyApiFlow(string dir){
            var folder=Path.Combine(dir,"ChatApi-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var prev=SynchronizationContext.Current;
            int savedRoute=route;string oldHome=homeDir;var oldVault=connections;
            var server=new TcpListener(IPAddress.Loopback,0);
            ChatDesk chat=null;
            try{
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
                homeDir=folder;connections=null;
                server.Start(2);
                string addr="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/v1";
                var book=new Notebook(folder);
                const string note="PINNED-CONTEXT",previous="PRIOR-CONTEXT";
                book.Remember(note);book.Add("user",previous);
                chat=new ChatDesk(this,book);
                for(int step=0;step<4;step++){
                    bool share=step>0,test=step==2,fail=step==3;
                    var api=ApiProfile.Create(addr,"demo-model",FakeApiKey,share,3);
                    Require(Connections.Put(api)==null&&ChooseRoute(3),"configure mock API");
                    route=AccountRoute;connections=null;
                    var settings=File.ReadAllLines(Path.Combine(folder,"options.txt"));
                    Require(!String.Join("",settings).Contains(FakeApiKey),"secret in preferences");
                    ReadRoute(settings);
                    Require(CurrentApi!=null&&CurrentApi.ShareMemory==share&&CurrentApi.Slot==3,"restore selected provider");
                    int count=book.Lines.Count;
                    string prompt="请陪我庆祝今天学会了写代码。"+step;
                    chat.ExerciseEditor(prompt,test);
                    Require(server.Server.Poll(4500000,System.Net.Sockets.SelectMode.SelectRead),"chat API request missing");
                    using(var peer=server.AcceptTcpClient())
                    using(var wire=peer.GetStream()){
                        string raw=ReadMockRequest(wire,true);
                        var payload=(Dictionary<string,object>)new JavaScriptSerializer().DeserializeObject(raw);
                        var msgs=(object[])payload["messages"];
                        string sys=(string)((Dictionary<string,object>)msgs[0])["content"];
                        string user=(string)((Dictionary<string,object>)msgs[1])["content"];
                        Require(sys.Contains("小傻龙")&&!sys.Contains(note)&&!sys.Contains(previous),"history in instructions");
                        Require(!raw.Contains(FakeApiKey),"secret entered prompt");
                        Require(user.Contains(note)==(share&&!test)&&user.Contains(previous)==(share&&!test),"memory scope");
                        Require(test?!user.Contains(prompt):user.Contains(prompt),"current message");
                        string result=fail?"{\"error\":\"no\"}":"{\"choices\":[{\"message\":{\"content\":\"一起庆祝！\\n[mood:happy]\"}}]}";
                        MockWrite(wire,"HTTP/1.1 "+(fail?"401 Unauthorized":"200 OK")+"\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: "+Encoding.UTF8.GetByteCount(result)+"\r\n\r\n"+result);
                    }
                    Require(chat.WaitForReply(),"mock chat response deadline");
                    Require(book.Lines.Count==count+(test||fail?0:2),"save exactly one completed turn");
                    if(fail)Require(chat.DraftRestored(prompt),"failed reply must restore unsent draft");
                    else{
                        Require(chat.ApiReady,"chat status");
                        if(!test)Require(book.Lines[count].Text==prompt&&book.Lines[count+1].Text=="一起庆祝！","message and mood tag");
                        Require(ActingKey=="happy","emotion response");
                        StopAct();
                    }
                }
                SelectLocal();Require(LocalOnly&&CurrentApi==null,"offline isolation");
                ReadRoute(new[]{"chatgpt","on","act"});Require(!UsingApi&&!LocalOnly,"older preferences");
                ReadRoute(new[]{"local","off","quiet"});Require(LocalOnly&&!UsingApi,"older offline preferences");
                Console.WriteLine("Chat editor, routing, memory consent, no-history test, reactions and failed draft passed.");
            }finally{
                server.Stop();
                if(chat!=null)chat.Shut();
                homeDir=oldHome;connections=oldVault;route=savedRoute;
                SynchronizationContext.SetSynchronizationContext(prev);
                foreach(string name in new[]{"api.v1.bin","options.txt","notebook.v1.bin","notebook.v1.bin.bak"})
                    File.Delete(Path.Combine(folder,name));
                Directory.Delete(folder);
            }
        }
    }
}
