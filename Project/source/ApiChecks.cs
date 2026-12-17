using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TwinDragon {
    sealed partial class Companion {
        // No actual profiles, credentials or chat history are used by these tests.
        const string FakeApiKey="regression-only-4135dbe4";
        static void InvalidProfile(string endpoint,string key,int slot){
            try{ApiProfile.Create(endpoint,"test-model",key,false,slot);}
            catch(InvalidOperationException e){
                Require(!e.Message.Contains(FakeApiKey),"API validation leaked credentials");
                return;
            }
            throw new InvalidDataException("Invalid profile was accepted");
        }
        static void CheckApiProfiles(string tempDir){
            const string host="https://provider.example/v1";
            foreach(string bad in new[]{"http://provider.example/v1","http://localhost.example/v1",
                "http://127.0.0.1@provider.example/v1","https://abc:pass@provider.example/v1",
                host+"?key="+FakeApiKey,host+"#fragment","file:///c:/invalid","ftp://provider.example/v1"})
                InvalidProfile(bad,FakeApiKey,3);
            InvalidProfile(host,"",3);
            InvalidProfile(host,FakeApiKey,0);
            InvalidProfile(host,FakeApiKey,1);
            InvalidProfile(host,FakeApiKey+"\r\nX-Fake: injected",3);
            var config=new[]{
                ApiProfile.Create("https://api.openai.com/v1","test-openai",FakeApiKey+"-openai",false,0),
                ApiProfile.Create("https://api.deepseek.com","test-deepseek",FakeApiKey+"-deepseek",true,1),
                ApiProfile.Create("http://127.0.0.1:11434/v1","qwen3:8b","",false,2),
                ApiProfile.Create(host+"/chat/completions","model-a",FakeApiKey+"-custom",false,3)
            };
            Require(config[0].Endpoint=="https://api.openai.com/v1/chat/completions","OpenAI path");
            Require(config[1].Endpoint=="https://api.deepseek.com/chat/completions","DeepSeek path");
            Require(config[3].Endpoint==host+"/chat/completions","Duplicated completion path");
            var folder=Path.Combine(tempDir,"Api-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"api.v1.bin");
            try{
                var store=new ApiVault(folder);
                foreach(var p in config){
                    Require(store.Get(p.Slot)==null,"Slots must start empty");
                    Require(store.Put(p)==null,"Unable to save API profile");
                }
                var raw=File.ReadAllBytes(file);
                Require(raw.Length>0&&!Encoding.UTF8.GetString(raw).Contains(FakeApiKey)
                    &&!Encoding.Unicode.GetString(raw).Contains(FakeApiKey),"Plaintext in API file");
                var fresh=new ApiVault(folder);
                Require(String.IsNullOrEmpty(fresh.Warning),"Error reopening API settings");
                foreach(var expected in config){
                    var actual=fresh.Get(expected.Slot);
                    Require(actual!=null&&actual.Slot==expected.Slot&&actual.Model==expected.Model&&
                        actual.Key==expected.Key&&actual.ShareMemory==expected.ShareMemory&&
                        actual.Endpoint==expected.Endpoint,"API settings crossed between slots");
                }
                Require(fresh.Remove(1)==null,"Unable to forget a provider");
                fresh=new ApiVault(folder);
                Require(fresh.Get(1)==null&&fresh.Get(0).Key==config[0].Key&&fresh.Get(3).Key==config[3].Key,
                    "Removing a profile affected other providers");
                File.WriteAllBytes(file,new byte[]{2,3,4,5});
                var broken=new ApiVault(folder);
                Require(!String.IsNullOrEmpty(broken.Warning)&&broken.Get(0)==null,"Invalid profile data");
            }finally{
                File.Delete(file);
                Directory.Delete(folder);
            }
        }

        static void MockWrite(Stream socket,string text){
            byte[] bytes=Encoding.UTF8.GetBytes(text);
            socket.Write(bytes,0,bytes.Length);
        }
        static string ReadMockRequest(NetworkStream socket,bool auth){
            socket.ReadTimeout=3500;socket.WriteTimeout=3500;
            var header=new StringBuilder();int tail=0;
            while(tail!=0x0d0a0d0a){
                int b=socket.ReadByte();
                Require(b>=0&&header.Length<16384,"Invalid HTTP request");
                tail=(tail<<8)|b;header.Append((char)b);
            }
            string fields=header.ToString();
            Require(fields.StartsWith("POST /v1/chat/completions HTTP/"),"Unexpected API method or path");
            var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string line in fields.Split('\n')){
                int k=line.IndexOf(':');
                if(k>0)headers[line.Substring(0,k)]=line.Substring(k+1).Trim();
            }
            Require(auth?headers.ContainsKey("Authorization")&&headers["Authorization"]=="Bearer "+FakeApiKey:
                !headers.ContainsKey("Authorization"),"Invalid bearer header");
            if(headers.ContainsKey("Expect"))MockWrite(socket,"HTTP/1.1 100 Continue\r\n\r\n");
            int n=int.Parse(headers["Content-Length"],CultureInfo.InvariantCulture);
            Require(n>0&&n<=65536,"Invalid payload length");
            byte[] data=new byte[n];
            for(int pos=0;pos<n;){
                int read=socket.Read(data,pos,n-pos);
                Require(read>0,"Incomplete UTF-8 request");pos+=read;
            }
            return new UTF8Encoding(false,true).GetString(data);
        }
        // Server and redirect target are short-lived IPv4 loopback listeners.
        // Even if a redirect is followed in a future regression it stays local.
        static void CheckApiRequest(string scenario){
            var server=new TcpListener(IPAddress.Loopback,0);
            var sink=new TcpListener(IPAddress.Loopback,0);
            bool auth=scenario!="no-key";
            const string system="SYSTEM-123",user="你好，龙！\n第二行",reply="收到啦！";
            string answer=null;Exception failed=null;
            using(var cancel=new CancellationTokenSource()){
                Thread client=null;
                try{
                    server.Start(1);sink.Start(1);
                    string addr="http://127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port+"/v1";
                    var p=ApiProfile.Create(addr,"demo-model",auth?FakeApiKey:"",false,3);
                    cancel.CancelAfter(8500);
                    client=new Thread(new ThreadStart(delegate{
                        try{answer=ApiClient.Ask(p,system,user,cancel.Token,false);}
                        catch(Exception e){failed=e;}
                    })){IsBackground=true};
                    client.Start();
                    Require(server.Server.Poll(4500000,System.Net.Sockets.SelectMode.SelectRead),"Mock API did not receive a request");
                    using(var peer=server.AcceptTcpClient())
                    using(var wire=peer.GetStream()){
                        string text=ReadMockRequest(wire,auth);
                        Require(!text.Contains(FakeApiKey),"API key in JSON");
                        var obj=new JavaScriptSerializer().DeserializeObject(text) as Dictionary<string,object>;
                        var msgs=(object[])obj["messages"];
                        var first=(Dictionary<string,object>)msgs[0];
                        var last=(Dictionary<string,object>)msgs[1];
                        Require((string)obj["model"]=="demo-model"&&msgs.Length==2&&
                            (string)first["role"]=="system"&&(string)first["content"]==system&&
                            (string)last["role"]=="user"&&(string)last["content"]==user,"Incorrect API payload");
                        if(scenario=="cancel"){
                            cancel.Cancel();
                            Require(client.Join(2500),"Cancellation did not interrupt pending HTTP response");
                        }else{
                            string code="200 OK",extra="",body="{\"choices\":[{\"message\":{\"content\":\""+reply+"\"}}]}";
                            if(scenario=="redirect"){
                                code="307 Temporary Redirect";
                                extra="Location: http://127.0.0.1:"+((IPEndPoint)sink.LocalEndpoint).Port+"/forbidden\r\n";
                            }else if(scenario=="bad-key"){
                                code="401 Unauthorized";body="{\"error\":{\"message\":\""+FakeApiKey+"\"}}";
                            }else if(scenario=="malformed")body="<html>"+FakeApiKey+"</html>";
                            MockWrite(wire,"HTTP/1.1 "+code+"\r\n"+extra+
                                "Content-Type: application/json; charset=utf-8\r\nConnection: close\r\nContent-Length: "+
                                Encoding.UTF8.GetByteCount(body).ToString(CultureInfo.InvariantCulture)+"\r\n\r\n"+body);
                        }
                    }
                    Require(client.Join(3000)&&!sink.Pending(),"API blocked or followed redirect");
                    if(scenario=="ok"||scenario=="no-key")
                        Require(failed==null&&answer==reply,"Missing UTF-8 API answer");
                    else {
                        Require(failed is InvalidOperationException||(scenario=="cancel"&&failed is OperationCanceledException),
                            "Unexpected failure type for "+scenario);
                        Require(answer==null&&!failed.Message.Contains(FakeApiKey),"Provider error leaked key");
                    }
                }finally{
                    cancel.Cancel();server.Stop();sink.Stop();
                    if(client!=null&&client.IsAlive)client.Join(1000);
                }
            }
        }
        void VerifyApi(string tempDir){
            CheckApiProfiles(tempDir);
            foreach(string scenario in new[]{"ok","no-key","bad-key","malformed","redirect","cancel"})
                CheckApiRequest(scenario);
            Console.WriteLine("API settings, protected storage, UTF-8, loopback, errors, redirects and cancellation passed.");
        }
    }
}
