using System;
using System.IO;
using System.Windows;

namespace TwinDragon {
    sealed partial class Companion {
        const int OfflineRoute=-2,AccountRoute=-1;
        int route=AccountRoute;
        bool apiOpen;
        ApiVault connections;
        internal ApiVault Connections {get{return connections??(connections=new ApiVault(homeDir));}}
        internal bool UsingApi {get{return route>=0;}}
        internal ApiProfile CurrentApi {get{return UsingApi?Connections.Get(route):null;}}
        // Older clients see an API selection as local-only. No API key, server,
        // or model is written here. Lost/corrupt credentials never fall back to
        // the signed-in account for a message meant for another provider.
        string RouteId {get{return route>=0?"api"+route.ToString(System.Globalization.CultureInfo.InvariantCulture):"";}}
        void ReadRoute(string[] data){
            if(data.Length<1)return;
            route=data[0]=="chatgpt"?AccountRoute:OfflineRoute;
            if(route==OfflineRoute&&data.Length>3){
                for(int i=0;i<ApiProfile.Count;i++)if(data[3]=="api"+i){route=i;break;}
            }
        }
        bool ChooseRoute(int next){
            int old=route;route=next;
            if(!KeepOptions()){route=old;return false;}
            RefreshDesktop();
            return true;
        }
        internal void SelectApi(ApiProfile p){
            if(p!=null&&Connections.Get(p.Slot)==p&&ChooseRoute(p.Slot)&&desk!=null)desk.RouteChanged();
        }
        internal void SelectAccount(){if(ChooseRoute(AccountRoute)&&desk!=null)desk.RouteChanged();}
        internal void SelectLocal(){if(ChooseRoute(OfflineRoute)&&desk!=null)desk.RouteChanged();}
        internal void ApiSettings(Window owner){
            if(apiOpen||closed)return;
            if(desk!=null&&!desk.CanConfigure){Tip("请先结束正在进行的连接",2.6);return;}
            clickDelay.Stop();
            apiOpen=true;
            bool changed=false;
            try{
                var view=new ApiDialog(CurrentApi,Connections.Get,
                    delegate(ApiProfile p){
                        string error=Connections.Put(p);
                        if(error!=null)return error;
                        if(!ChooseRoute(p.Slot))return "设置已保存，但无法启用。请检查 options.txt 的权限。";
                        changed=true;return null;
                    },
                    delegate(int slot){
                        string error=Connections.Remove(slot);
                        if(error!=null)return error;
                        if(route==slot){route=OfflineRoute;KeepOptions();}
                        changed=true;return null;
                    });
                view.Owner=owner;
                view.Topmost=owner.Topmost;
                view.ShowDialog();
            }finally{apiOpen=false;last=Now;if(!closed)Frames();RefreshDesktop();}
            if(changed&&!closed){
                if(desk!=null)desk.RouteChanged();
                var active=CurrentApi;
                Tip(active==null?"连接设置已更新":active.Name+" 已设为聊天接口",2.8);
            }
        }
    }
}
