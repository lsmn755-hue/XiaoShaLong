using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // The hands, face, folded wing and floor contact all have different pivots.
    // Coordinates here refer to the original two painted sheets. A small overlap
    // under each joint keeps the ink continuous when the shoulder turns.
    sealed class Drowsy {
        static readonly Drowsy[][] cache=new Drowsy[2][];
        static Outfit dress;
        internal static Outfit Dress {
            get{return dress;}
            set{
                if(value==dress)return;
                dress=value;
                cache[0]=cache[1]=null;
            }
        }
        internal static void Warm(bool big){Get(big,0);}
        internal static Drowsy Get(bool big,int pose){
            int slot=big?1:0;
            if(cache[slot]==null)cache[slot]=Load(big);
            return cache[slot][pose];
        }
        readonly int pose;
        readonly bool big;
        readonly double scale;
        readonly Point foot,neck,ear,center;
        readonly Rect frame;
        readonly BitmapSource sprite;
        readonly double rx,ry;
        readonly Geometry lower,pointed,chest,head;
        Geometry hand;
        Point elbow;
        Matrix lastFace;
        internal double Width{get{return frame.Width*scale;}}
        internal double Height{get{return (foot.Y-frame.Top)*scale*.001;}}
        internal Point Face{get{return lastFace.Transform(center);}}
        internal bool Contains(Point loc){
            var m=lastFace;m.Invert();
            Point a=m.Transform(loc);
            double xx=(a.X-center.X)/rx,yy=(a.Y-center.Y)/ry;
            return xx*xx+yy*yy<=1.01 || (yy<-.15&&yy>-1.14&&Math.Abs(xx)<.87);
        }
        static Geometry Shape(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
        static Geometry Minus(Geometry a,Geometry b,double y){
            var cut=Geometry.Combine(a,b,GeometryCombineMode.Exclude,null);
            if(y!=0)cut.Transform=new TranslateTransform(0,-y);
            cut.Freeze();return cut;
        }
        static Geometry Over(Geometry a,Geometry b){
            var g=Geometry.Combine(a,b,GeometryCombineMode.Intersect,null);g.Freeze();return g;
        }
        Drowsy(BitmapSource atlas,bool tall,int key,int x,int y,int w,int h,int baseX,int baseY,
                double size,double cx,double cy,double xr,double yr,double nx,double ny,
                string shoulder,string face,double ex,double ey,string earCut){
            big=tall;pose=key;scale=size;
            frame=new Rect(x,y,w,h);
            center=new Point(cx,cy);rx=xr;ry=yr;
            foot=new Point(baseX,baseY);neck=new Point(nx,ny);ear=new Point(ex,ey);
            sprite=new CroppedBitmap(atlas,new Int32Rect(x,y,w,h));sprite.Freeze();
            lastFace=new Matrix(size,0,0,size,-baseX*size,-baseY*size);
            var all=new RectangleGeometry(new Rect(x-30,y-30,w+60,h+60));all.Freeze();
            Geometry torso=Shape(shoulder),skull=Shape(face);
            lower=Minus(all,torso,12);
            // Back the temple along both vertical edges. Only the interior
            // of the head is culled, so a nuzzle never opens a diagonal seam.
            var brim=skull.GetWidenedPathGeometry(new Pen(Brushes.Black,15.0));
            var core=Geometry.Combine(skull,brim,GeometryCombineMode.Exclude,null);
            chest=Over(torso,Minus(all,core,4));
            // The ear rotates around its base, independently of the neck.
            Geometry earShape=Shape(earCut);
            head=skull;
            pointed=Over(skull,earShape);
        }
        void Rub(double x,double y,string fist){
            hand=Shape(fist);elbow=new Point(x,y);
        }
        static Drowsy[] Load(bool normal){
            BitmapSource a;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(normal?"SleepN.png":"SleepQ.png")){
                var img=new FormatConvertedBitmap(BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad),PixelFormats.Bgra32,null,0);
                int w=img.PixelWidth,h=img.PixelHeight;
                if(w!=(normal?1254:1024)||h!=(normal?1254:1536))throw new Exception("Night atlas dimensions");
                byte[] pix=new byte[w*h*4];img.CopyPixels(pix,w*4,0);
                for(int j=3;j<pix.Length;j+=4){
                    int alpha=pix[j];pix[j]=(byte)(alpha<27?0:alpha>241?255:alpha);
                }
                if(dress!=Outfit.Pearl)DreamClothes.Fit(normal,dress,pix,w,h);
                a=new FormatConvertedBitmap(BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pix,w*4),PixelFormats.Pbgra32,null,0);
                a.Freeze();
            }
            var v=new Drowsy[6];
            if(!normal){
                v[0]=new Drowsy(a,false,0,15,6,479,493,257,488,1.39,263,150,150,132,261,258,
                    "M0 0 H512 V355 Q271 392 0 351Z",
                    "M0 0H512V259 L378 254 Q293 252 273 266 Q231 265 224 244 L184 240 L111 269 H0Z",
                    354,227,"M350 219 L393 210 L394 229 L356 238Z");
                v[1]=new Drowsy(a,false,1,528,7,473,491,767,485,1.39,746,152,154,138,747,262,
                    "M512 0H1024V346 Q767 394 512 350Z",
                    "M512 0H1024V241 L857 242 Q810 275 767 268 Q703 252 656 269 L512 271Z",
                    846,203,"M844 197 L889 182 L887 200 L849 215Z");
                v[2]=new Drowsy(a,false,2,16,526,481,465,255,973,1.39,252,689,162,135,253,802,
                    "M0 500H512V871 Q351 841 269 840 Q95 853 0 889Z",
                    "M0 510H512V775 L372 774 Q322 772 287 802 Q259 799 238 803 L197 797 L116 801 H0Z",
                    346,737,"M342 729 L400 716 L397 737 L351 754Z");
                v[3]=new Drowsy(a,false,3,529,525,474,469,766,977,1.39,733,683,151,131,709,799,
                    "M512 505 H1024 V860 Q745 880 512 858Z",
                    "M512 508 H1024 V767 L825 757 Q773 753 740 795 L694 800 Q671 774 650 788 L512 795Z",
                    793,720,"M790 710 L842 683 L838 710 L796 735Z");
                v[4]=new Drowsy(a,false,4,16,1025,478,499,256,1511,1.39,263,1178,153,135,266,1283,
                    "M0 1008 H511V1374 Q249 1409 0 1382Z",
                    "M0 1010 H511V1271 L357 1264 Q280 1303 239 1275 L218 1249 L167 1275 H0Z",
                    353,1247,"M349 1239 L389 1228 L384 1249 L355 1258Z");
                v[5]=new Drowsy(a,false,5,518,1025,497,500,770,1513,1.39,769,1170,151,134,770,1277,
                    "M512 1005 H1024 V1385 Q733 1396 512 1378Z",
                    "M557 1004 H950 V1142 L911 1182 L861 1248 Q790 1314 699 1247 L638 1199 L557 1150Z",
                    854,1236,"M854 1227 L885 1219 L884 1242 L856 1251Z");
                v[0].Rub(185,285,"M182 260 Q188 222 211 222 Q233 224 235 237 L222 248 L201 266Z");
                v[4].Rub(179,1300,"M177 1286 Q185 1243 206 1252 Q225 1252 223 1269 L209 1276 L191 1289Z");

            }else{
                v[0]=new Drowsy(a,true,0,52,0,544,467,320,457,1.49,306,86,94,82,313,154,
                    "M0 -10 H620 V295 Q286 270 0 311Z",
                    "M0 -10 H620 V143 L377 144 L340 138 Q321 170 278 135 L222 156 H0Z",
                    358,114,"M358 111 L390 99 L387 112 L359 121Z");
                v[1]=new Drowsy(a,true,1,631,40,622,412,943,432,1.48,790,146,101,92,788,221,
                    "M624 0 H1260 V290 Q946 274 624 357Z",
                    "M625 0 H1260 V149 L883 173 Q850 193 826 221 L791 225 L758 208 L687 261 H625Z",
                    837,181,"M833 173 L866 158 L871 174 L843 190Z");
                v[2]=new Drowsy(a,true,2,1,490,632,258,318,732,1.54,137,590,107,90,157,666,
                    "M-10 472 H644 V655 Q452 636 325 645 Q164 658 -10 694Z",
                    "M-10 478 H200 L216 541 L218 561 Q234 594 199 621 L190 650 L166 663 L131 663 L82 671 L-10 675Z",
                    195,611,"M184 605 L214 579 L219 593 L199 621Z");
                v[3]=new Drowsy(a,true,3,637,483,614,277,943,748,1.54,785,578,103,87,797,653,
                    "M630 470 H1260 V621 Q1030 664 868 651 Q704 669 630 695Z",
                    "M634 477 H843 L860 538 L862 573 L846 616 L823 644 L795 647 Q752 669 634 665Z",
                    849,583,"M838 582 L860 554 L875 565 L851 598Z");
                v[4]=new Drowsy(a,true,4,35,774,582,478,321,1243,1.49,246,882,100,88,259,951,
                    "M0 751 H620 V1065 Q313 1060 0 1140Z",
                    "M0 752 H620 V915 L326 899 Q285 978 235 941 L202 943 L162 988 H0Z",
                    304,909,"M300 900 L335 886 L335 902 L310 919Z");
                v[5]=new Drowsy(a,true,5,656,765,575,489,942,1249,1.49,928,859,99,88,936,927,
                    "M630 749 H1260 V1100 Q931 1054 630 1109Z",
                    "M798 747 H1049 V839 L1014 856 Q1010 907 935 931 Q865 920 847 869 L808 850 L798 828Z",
                    989,895,"M982 888 L1015 875 L1017 891 L991 904Z");
                v[0].Rub(231,183,"M235 159 L254 130 Q260 115 274 121 Q286 125 280 136 L267 141 L247 166Z");
                v[4].Rub(195,979,"M193 960 L209 936 Q217 924 224 929 Q239 933 230 945 L221 949 L207 970Z");

            }
            return v;
        }
        static double Wind(double t,double peak,double half){
            return Stage.Smooth(1-Math.Abs(t-peak)/half);
        }
        void Piece(DrawingContext dc,Geometry g,Matrix m){
            dc.PushTransform(new MatrixTransform(m));dc.PushClip(g);
            dc.DrawImage(sprite,frame);dc.Pop();dc.Pop();
        }
        static Matrix Turn(Matrix parent,Point joint,double angle){
            var m=Matrix.Identity;m.RotateAt(angle,joint.X,joint.Y);m.Append(parent);return m;
        }
        internal void Draw(DrawingContext dc,double time,double rubTime,double rub,double turn,double twitch,bool asleep){
            // The hem is attached to the ground. The shoulders pivot over the
            // hips, and the head rests on a separate wrist or tail contact.
            bool down=pose==2||pose==3;
            double a=2*Math.PI*time/(big?4.85:4.27);
            double air=Math.Sin(a-.24*Math.Cos(a))+.06*Math.Sin(2*a);
            double snuggle=rub*Math.Sin(rubTime*6.7-.57);
            double yawn=pose==0?Wind(time,1.42,.56):0;
            double stretch=pose==5?Wind(time,1.87,.56):0;
            double rubEye=pose==0?Math.Sin((time-.95)*13)*Wind(time,1.42,.60):
                         pose==4?Math.Sin((time-.5)*14)*Wind(time,.91,.45):0;
            double leanDown=pose==1&&asleep?Stage.Smooth((time-2.1)/.62):0;
            double leaning=pose==4?1-Stage.Smooth((time-.48)/.78):0;
            double settle=asleep&&pose==2?Wind(time,2.74,.52):0;
            double lift=(down?(big?2.4:3.3):2.4)*air+3.4*yawn+
                2.4*Math.Abs(turn)-4.4*leanDown-2.8*leaning-2.3*settle;
            double tilt=(down?.27:.49)*Math.Sin(a-.4)+1.8*turn-.85*snuggle-
                2.4*leanDown-1.75*leaning+1.45*settle;
            // Lean toward the supporting arm before putting weight on it.
            if(asleep && pose==0)tilt-=(big?2.20:1.10)*Stage.Smooth((time-1.60)/.36);
            double nod=(down?.55:1)*Math.Sin(a-.78)+2.4*snuggle-(big?1.8:2.7)*rub+
                (big?1.3:2.0)*turn-.54*twitch-2.5*yawn+1.9*stretch-3.2*leanDown-1.9*leaning+1.4*rubEye;
            // The raised sleeves, sash and trailing hair meet at the same
            // waist joint. On the stretch, keep the sleeves and horns on that joint.
            if(pose==5){
                tilt=.24*Math.Sin(a)+.68*stretch;
                lift=.32*air+1.20*stretch;
            }
            var hips=Matrix.Identity;
            hips.Translate(-foot.X,-foot.Y);hips.Scale(scale,scale);
            var torso=Matrix.Identity;
            torso.RotateAt(tilt,foot.X,foot.Y-(pose==5?168:116));
            torso.Translate(.85*Math.Sin(a-.53)+.72*snuggle,-lift);
            torso.Append(hips);
            // When lying sideways the cheek stays on the folded hands even
            // at full inhalation, and a touch pivots around that contact.
            var skull=Matrix.Identity;
            skull.RotateAt(nod,neck.X,neck.Y);
            skull.Translate(snuggle*1.9,1.6*rub+(down&&big?.57*lift:0));
            skull.Append(torso);
            if(pose==5)skull=torso;
            lastFace=skull;
            Piece(dc,lower,hips);
            Piece(dc,chest,torso);
            Piece(dc,head,skull);
            Piece(dc,pointed,Turn(skull,ear,-8.7*twitch-2.9*rub+.7*Math.Sin(a-1)));
            if(hand!=null){
                // Keep the lashes on the face and move only the knuckles.
                Piece(dc,hand,Turn(skull,elbow,rubEye*3.25));
            }
        }
    }
}
