using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TwinDragon {
    // Synchronous worker for Task.Run. Only the selected endpoint sees the
    // authorization header. Neither the response body nor network diagnostics
    // from an unsuccessful request may reach a chat bubble or the journal.
    internal sealed class ApiClient {
        const int MaxBytes=1024*1024;
        const string TimedOut="等待 API 回复超时，请稍后重试。";
        const string InvalidReply="没有收到可用的聊天回复，请检查地址是否支持 Chat Completions 和所选模型。";
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        sealed class Failure:Exception {
            internal Failure(string text):base(text){}
        }
        static bool Local(Uri endpoint){
            IPAddress ip;
            string host=endpoint.DnsSafeHost;
            return host.Equals("localhost",StringComparison.OrdinalIgnoreCase)||
                (IPAddress.TryParse(host,out ip)&&IPAddress.IsLoopback(ip));
        }
        static string HttpError(int code){
            if(code>=300&&code<400)return "API 返回了重定向。请填写服务商的最终接口地址。";
            switch(code){
                case 400:case 422:return "API 不接受这次请求，请检查模型名、接口格式或对话长度。";
                case 401:return "API 密钥验证失败，请检查服务商和密钥。";
                case 402:return "API 账户余额不足，请检查服务商的计费设置。";
                case 403:return "API 拒绝访问，请检查密钥权限和模型可用范围。";
                case 404:case 405:return "找不到聊天接口或模型，请检查 API 地址和模型名。";
                case 407:return "网络代理要求验证，请检查系统代理设置。";
                case 408:case 504:return TimedOut;
                case 413:return "对话太长，请缩短消息或关闭附带历史记忆后重试。";
                case 429:return "请求过于频繁或 API 额度不足，请稍后重试或检查用量。";
                default:return "API 暂时无法回复（HTTP "+code+"），请检查服务状态。";
            }
        }
        static string NetworkError(WebException ex){
            using(var response=ex.Response as HttpWebResponse){
                if(response!=null)return HttpError((int)response.StatusCode);
            }
            switch(ex.Status){
                case WebExceptionStatus.Timeout:return TimedOut;
                case WebExceptionStatus.SecureChannelFailure:case WebExceptionStatus.TrustFailure:
                    return "无法建立可信的 HTTPS 连接，请检查服务地址、证书和电脑时间。";
                case WebExceptionStatus.NameResolutionFailure:case WebExceptionStatus.ConnectFailure:
                    return "连不上 API，请检查服务地址、端口和网络。本地模型需要先启动服务。";
                default:return "API 连接中断，请检查网络后重试。";
            }
        }
        static object Field(object item,string key){
            var map=item as Dictionary<string,object>;
            object value;
            return map!=null&&map.TryGetValue(key,out value)?value:null;
        }
        static string Answer(JavaScriptSerializer json,string body,string key){
            var data=json.DeserializeObject(body.TrimStart('\uFEFF'));
            var choices=Field(data,"choices") as object[];
            if(Field(data,"error")!=null||choices==null||choices.Length==0)throw new Failure(InvalidReply);
            var message=Field(choices[0],"message");
            string role=Field(message,"role") as string;
            if(role!=null&&role!="assistant")throw new Failure(InvalidReply);
            object content=Field(message,"content");
            string answer=content as string;
            if(content is object[]){
                var parts=new StringBuilder();
                foreach(var part in (object[])content)
                    if((Field(part,"type") as string)=="text")parts.Append(Field(part,"text") as string);
                answer=parts.ToString();
            }
            if(String.IsNullOrWhiteSpace(answer))answer=Field(message,"refusal") as string;
            if(String.IsNullOrWhiteSpace(answer))throw new Failure(InvalidReply);
            if(answer.Length>65536)throw new Failure("API 回复过长，请让模型精简回答后重试。");
            if(key.Length>0&&answer.IndexOf(key,StringComparison.Ordinal)>=0)
                throw new Failure("已拦截包含 API 密钥的回复，请检查所用服务。");
            return answer.Trim();
        }
        static string ReadBody(HttpWebResponse response,CancellationToken token){
            int code=(int)response.StatusCode;
            if(code<200||code>=300)throw new Failure(HttpError(code));
            if(response.ContentLength>MaxBytes)throw new Failure("API 响应过大，请缩短请求后重试。");
            using(var stream=response.GetResponseStream())
            using(var data=new MemoryStream()){
                byte[] block=new byte[8192];
                for(;;){
                    token.ThrowIfCancellationRequested();
                    int n=stream.Read(block,0,block.Length);
                    if(n==0)break;
                    if(data.Length+n>MaxBytes)throw new Failure("API 响应过大，请缩短请求后重试。");
                    data.Write(block,0,n);
                }
                return Utf8.GetString(data.GetBuffer(),0,(int)data.Length);
            }
        }
        static string Send(ApiProfile profile,string system,string user,CancellationToken token,int timeout){
            token.ThrowIfCancellationRequested();
            Uri url;
            if(profile==null||!Uri.TryCreate(profile.Endpoint,UriKind.Absolute,out url)||
                url.UserInfo.Length!=0||url.Query.Length!=0||url.Fragment.Length!=0||
                !(url.Scheme==Uri.UriSchemeHttps||url.Scheme==Uri.UriSchemeHttp&&Local(url)))
                throw new Failure("请使用 HTTPS 接口地址，仅本机服务可使用 HTTP。");
            string key=profile.Key??"";
            if(key.Length==0&&!Local(url))throw new Failure("请先在 API 设置中填写密钥。");
            foreach(char c in key)if(c<33||c>126)throw new Failure("密钥含空格或无效字符，请重新填写。");
            if(String.IsNullOrWhiteSpace(profile.Model))throw new Failure("请先在 API 设置中填写模型名。");
            if(String.IsNullOrWhiteSpace(user))throw new Failure("请输入想说的话。");
            var json=new JavaScriptSerializer{MaxJsonLength=MaxBytes,RecursionLimit=32};
            var payload=new {model=profile.Model,stream=false,messages=new[]{
                new {role="system",content=system??""},new {role="user",content=user}
            }};
            byte[] body=Utf8.GetBytes(json.Serialize(payload));
            // Legacy csc targets can default to SSL 3.0/TLS 1.0 only. Prefer
            // Schannel policy on .NET Framework 4.8. Never bypass certificate checks.
            if(ServicePointManager.SecurityProtocol==(SecurityProtocolType.Ssl3|SecurityProtocolType.Tls))
                ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
            var req=WebRequest.CreateHttp(url);
            req.AllowAutoRedirect=false;
            if(Local(url))req.Proxy=null;
            req.Method="POST";req.ContentType="application/json; charset=utf-8";req.Accept="application/json";
            req.Timeout=timeout;req.ReadWriteTimeout=timeout;
            req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
            req.ContentLength=body.Length;
            if(key.Length>0)req.Headers[HttpRequestHeader.Authorization]="Bearer "+key;
            // Abort also covers slow reads that individually beat ReadWriteTimeout.
            using(token.Register(req.Abort)){
                using(var stream=req.GetRequestStream())stream.Write(body,0,body.Length);
                using(var response=(HttpWebResponse)req.GetResponse()){
                    string result=ReadBody(response,token);
                    token.ThrowIfCancellationRequested();
                    return Answer(json,result,key);
                }
            }
        }
        internal static string Ask(ApiProfile profile,string system,string user,CancellationToken token,bool test){
            int timeout=test?30000:120000;
            using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(token)){
                deadline.CancelAfter(timeout);
                string error;
                try{
                    string answer=Send(profile,system,user,deadline.Token,timeout);
                    deadline.Token.ThrowIfCancellationRequested();
                    return answer;
                }catch(Failure ex){error=ex.Message;}
                catch(WebException ex){error=NetworkError(ex);}
                catch(IOException){error="读取 API 回复时连接中断，请稍后重试。";}
                catch(Exception){error=InvalidReply;}
                if(token.IsCancellationRequested)error="已取消。";
                else if(deadline.IsCancellationRequested)error=TimedOut;
                throw new InvalidOperationException(error);
            }
        }
    }
}
