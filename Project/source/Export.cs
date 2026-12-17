using System;
using System.IO;
using System.Windows.Media.Imaging;
namespace TwinDragon {
    static class Export {
        [STAThread] static int Main(string[] args) {
            try{
                if(args.Length>=2){
                    Film.Export(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]));
                    return 0;
                }
                Directory.CreateDirectory("qa");
                var film=new Film.Renderer();
                int n=0;
                foreach(double t in new[]{2.3,5.09,6.24,10.2,14.7,20.0}){
                    var img=film.Frame(t);
                    using(var s=File.Create("qa/Film"+(n++)+".png")){
                        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));enc.Save(s);
                    }
                }
                return 0;
            }catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}