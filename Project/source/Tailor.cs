using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // Clothes live in the shoulder, elbow and hip frames used by the character.
    // The torso and skirt are painted as one piece. The hands and shoes remain
    // the original layers, so poses, fingers and planted ankles never scale with the dress.
    internal sealed class Tailor {
        readonly Outfit suit;
        readonly bool tall;
        static BitmapSource atlas;
        static readonly BitmapSource[] pieces=new BitmapSource[6];
        readonly BitmapSource dress;
        readonly Brush cloth,shine,lining,ink,trim,accent,metal;
        readonly Pen edge;
        readonly double half,drop;
        static Geometry Path(string s){var p=Geometry.Parse(s);p.Freeze();return p;}
        static Brush B(string s){return Stage.Ink(s);}
        static Brush Fabric(string a,string b,string c,string e){
            var bsh=new LinearGradientBrush();
            bsh.StartPoint=new Point(0,.1);bsh.EndPoint=new Point(1,.22);
            bsh.GradientStops.Add(new GradientStop(Stage.ColorOf(a),0));
            bsh.GradientStops.Add(new GradientStop(Stage.ColorOf(b),.36));
            bsh.GradientStops.Add(new GradientStop(Stage.ColorOf(c),.68));
            bsh.GradientStops.Add(new GradientStop(Stage.ColorOf(e),1));
            bsh.Freeze();return bsh;
        }
        static Pen PenOf(Brush b,double w){
            var p=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
        }
        internal static BitmapSource Piece(Outfit outfit){
            int k=(int)outfit;
            if(pieces[k]!=null)return pieces[k];
            if(atlas==null){
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Dresses.png")){
                    var a=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    if(a.PixelWidth!=1536||a.PixelHeight!=1024)throw new FormatException("Dresses.png");
                    atlas=new FormatConvertedBitmap(a,PixelFormats.Pbgra32,null,0);atlas.Freeze();
                }
            }
            var b=new CroppedBitmap(atlas,new Int32Rect((k%3)*512,(k/3)*512,512,512));b.Freeze();
            return pieces[k]=b;
        }
        internal Tailor(Outfit identity,bool big){
            tall=big;suit=identity;dress=Piece(suit);
            metal=Fabric("#B36539","#FFF0A3","#FFDB70","#B66433");
            switch(suit){
                case Outfit.Byte:
                    ink=B("#191838");shine=B("#847EB4");lining=B("#2A284C");trim=B("#5FE9DC");accent=B("#273256");
                    cloth=Fabric("#201D40","#504B7C","#33335D","#1D1D3F");
                    half=big?215:230;drop=big?231:209;break;
                case Outfit.Snow:
                    ink=B("#9B6876");shine=B("#FFFDEF");lining=B("#CA9D96");trim=B("#E59886");accent=B("#DB907E");
                    cloth=Fabric("#C19291","#FFF5E3","#F9E1D1","#BE8785");
                    half=big?222:244;drop=big?235:209;break;
                case Outfit.Lab:
                    ink=B("#625B91");shine=B("#FFFFFF");lining=B("#A698CC");trim=B("#2F8E9B");accent=B("#236A84");
                    cloth=Fabric("#A598CD","#FCFBFF","#EDEFFF","#B4ABD9");
                    half=big?218:238;drop=big?284:221;break;
                case Outfit.Spring:
                    ink=B("#721739");shine=B("#FFAB87");lining=B("#8A1640");trim=metal;accent=B("#DA2536");
                    cloth=Fabric("#8A1837","#F94648","#CF253C","#8D1237");
                    half=big?224:245;drop=big?283:238;break;
                default:
                    ink=B("#7369AB");shine=B("#F6FCFF");lining=B("#9986C9");trim=B("#FFF5EA");accent=B("#6597DF");
                    cloth=Fabric("#8484CA","#E6F2FF","#A5C4FE","#847ECB");
                    half=big?221:244;drop=big?292:246;break;
            }
            edge=PenOf(ink,2.2);
        }
        static readonly Geometry legsN=Path("M162 843 L293 843 Q283 897 273 951 Q285 1000 267 1106 L280 1103 L275 1118 L291 1128 L296 1150 L277 1154 L286 1219 L164 1219 L177 1151 L161 1152 L167 1126 L184 1114 L183 1101 L190 1104 Q171 1019 182 955 Q173 900 162 843Z");
        static readonly Geometry legsQ=Path("M137 848 L293 848 Q280 906 270 948 Q282 1012 265 1065 L279 1068 L273 1085 L302 1097 L298 1128 L277 1128 L284 1208 L144 1208 L152 1127 L131 1130 L125 1101 L156 1086 L152 1066 L160 1068 Q148 1004 159 950 Q143 890 137 848Z");
        // Smooth stockings replace the clipped edge of the train around the calves.
        // The ankle and boot are kept in the source atlas's coordinate frame.
        static readonly Geometry stockingN=Path("M-63 786 C-65 857 -54 901 -48 952 C-59 995 -45 1060 -42 1119 L-4 1119 C-4 1059 2 990 -2 952 Q3 849 1 786Z");
        static readonly Geometry stockingQ=Path("M-78 798 Q-82 862 -60 950 C-71 997 -60 1045 -55 1082 L-5 1082 Q0 1008 -2 951 L1 798Z");
        static readonly Geometry glintN=Path("M-46 976 Q-49 1011 -36 1068 Q-41 1010 -40 990Z M-49 899 Q-43 926 -39 939 Q-47 933 -49 899Z");
        static readonly Geometry glintQ=Path("M-55 967 Q-64 1018 -47 1050 Q-54 1000 -47 981Z M-66 894 Q-62 924 -51 941 Q-63 935 -66 894Z");
        static readonly Geometry bootN=Path("M150 1102 L193 1102 L202 1111 L215 1105 L228 1112 L242 1105 L255 1111 L264 1102 L307 1102 L307 1220 L150 1220Z");
        static readonly Geometry bootQ=Path("M111 1066 L178 1066 L186 1071 L204 1069 L216 1078 L227 1069 L245 1071 L253 1066 L309 1066 L309 1220 L111 1220Z");
        static Brush Stockings(){
            var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
            b.GradientStops.Add(new GradientStop(Stage.ColorOf("#A97CCF"),.05));
            b.GradientStops.Add(new GradientStop(Stage.ColorOf("#D5BFF2"),.28));
            b.GradientStops.Add(new GradientStop(Stage.ColorOf("#F7EFFF"),.54));
            b.GradientStops.Add(new GradientStop(Stage.ColorOf("#F0DFFF"),.77));
            b.GradientStops.Add(new GradientStop(Stage.ColorOf("#C8A5E8"),1));b.Freeze();return b;
        }
        static readonly Brush sheer=Stockings(),glint=B("#FFFFFA");
        static readonly Pen stitch=PenOf(B("#9072B5"),1.8);
        static readonly Brush neck=Fabric("#DC8899","#FFE5DC","#FFDFDA","#DD8D92");
        static readonly Geometry fold=Path("M-21 6 Q-19 25 3 43 M-20 23 Q-4 35 7 32");
        static readonly Geometry ribbon=Path("M-39 90 Q2 88 37 70 T83 48"),thread=Path("M-35 80 Q7 76 26 65 T76 39");
        static readonly Geometry handsN=Path("M870 481 L876 476 L892 484 L879 519 L849 550 L833 578 L817 570 L818 543 L840 509 L861 493Z M1194 483 L1208 477 L1218 495 L1240 516 L1257 542 L1256 573 L1244 577 L1233 557 L1205 523Z");
        static readonly Geometry handsQ=Path("M881 446 L901 457 L896 508 L884 516 L884 490 L854 532 L834 523 L839 499 L854 473Z M1191 456 L1210 447 L1230 471 L1259 512 L1252 531 L1238 525 L1212 490 L1208 514 L1198 508Z");
        static readonly Geometry upper=Path("M-38 1 Q-41 -38 -13 -43 C21 -50 36 -29 40 -5 L53 67 Q63 91 45 111 Q16 123 -16 107 L-35 48Z");
        static readonly Geometry fore=Path("M-33 4 Q-27 -27 7 -32 Q39 -32 44 4 C51 30 72 41 68 63 Q72 77 55 88 L24 100 Q-6 97 -10 81 Q-24 51 -33 4Z");
        static readonly Geometry bell=Path("M-34 1 Q-25 -32 5 -33 Q38 -38 43 -4 Q62 24 90 46 Q81 62 67 68 Q72 83 51 88 Q36 104 16 97 Q2 113 -18 103 Q-34 109 -42 96 Q-21 44 -34 1Z");
        static readonly Geometry cuff=Path("M-4 77 Q30 72 63 50 L73 65 Q47 91 8 97Z");
        static readonly Geometry seam=Path("M-25 -11 Q-17 -23 -2 -24 M-21 59 Q-9 62 -3 74 M-17 61 Q-5 59 12 67 M43 79 Q29 87 7 85");
        static readonly Geometry sprig=Path("M0 20 C-5 5 -18 0 -13 -16 Q2 -12 0 13 Q4 -18 15 -20 Q19 -5 0 20");
        static readonly Geometry moon=Path("M5 -22 A23 23 0 1 0 22 6 A19 19 0 0 1 5 -22Z");
        static readonly Geometry heart=Path("M0 15 C-4 10 -23 2 -15 -11 Q-7 -20 0 -10 Q7 -20 15 -11 C23 2 5 12 0 15Z");
        static readonly Geometry icon=Path("M-9 -8 L-19 1 L-10 9 M10 -9 L19 -1 L10 9 M4 -13 L-4 13");
        static readonly Brush pearl=B("#FFFFF7"),gold=B("#FFDC84"),dark=B("#643B66");
        static readonly Pen rim=PenOf(pearl,2.6);
        void Blossom(DrawingContext d,double x,double y,double k,Brush colour){
            d.PushTransform(new MatrixTransform(k,0,0,k,x,y));
            for(int i=0;i<5;i++){
                d.PushTransform(new RotateTransform(72*i+6));
                d.DrawEllipse(colour,new Pen(ink,1.7),new Point(0,-14),11,14);
                d.DrawEllipse(pearl,null,new Point(-3,-22),3.7,2);d.Pop();
            }
            d.DrawEllipse(metal,null,new Point(),7.5,7.5);
            Stage.Star(d,-3,-2,7,pearl);d.Pop();
        }
        // The same shoulder displacement and breath are used for sleeve caps,
        // the neckline, and the chest. Feet are independent of all three.
        internal void Body(DrawingContext d,BitmapSource legs,double breath,double breeze,double waist,double shoulder,double turn,double bow,double skirt){
            double scale=tall?617.0/522:441.0/516;
            double xx=tall?.95:scale;
            d.PushTransform(new MatrixTransform(xx,0,0,scale,-xx*(tall?228:216),-scale*(tall?1216:1202)));
            for(int side=-1;side<=1;side+=2){
                d.PushTransform(new MatrixTransform(side,0,0,1,tall?228:216,0));
                d.DrawGeometry(sheer,stitch,tall?stockingN:stockingQ);
                d.PushOpacity(.56);d.DrawGeometry(glint,null,tall?glintN:glintQ);d.Pop();
                d.Pop();
            }
            d.PushClip(tall?bootN:bootQ);
            d.PushClip(tall?legsN:legsQ);
            d.DrawImage(legs,new Rect(0,tall?645:642,legs.PixelWidth,legs.PixelHeight));
            d.Pop();d.Pop();d.Pop();
            double top=shoulder-(tall?38:31)+.24*bow;
            double tilt=turn*.01745;
            double wh=waist+drop-top;
            double ky=wh/(suit==Outfit.Byte?457:475);
            d.PushTransform(new MatrixTransform(1,0,-tilt,1,tilt*waist,0));
            double lean=breeze*(tall?.58:.82);
            d.PushTransform(new RotateTransform(lean+skirt*.28,0,waist));

            d.DrawEllipse(neck,null,new Point(0,shoulder+4),36,53);
            for(int side=-1;side<=1;side+=2){
                double x=(tall?87.4:82.8)*side,cap=waist-(tall?65:52)-1.6*breath+bow*.42;
                var seg=new Point(side*(tall?64:66),top+75);
                d.DrawLine(PenOf(ink,56),seg,new Point(x,cap));
                d.DrawLine(PenOf(cloth,53),seg,new Point(x,cap));
            }
            d.DrawImage(dress,new Rect(-half,top-17*ky,half*2,ky*512));
            d.Pop();d.Pop();
        }
        internal void Hand(DrawingContext d,BitmapSource source,int side){
            d.PushClip(tall?handsN:handsQ);
            d.PushClip(new RectangleGeometry(new Rect(side>0?1150:800,410,220,180)));
            d.DrawImage(source,new Rect(tall?819:836,tall?123:144,source.PixelWidth,source.PixelHeight));
            d.Pop();d.Pop();
        }
        internal void Arm(DrawingContext d,BitmapSource hands,int side,double x,double y,double angle,bool chin){
            double ex=tall?(side<0?898:1179):(side<0?921:1179);
            double ey=chin?(tall?379:365):(tall?409:397);
            bool loose=suit==Outfit.Spring||suit==Outfit.Dream;
            d.PushTransform(new MatrixTransform(side,0,0,(ey-y)/102,x,y));
            d.DrawGeometry(cloth,edge,upper); d.DrawGeometry(null,PenOf(shine,2.6),seam);
            if(suit==Outfit.Byte||suit==Outfit.Lab){
                d.DrawLine(PenOf(ink,15),new Point(30,-1),new Point(37,44));
                d.DrawLine(PenOf(trim,7),new Point(30,1),new Point(37,43));
            }
            if(suit==Outfit.Lab){
                d.DrawRoundedRectangle(accent,edge,new Rect(-14,-11,41,34),7,7);
                d.DrawEllipse(pearl,null,new Point(6,6),11,4);
                d.DrawEllipse(pearl,null,new Point(6,6),4,11);
            }
            if(suit==Outfit.Spring)Blossom(d,14,16,.62,pearl);
            if(suit==Outfit.Dream)Stage.Star(d,13,10,15,gold);
            if(suit==Outfit.Snow){
                d.DrawGeometry(lining,null,sprig);d.PushTransform(new TranslateTransform(6,32));
                d.DrawGeometry(lining,null,sprig);d.Pop();
            }
            d.Pop();
            d.PushTransform(new RotateTransform(side*angle,ex,ey));
            Hand(d,hands,side);
            double anchor=tall?(side<0?879:1202):(side<0?891:1202);
            double k=(tall?489:456)-ey;
            double slant=((anchor-ex)*side-29)/82.0;
            d.PushTransform(new MatrixTransform(side,0,side*slant,k/82.0,ex,ey));
            d.DrawGeometry(cloth,edge,loose?bell:fore);
            d.DrawGeometry(null,PenOf(shine,3),fold);
            if(loose){
                d.DrawGeometry(null,PenOf(trim,6),ribbon);
                d.DrawGeometry(null,PenOf(trim,2.4),thread);
                if(suit==Outfit.Spring)Blossom(d,30,26,.67,pearl);
                else {Stage.Star(d,25,29,19,gold);Stage.Star(d,5,53,11,pearl);}
            }else{
                d.DrawGeometry(suit==Outfit.Byte?lining:cloth,edge,cuff);
                d.DrawLine(PenOf(trim,5),new Point(8,83),new Point(62,61));
                if(suit==Outfit.Snow){
                    for(int j=0;j<6;j++)d.DrawLine(PenOf(lining,2),new Point(6+j*9,79-3*j),new Point(11+j*9,91-3.5*j));
                }
            }
            d.Pop();d.Pop();
        }
        internal void Pin(DrawingContext d){
            double x=tall?367:362,y=tall?300:270;
            d.PushTransform(new TranslateTransform(x,y));
            if(suit==Outfit.Spring){
                Blossom(d,0,0,1.32,accent);Blossom(d,28,24,.54,pearl);
                d.DrawLine(PenOf(metal,6),new Point(5,28),new Point(11,90));
                d.DrawEllipse(gold,edge,new Point(11,85),9,11);
                d.DrawLine(PenOf(accent,12),new Point(11,97),new Point(13,128));
            }else if(suit==Outfit.Snow){
                d.DrawEllipse(accent,rim,new Point(),27,27);
                for(int i=0;i<3;i++){
                    d.PushTransform(new RotateTransform(i*60));
                    d.DrawLine(PenOf(pearl,4),new Point(-19,0),new Point(19,0));d.Pop();
                }
                d.DrawEllipse(pearl,rim,new Point(22,31),13,13);
            }else {
                d.DrawEllipse(accent,PenOf(pearl,4),new Point(),26,26);
                if(suit==Outfit.Byte)d.DrawGeometry(null,PenOf(trim,4.5),icon);
                if(suit==Outfit.Dream){d.DrawGeometry(metal,null,moon);Stage.Star(d,9,-8,9,pearl);}
                if(suit==Outfit.Lab){
                    d.DrawEllipse(pearl,null,new Point(),6,6);
                    for(int j=0;j<3;j++){
                        d.PushTransform(new RotateTransform(j*60));
                        d.DrawEllipse(null,PenOf(pearl,2.1),new Point(),21,8);d.Pop();
                    }
                }
            }
            Stage.Star(d,19,-21,12,pearl);d.Pop();
        }
    }
}