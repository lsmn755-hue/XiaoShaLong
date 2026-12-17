using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // These are the same atlas-space joints as Walk. Render each garment
    // once, so pleating, embroidery and knits add no work to a walking frame.
    internal sealed class WalkClothes {
        readonly bool big;
        readonly Outfit style;
        readonly Brush cloth,trim,seam;
        readonly Pen edge,fine;
        static readonly Brush milk=ColorInk("#FFFCF2"),shine=ColorInk("#90FFFFFF"),dim=ColorInk("#4659377B");
        static readonly Brush gold=Silk("#A96733","#FBC46A","#FFF3BD","#FFD67D","#AC6335");
        static readonly Brush azure=Silk("#6057AA","#869EE4","#BAD0FF","#DFECFF","#8492DE");
        static readonly Brush ink=Silk("#141636","#2E3055","#4F5285","#383F70","#141635");
        static readonly Brush ivory=Silk("#B78085","#E7C7BC","#FFEDCC","#FFF9E6","#ECD2B3");
        static readonly Brush jade=Silk("#143552","#215171","#2C8998","#5FC0BA","#205069");
        static readonly Brush satin=Silk("#770F30","#AC1E3A","#F14D54","#CD2644","#86142F");
        static readonly Brush scarf=Silk("#AF546D","#DE817C","#FFB8AB","#FFCFB8","#D87B72");
        static readonly Brush white=Silk("#8E97C1","#D8E6F9","#FAFFFF","#FFFFFF","#A8B6DD");
        static readonly Brush light=ColorInk("#45FFFFFF");
        static readonly Rect cell=new Rect(0,0,418,418);

        internal WalkClothes(bool tall,Outfit dress){
            big=tall;style=dress;
            switch(dress){
                case Outfit.Dream:
                    cloth=azure;trim=milk;seam=ColorInk("#5168AC");break;
                case Outfit.Byte:
                    cloth=ink;trim=ColorInk("#56E5D1");seam=ColorInk("#151B43");break;
                case Outfit.Snow:
                    cloth=ivory;trim=scarf;seam=ColorInk("#A4717B");break;
                case Outfit.Lab:
                    cloth=white;trim=jade;seam=ColorInk("#7381A9");break;
                default:
                    cloth=satin;trim=gold;seam=ColorInk("#761637");break;
            }
            edge=Line(seam,2.5);fine=Line(seam,1.25);
        }
        static Brush ColorInk(string hex){
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
        }
        static Brush Silk(params string[] hex){
            var b=new LinearGradientBrush{StartPoint=new Point(0,.8),EndPoint=new Point(1,.2)};
            for(int i=0;i<hex.Length;i++)b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(hex[i]),i/(hex.Length-1.0)));
            b.Freeze();return b;
        }
        static Pen Line(Brush b,double size){
            var p=new Pen(b,size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
        }
        static void Path(DrawingContext d,Brush fill,Pen pen,string s){d.DrawGeometry(fill,pen,Geometry.Parse(s));}
        static void Cord(DrawingContext d,Brush b,double w,string s){Path(d,null,Line(b,w),s);}
        static BitmapSource Tile(Action<DrawingContext> compose){
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen())compose(dc);
            var b=new RenderTargetBitmap(418,418,96,96,PixelFormats.Pbgra32);
            b.Render(v);b.Freeze();return b;
        }
        internal static BitmapSource Shadow(BitmapSource source){
            return Tile(delegate(DrawingContext d){
                d.DrawImage(source,cell);
                d.PushOpacityMask(new ImageBrush(source));
                d.DrawRectangle(ColorInk("#52452A73"),null,cell);d.Pop();
            });
        }
        static void Star(DrawingContext d,double x,double y,double r,Brush b){
            d.PushTransform(new MatrixTransform(r,0,0,r,x,y));
            Path(d,b,null,"M0 -1 Q.09 -.10 .75 0 Q.09 .09 0 1 Q-.09 .1 -.75 0 Q-.09 -.10 0 -1Z");
            d.Pop();
        }
        static void Flower(DrawingContext d,double x,double y,double r){
            d.PushTransform(new MatrixTransform(r/20,0,0,r/20,x,y));
            for(int i=0;i<5;i++){
                d.PushTransform(new RotateTransform(72*i));
                Path(d,MilkPetal,Line(ColorInk("#C79362"),1),"M0 1 Q-12 -10 -5 -18 Q-2 -21 0 -17 Q4 -21 7 -16 Q10 -9 0 1Z");
                d.DrawLine(Line(ColorInk("#DC7671"),1.2),new Point(0,-2),new Point(0,-11));
                d.Pop();
            }
            d.DrawEllipse(gold,null,new Point(),4.6,4.6);d.Pop();
        }
        static readonly Brush MilkPetal=Silk("#FFC2C5","#FFF0DF","#FFF5D4");
        void Emblem(DrawingContext d,double x,double y,double r){
            d.PushTransform(new MatrixTransform(r/24,0,0,r/24,x,y));
            switch(style){
                case Outfit.Dream:
                    Path(d,gold,Line(milk,1.8),"M9 -21 A22 22 0 1 0 21 8 A19 19 0 0 1 9 -21 Z");
                    Star(d,13,-9,12,milk);break;
                case Outfit.Byte:
                    Cord(d,trim,5,"M-13 -11 L-23 -1 L-13 9 M13 -11 L23 -1 L13 9 M6 -17 L-5 17");break;
                case Outfit.Snow:
                    for(int i=0;i<6;i++){
                        d.PushTransform(new RotateTransform(60*i));Cord(d,milk,3,"M0 0 V-23 M-7 -18 L0 -12 L7 -18");d.Pop();
                    }
                    d.DrawEllipse(gold,null,new Point(0,0),4,4);break;
                case Outfit.Lab:
                    Path(d,trim,null,"M-7 -19 H7 V-7 L20 10 Q24 19 13 19 H-13 Q-24 19 -20 10 L-7 -7Z");
                    Cord(d,milk,3,"M-8 -1 H9 M-11 -19 H11 M-7 7 L-11 13");break;
                case Outfit.Spring:Flower(d,0,0,25);break;
            }
            d.Pop();
        }
        internal BitmapSource Ribbon(BitmapSource original){
            return Tile(delegate(DrawingContext d){
                d.DrawImage(original,cell);
                double x=big?203:178,y=big?174:180;
                d.PushTransform(new RotateTransform(-16,x,y));
                d.PushTransform(new TranslateTransform(x,y));
                // Keep the rose visible underneath its matching accessory.
                switch(style){
                    case Outfit.Dream:
                        Emblem(d,-18,10,17);Star(d,6,25,10,gold);break;
                    case Outfit.Byte:
                        Cord(d,ink,9,"M-35 20 L-5 31 M-30 7 L-1 18");
                        Cord(d,trim,4.2,"M-35 19 L-5 30 M-30 6 L-1 17");break;
                    case Outfit.Snow:
                        d.DrawEllipse(scarf,fine,new Point(-17,17),17,17);
                        Emblem(d,-17,17,15);break;
                    case Outfit.Lab:
                        d.DrawRoundedRectangle(white,Line(jade,3.2),new Rect(-36,7,38,22),8,8);
                        Cord(d,jade,4,"M-28 18 H-4 M-16 11 V25");break;
                    case Outfit.Spring:
                        Path(d,satin,Line(gold,2),"M-5 1 L-42 19 L-25 25 L-30 40 L-6 22 L3 54 L12 39 L24 43 L11 2Z");
                        Flower(d,3,3,23);Flower(d,-19,13,14);Flower(d,15,-14,11);break;
                }
                d.Pop();d.Pop();
            });
        }
        static void Braid(DrawingContext d,double x,double y,double span,int num){
            var rib=Line(ColorInk("#BD9186"),1.1);
            for(int i=0;i<num;i++){
                d.PushTransform(new TranslateTransform(x+i*span,y+i*20));
                Path(d,ivory,rib,"M0 9 Q-14 1 -11 -10 Q2 -5 0 9Z M0 19 Q-1 5 13 0 Q13 11 0 19Z");
                Cord(d,shine,1.8,"M-9 -6 L-3 3 M9 3 L3 11 M-15 -12 V9 M16 -12 V9");
                d.Pop();
            }
        }
        // Project the actual wardrobe textile onto the rounded side of the
        // torso. Keep the silhouette, belt, patterned front and hem in one
        // continuous UV domain. The projection is cached per walking rig.
        internal BitmapSource Torso(){
            const int n=512;
            var src=new byte[n*n*4];
            Tailor.Piece(style).CopyPixels(src,n*4,0);
            var dst=new byte[src.Length];
            bool shortSkirt=style==Outfit.Byte||style==Outfit.Snow;
            // Use the same waist and hem heights (in standing units) as Idle.
            double drop=big?(shortSkirt?232:286):(shortSkirt?209:239);
            double bottom=(big?163:169)+drop;
            double length=style==Outfit.Byte?457:475;
            double width=(big?.84:.87)*(shortSkirt?.95:1);
            var radii=new double[n];
            for(int y=0;y<n;y++){
                int a=0,b=n-1;
                while(a<b && src[(y*n+a)*4+3]<90)a++;
                while(b>a && src[(y*n+b)*4+3]<90)b--;
                radii[y]=Math.Max(50,(b-a)*.5);
            }
            for(int y=0;y<n;y++){
                double h=y-32;
                double v=(h+12)*length/(bottom+12)+17;
                if(v<0||v>=n-1)continue;
                double flare=Smooth((h-145)/(bottom-145));
                double bust=1-Smooth(Math.Abs(h-86)/82);
                double cx=6*bust-13*flare;
                double scale=width*(1-.09*bust+.035*flare);
                double radius=0;
                for(int j=-14;j<=14;j++)radius+=radii[Math.Max(0,Math.Min(n-1,(int)v+j))]*(15-Math.Abs(j));
                radius/=225;
                // Offset the front embroidery toward the leading side, with
                // positive slope through the entire visible arc.
                double k=.38-.12*flare;
                for(int x=0;x<n;x++){
                    double u=(x-256-cx)/scale;
                    double t=Math.Max(-1,Math.Min(1,u/radius));
                    double q=(1-Math.Sqrt(1-4*k*(t-k)))/(2*k);
                    double sx=256+u+(q-t)*radius;
                    double sy=v+flare*(8*t+3*t*t);
                    if(sx<0||sx>=n-1||sy<0||sy>=n-1)continue;
                    int i=(int)sx,j=(int)sy;
                    int at=4*(j*n+i),to=4*(y*n+x);
                    double a=sx-i,b=sy-j;
                    double shade=.99+.04*t-.15*t*t;
                    for(int c=0;c<4;c++,at++){
                        double hi=src[at]*(1-a)+src[at+4]*a;
                        double lo=src[at+n*4]*(1-a)+src[at+n*4+4]*a;
                        dst[to+c]=(byte)((hi*(1-b)+lo*b)*(c==3?1:shade)+.5);
                    }
                }
            }
            var body=BitmapSource.Create(n,n,96,96,PixelFormats.Pbgra32,null,dst,n*4);
            body.Freeze();return body;
        }
        static double Smooth(double t){
            t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);
        }
        internal BitmapSource Sleeve(BitmapSource source){
            return Tile(delegate(DrawingContext d){
                // Only the fixed hand beyond the wrist. This is below the cuff,
                // so swinging the shoulder cannot uncover a gap or a second hand.
                d.PushClip(Geometry.Parse(big?
                    "M261 304 L277 282 L367 341 V395 H263Z":
                    "M238 301 L259 282 L342 328 V392 H248Z"));
                d.DrawImage(source,cell);d.Pop();
                if(!big)d.PushTransform(new MatrixTransform(.93,0,-.11,.97,29,11));
                if(style==Outfit.Spring||style==Outfit.Dream){
                    Path(d,cloth,edge,"M149 67 C146 14 206 1 222 37 C251 95 211 158 261 215 Q283 249 277 283 Q252 306 223 316 Q177 292 184 219 Q163 193 165 161Z");
                    if(style==Outfit.Dream){
                        Path(d,azure,edge,"M146 105 Q110 65 147 33 Q183 6 221 31 Q253 55 231 103 Q219 125 190 134 Q166 136 146 105Z");
                        Cord(d,trim,8,"M158 124 Q201 137 234 96");
                        Cord(d,shine,3,"M147 49 Q161 25 195 32 M163 57 Q170 45 186 42");
                        Emblem(d,179,76,23);
                        Path(d,azure,edge,"M166 165 Q205 166 231 124 Q231 193 323 253 Q277 301 237 310 Q212 342 179 325 Q202 264 166 165Z");
                        Cord(d,milk,13,"M186 315 Q212 321 235 299 Q285 286 312 251");
                        for(int i=0;i<7;i++)Star(d,201+54*Math.Sin(i*.94)*.4+i*6,178+((i*27)%94),7+i*.4,i%2==0?gold:milk);
                    }else{
                        Path(d,satin,edge,"M162 116 Q210 120 235 87 Q239 183 298 268 Q267 272 245 319 Q207 351 148 370 Q183 298 162 116Z");
                        Cord(d,trim,9,"M161 355 Q232 323 253 288 Q272 268 290 263");
                        Cord(d,trim,3,"M169 339 Q218 314 240 280 Q270 251 280 250");
                        Cord(d,trim,5.4,"M155 94 Q210 113 228 75");
                        Cord(d,shine,6,"M187 211 Q203 264 193 308 M200 127 Q207 170 240 217");
                        Flower(d,202,283,19); Flower(d,224,247,15);
                        Emblem(d,182,63,24);
                    }
                }else{
                    Path(d,cloth,edge,"M144 65 Q138 30 168 21 Q207 9 227 45 Q251 90 234 140 Q252 145 248 165 Q285 213 291 262 Q280 304 243 305 Q196 289 179 201 Q133 168 144 65Z");
                    Path(d,dim,null,"M156 79 Q165 159 231 144 L198 163 L243 155 Q203 179 190 175 L231 232 Q247 267 290 253 L238 293 Q189 239 181 200 Q148 151 156 79Z");
                    Cord(d,light,4,"M170 39 Q193 20 218 52 M183 51 Q216 53 218 98 M198 168 L232 150 M224 186 Q247 194 259 218 M220 239 Q227 250 241 252");
                    if(style==Outfit.Byte){
                        Cord(d,trim,6,"M152 53 Q139 144 178 178 Q191 247 236 273");
                        Cord(d,shine,3,"M179 167 Q199 172 246 154 M197 197 L221 189 M205 244 Q219 249 247 240");
                        d.DrawRoundedRectangle(ink,Line(trim,2.6),new Rect(158,62,65,56),12,12);
                        Emblem(d,190,90,24);
                    }else if(style==Outfit.Lab){
                        Cord(d,dim,4,"M174 32 Q156 78 168 124 M189 185 Q204 183 228 169 M198 208 L241 193");
                        d.DrawRoundedRectangle(white,Line(jade,3.2),new Rect(159,63,60,72),6,6);
                        d.DrawRoundedRectangle(jade,null,new Rect(159,63,60,15),4,4);
                        Emblem(d,189,105,24);
                    }else{
                        Braid(d,181,43,1.5,6);Braid(d,213,170,11,5);
                        Cord(d,dim,2.1,"M172 182 Q201 185 231 153 M166 168 L202 176");
                    }
                }
                Path(d,style==Outfit.Dream?milk:cloth,edge,"M229 276 Q254 272 278 249 L296 285 Q279 309 246 314Z");
                Cord(d,style==Outfit.Dream?azure:trim,6,"M245 306 Q278 299 291 280");
                if(!big)d.Pop();
            });
        }
    }
}
