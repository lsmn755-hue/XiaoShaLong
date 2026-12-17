using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    sealed partial class Companion {
        static void AssertPicture(RenderTargetBitmap b,DrawingVisual v,byte[] pixels,string label){
            b.Clear();b.Render(v);int w=b.PixelWidth,h=b.PixelHeight;
            b.CopyPixels(pixels,w*4,0);int area=0;
            for(int i=3;i<pixels.Length;i+=4)if(pixels[i]>65){
                int x=(i/4)%w,y=(i/4)/w;
                if(x==0||y==0||x>=w-1||y>=h-1)throw new InvalidDataException("cropped "+label+" "+x+","+y);
                area++;
            }
            Require(area>600,"empty "+label);
        }
        // Check the actual dress, with no hair or body behind it to hide gaps.
        static void CheckWalkingDress(bool big,Outfit garment){
            if(garment==Outfit.Pearl)return;
            var body=new WalkClothes(big,garment).Torso();
            var data=new byte[512*512*4];
            body.CopyPixels(data,512*4,0);
            bool shortSkirt=garment==Outfit.Byte||garment==Outfit.Snow;
            int hem=big?(shortSkirt?395:449):(shortSkirt?378:408);
            for(int y=42;y<hem-20;y++){
                int half=y<180?18:32;
                for(int x=256-half;x<=256+half;x++){
                    if(data[4*((y+32)*512+x)+3]<210)
                        throw new InvalidDataException("Gap at "+garment+" "+big+" "+x+","+y);
                }
            }
        }
        void VerifyWardrobe(string path){
            string oldHome=homeDir;
            homeDir=path;
            int count=0;
            try{
                LoadWardrobe();
                Require(chosen==Outfit.Pearl&&autoPajamas,"default clothes");
                File.WriteAllText(WardrobePath,"not a wardrobe");
                Require(!SaveWardrobe()&&File.ReadAllText(WardrobePath)=="not a wardrobe","protect unknown file");
                File.WriteAllLines(WardrobePath,new[]{ClosetFormat,"12","0"});
                LoadWardrobe();
                Require(chosen==Outfit.Pearl&&autoPajamas,"invalid settings");
                int oldMode=mode;
                foreach(Outfit garment in Enum.GetValues(typeof(Outfit))){
                    foreach(bool automatic in new[]{false,true}){
                        Wear(garment,automatic);
                        Require(SaveWardrobe(),"save "+garment);
                        Wear(Outfit.Pearl,!automatic);LoadWardrobe();
                        Require(garment==chosen&&Player.Dress==chosen&&autoPajamas==automatic,"reload");
                        Require(Drowsy.Dress==(automatic?Outfit.Dream:garment),"night dress");
                        Care("sleep");NightTick(3.55);
                        Require(IsSleeping&&NightIndex()==2,"asleep");
                        double t=nightTime;Wear(garment,!automatic);
                        Require(IsSleeping&&t==nightTime,"changing does not wake");
                        Wear(garment,automatic);
                        Care("wake");NightTick(3.6);
                        Require(!NightActive&&Player.Dress==garment&&oldMode==mode,"restore outfit and activity");
                    }
                    foreach(bool big in new[]{true,false}){
                        CheckWalkingDress(big,garment);
                        pref.Large=big;journey.Select(big,true);
                        Require(Player.Portrait(Outfit.Spring,!big,128).IsFrozen&&Player.Dress==garment,"preview is isolated");
                        foreach(int scale in new[]{60,100,180}){
                            pref.Zoom=scale;Place(new Point(740,748),new Rect(0,0,1520,800));
                            int w=(int)layout.W,h=(int)layout.Height;
                            var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                            var pix=new byte[w*h*4];var v=new DrawingVisual();
                            foreach(Act a in new[]{Act.Idle,Act.Walk,Act.Type}){
                                for(int f=0;f<4;f++){
                                    using(var d=v.RenderOpen()){
                                        Player.Draw(d,a,big,.08+.289*f,layout.Center,layout.Base,StepHeight,f%2==0?1:-1);
                                        PaintShimmer(d,layout.Center,layout.Base,layout.H,journey.Phase,shimmerAt+.2*f);
                                    }
                                    AssertPicture(b,v,pix,garment+" "+a);count++;
                                    if(a==Act.Idle)Require(HitHead(Anchor+new Vector(0,-StepHeight*(big?.86:.78))),"head "+garment);
                                }
                            }
                            if(scale!=100)continue;
                            foreach(string key in Ways){
                                Perform(key);hintEnd=0;
                                foreach(double f in new[]{.26,.54,.75}){
                                    actAge=lengths[acting]*f;
                                    using(var d=v.RenderOpen())Paint(d);
                                    AssertPicture(b,v,pix,garment+" "+key);count++;
                                }
                                StopAct();
                            }
                            Require(Player.Dress==garment&&mode==oldMode,"preserve choice");
                        }
                    }
                }
                Console.WriteLine("Wardrobe: both forms, outfits, save, preview, sleep, expressions, head hits and {0} frames passed.",count);
            }finally{
                File.Delete(WardrobePath);homeDir=oldHome;
                Wear(Outfit.Pearl,true);
            }
        }
    }
}
