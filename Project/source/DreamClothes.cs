using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
    // One tailoring pass per sleep sheet, before cutting out the articulated
    // hand, ear, face, hem and chest. The garment therefore moves with each joint.
    internal static class DreamClothes {
        sealed class Cut {
            internal Geometry Top,Skirt,Seam;
            internal Geometry[] Protected;
            internal double X,Y,Angle,Sx,Sy,PinX,PinY,Size;
            internal Cut(string sleeves,string hem,string keep,string piping,
                    double x,double y,double angle,double sx,double sy,double pinX,double pinY,double size){
                Top=Path(sleeves);Skirt=Path(hem);Seam=Path(piping);
                // Fingers and tail overlap. Draw each path individually to avoid even-odd holes.
                var parts=keep.Split(new[]{'M'},StringSplitOptions.RemoveEmptyEntries);
                Protected=Array.ConvertAll(parts,delegate(string part){return Path("M"+part);});
                X=x;Y=y;Angle=angle;Sx=sx;Sy=sy;PinX=pinX;PinY=pinY;Size=size;
            }
        }
        static Geometry Path(string s){
            if(s==null)return null;
            var g=Geometry.Parse(s);g.Freeze();return g;
        }
        // Chambers are traced in the two rig coordinate systems. Closed holdouts
        // protect the fingers, knees, hair, wings and the tail curled across the lap.
        static Cut[] Adult(){
            return new[]{
                new Cut(
                "M238,141 Q206,125 202,171 Q198,203 191,237 Q194,276 217,296 L253,310 L252,265 L276,230 L291,210 L286,196 L279,211 Q272,197 263,194 L274,173 L261,151Z M276,174 Q295,150 307,151 L330,156 L344,174 L354,187 L364,195 L379,199 L382,218 L402,246 L394,245 L413,282 L448,317 L435,326 L442,344 L376,349 L307,287 L303,260 L298,229 L295,204 L284,197Z",
                "M306,269 Q277,289 264,304 Q234,342 182,358 Q161,378 124,389 L50,410 L61,461 L579,461 L590,402 Q522,384 493,368 L449,348 L414,330 L356,277Z",
                "M234,155 Q250,134 269,119 Q291,109 298,138 L265,154 L246,195 L241,201Z M375,332 Q377,313 400,327 Q423,337 420,355 L393,349 L382,350Z",
                "M104,410 C201,414 231,376 298,317 M290,416 Q359,390 381,348 M456,368 Q475,392 515,395",
                329,158,-9,.87,1.01,377,391,27),
                new Cut(
                "M751,252 L769,245 L786,246 L790,227 L808,224 L824,225 L851,245 L863,219 Q887,202 899,248 Q923,247 918,272 Q934,292 928,312 L945,358 L925,379 L953,412 Q912,430 884,416 L850,421 L861,372 L850,356 L842,336 L866,322 L833,317 Q808,329 798,302 L798,359 Q755,382 714,345 L734,314 L724,303 L742,292Z",
                "M929,274 Q957,262 985,264 Q1030,265 1056,277 Q1131,315 1247,343 L1256,445 L741,446 L719,396 Q760,377 812,355 L852,328 L861,322 L892,297Z",
                "M774,207 L792,214 L784,265 L775,291 L764,282 L774,235 L751,227 L749,203Z M853,333 Q830,337 813,353 Q800,370 804,386 L816,391 L828,371 L846,355 L863,346Z",
                "M947,281 Q1025,279 1067,311 T1212,354 M969,339 Q999,357 1039,398 M769,409 Q783,412 815,398",
                809,227,-19,.81,.79,1004,336,29),
                new Cut(
                "M177,667 L199,666 L227,679 L235,658 L228,643 Q218,633 235,608 Q256,597 276,632 L285,652 L304,639 L328,642 L329,693 Q302,689 276,706 L290,719 L274,733 H176 L185,716 Q166,707 177,667Z",
                "M172,685 L128,673 L91,691 L74,735 L626,742 L636,684 Q565,700 504,661 Q417,583 375,594 Q342,602 313,636 L329,691 Q305,704 268,711 L215,723Z",
                "M125,666 L195,646 L182,692 L121,674Z M262,613 Q278,618 314,644 L298,654 L277,636Z M277,715 Q298,684 338,706 L361,732 L293,729Z",
                "M327,660 Q372,611 409,619 T572,705 M385,677 Q410,669 430,690 T531,716",
                0,0,0,0,0,398,657,29),
                new Cut(
                "M797,667 L818,642 L847,643 L859,631 L866,606 L862,590 Q884,573 910,597 L916,626 L900,637 L914,665 Q900,687 896,710 L923,735 L788,740 L811,720 Q788,714 778,696Z",
                "M925,624 Q987,565 1027,562 Q1108,545 1150,610 Q1192,669 1246,691 L1240,751 L882,754 L851,733 L892,693 Q910,644 925,624Z",
                "M822,646 Q792,641 770,661 L768,683 L795,669 L823,663Z M935,741 Q920,697 964,687 Q1005,677 1060,678 Q1135,676 1138,626 Q1168,679 1114,705 Q1087,718 982,717 L945,730Z",
                "M920,646 Q994,601 1061,584 T1182,650 M949,652 Q1015,610 1078,632",
                0,0,0,0,0,1031,623,28),
                new Cut(
                "M183,972 L208,963 L221,984 L244,963 L250,966 L261,959 L289,936 L301,971 L313,956 Q343,942 338,991 L348,1000 L339,1014 L358,1049 L343,1049 L371,1121 L398,1165 L372,1161 L360,1177 L286,1174 L277,1120 L294,1080 L268,1064 L249,1043 L237,1017 L221,1005 L217,1026 L226,1057 L220,1058 L234,1100 L203,1119 L207,1152 L156,1139 L164,1104 L140,1062 L157,1022 L154,987Z",
                "M269,1068 L290,1078 L335,1057 Q401,1105 444,1115 L592,1166 L603,1247 L48,1246 L46,1191 Q148,1173 190,1150 Q253,1104 269,1068Z",
                "M199,947 L230,925 L245,943 L215,962 L204,1009 L194,1002 L188,985Z M303,1159 Q291,1176 293,1190 L310,1183 L337,1198 L350,1183 Q324,1158 303,1159Z M226,972 L243,962 Q263,968 248,1013 L238,1016Z",
                "M92,1207 Q173,1207 242,1158 T290,1113 M343,1125 Q407,1184 517,1202",
                268,963,-11,.85,.98,418,1173,26),
                new Cut(
                "M798,836 L807,836 L875,895 L891,906 L931,924 L948,926 L985,902 L1007,873 L1046,824 L1061,846 L1065,899 L1055,917 L1065,950 L1050,971 L1047,991 L1020,968 L998,943 L992,957 L1006,977 L1004,1005 L983,1057 L927,1059 L912,1013 L905,975 L887,944 L869,955 L848,936 L847,1004 Q807,984 790,937 L801,924 Q773,891 798,836Z",
                "M926,1042 Q900,1079 806,1119 Q723,1179 665,1186 L665,1253 L1222,1251 L1227,1179 Q1150,1171 1114,1140 L996,1063 L979,1047Z",
                "M784,817 L808,837 L799,869 L783,851 L749,844 L731,807Z M1040,825 L1074,798 L1100,822 L1067,836 L1058,853 Z",
                "M734,1200 Q791,1189 894,1119 M832,1225 Q894,1214 963,1156 M999,1085 Q1060,1153 1162,1178",
                942,925,-10,.84,1.08,1012,1184,31)
            };
        }
        static Cut[] Little(){
            return new[]{
                new Cut(
                "M180,252 L204,252 L229,277 L235,285 L235,307 L243,302 L240,276 L250,263 L273,267 L289,266 L305,278 L301,302 L309,299 L314,279 L318,292 L326,302 L321,313 Q349,330 349,345 L381,369 L365,383 L302,374 L280,342 L234,342 L229,289 L213,323 L202,358 L175,359 L145,340 L153,329 L139,311 L147,287 L150,265Z",
                "M239,337 Q201,354 157,392 Q149,413 95,428 L71,492 L485,488 L478,451 L428,424 L393,394 L353,373 L297,338Z",
                "M188,261 L184,293 L212,260 L236,242 L236,224 L197,221Z M306,378 Q314,354 331,363 Q351,363 342,395 L310,391Z M252,414 Q280,380 336,378 Q393,376 384,426 Q372,457 332,433 Q301,399 263,441Z M207,446 Q217,413 244,412 Q270,410 274,432 Q291,407 328,423 L336,442 Q316,452 312,480 Q291,495 274,476 Q265,489 236,483 Q230,454 207,447Z",
                "M115,450 Q168,435 195,402 L259,354 M351,439 Q392,454 420,451",
                273,266,1,.62,.66,187,416,19),
                new Cut(
                "M709,347 L751,311 L777,268 L796,263 L810,270 L834,265 L836,288 L855,313 L847,319 L857,363 L862,361 L869,390 L833,402 L800,351 L742,359 L708,387 L673,397Z",
                "M807,347 Q888,385 933,435 L976,453 L974,489 L580,490 L585,443 Q658,407 713,349Z",
                "M700,334 Q672,313 712,277 Q804,235 805,350 Q812,388 759,418 L723,460 Q668,440 701,392 Q717,370 758,336 Q746,271 700,334Z M731,343 Q747,291 760,291 Q781,283 781,310 L753,331 L752,349Z M762,331 Q769,323 781,321 L801,327 L805,359 L761,352Z M725,449 Q735,422 757,422 Q780,423 782,433 Q796,403 833,418 L843,447 Q823,455 821,480 Q795,490 784,476 Q767,492 749,480 Q747,459 725,449Z",
                "M626,444 Q693,406 713,377 M840,391 Q907,448 933,446",
                787,268,-1,.59,.64,872,430,19),
                new Cut(
                "M199,800 Q174,793 161,822 L142,841 L151,851 Q133,882 90,894 L114,908 L162,912 L197,839 L312,824 L338,860 L367,872 L399,860 L364,836 L354,813 L366,803 L340,772 L314,786 L293,803 L265,810 L223,803Z",
                "M148,877 Q121,912 51,957 L115,958 L156,969 L295,972 L426,976 L477,936 Q431,916 406,880 Q442,837 365,847 L324,832 L260,827 L178,873Z",
                "M200,820 Q214,788 248,813 Q278,788 294,807 L302,823 L272,834 L207,825Z M178,941 Q136,925 165,870 Q195,820 244,822 L301,819 L326,851 Q278,852 233,873 Q208,885 188,929Z M209,930 L210,909 Q222,906 234,890 Q251,887 265,901 Q268,864 293,871 Q304,873 318,890 L298,935 Q281,932 269,942 Q244,946 229,932Z",
                "M122,939 Q153,951 166,947 M224,899 Q299,850 328,872 Q398,917 407,915",
                0,0,0,0,0,359,911,20),
                new Cut(
                "M688,800 L716,813 L731,811 L759,777 Q797,737 798,795 L805,816 L782,831 L806,837 L766,863 L700,876 L690,849 L675,850Z",
                "M793,831 Q864,809 917,862 Q926,908 972,936 L933,966 L847,969 L764,976 L693,969 L583,971 L644,924 L675,882 L742,863Z",
                "M694,817 L682,814 L659,812 L652,792 L676,781 L690,787Z M627,899 Q581,833 666,775 L694,819 Q690,866 732,869 Q649,891 655,926Z",
                "M687,931 Q733,866 823,856 T907,893 M775,925 Q825,885 892,944",
                0,0,0,0,0,817,908,25),
                new Cut(
                "M176,1273 L193,1262 L224,1292 L235,1300 L234,1336 L242,1326 L240,1298 L265,1297 L294,1301 L300,1312 L300,1332 L313,1327 L313,1312 L321,1335 L339,1359 L363,1373 L382,1405 L342,1416 L300,1395 L296,1371 L235,1371 L225,1315 L216,1341 L209,1371 L195,1386 L165,1377 L164,1366 L138,1337 L149,1304Z",
                "M241,1363 Q203,1382 156,1418 Q127,1444 96,1456 L71,1518 L485,1514 L478,1477 L428,1450 L393,1420 L353,1399 L297,1364Z",
                "M179,1275 Q191,1244 215,1246 L228,1263 L202,1280 L184,1326 L178,1315Z M306,1404 Q314,1380 331,1389 Q351,1389 342,1421 L310,1417Z M256,1439 Q279,1402 336,1404 Q395,1401 383,1455 Q368,1477 330,1460 Q299,1425 263,1467Z M207,1472 Q217,1439 244,1438 Q270,1436 274,1457 Q291,1433 328,1449 L336,1468 Q316,1478 312,1506 Q291,1521 274,1502 Q265,1515 236,1509 Q230,1480 207,1473Z",
                "M115,1476 Q168,1461 195,1428 L259,1380 M351,1465 Q392,1480 420,1477",
                273,1296,1,.62,.63,187,1442,19),
                new Cut(
                "M658,1206 L747,1271 L779,1278 L807,1275 L840,1250 L879,1221 L892,1242 Q905,1311 881,1331 L856,1339 L842,1298 L824,1311 L806,1362 L748,1363 L736,1316 L709,1300 L685,1337 L651,1321 L641,1282Z",
                "M744,1354 L698,1376 L616,1425 L606,1450 L549,1473 L592,1518 L989,1516 L969,1476 L923,1459 L876,1416 L807,1356Z",
                "M627,1186 L661,1210 L653,1242 L611,1210Z M737,1275 L741,1329 L750,1310 L747,1271Z M820,1273 L824,1296 L814,1314 L810,1275Z M876,1216 L911,1192 L923,1219 L885,1257Z M768,1443 Q796,1398 852,1402 Q909,1401 900,1455 Q888,1486 848,1462 Q817,1428 779,1470Z M721,1474 Q731,1441 758,1440 Q784,1438 788,1460 Q805,1435 842,1451 L850,1470 Q830,1480 826,1508 Q805,1523 788,1504 Q779,1517 750,1511 Q744,1482 721,1475Z",
                "M637,1478 Q680,1469 725,1408 L773,1375 M843,1442 Q890,1474 927,1471",
                780,1279,0,.64,.68,697,1445,19)
            };
        }

        static readonly Color[][] Tints={
            new[]{Colors.White,Colors.White,Colors.White},
            Ramp("#294986","#6699D8","#B9DBFF","#F0F9FF"),
            Ramp("#0A122D","#1B2447","#33426B","#6178A2"),
            Ramp("#985D68","#D99583","#F0BDA4","#FFE4C9"),
            Ramp("#143656","#19647B","#4292A5","#81C9CA"),
            Ramp("#6B122C","#AE1B38","#E84450","#FF9283")
        };
        static readonly Color[] Ivory=Ramp("#7E575D","#CEAB95","#FFE7CF","#FFF9F1");
        static readonly Color[] Cool=Ramp("#4C6686","#94ABC2","#E5F2FB","#FFFFFF");
        static readonly Color[] Plaid=Ramp("#614456","#9E7568","#CCA694","#EACFBB");
        static Color Read(string value){return (Color)ColorConverter.ConvertFromString(value);}
        static Color Mix(Color a,Color b,double amount){
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*amount),(byte)(a.G+(b.G-a.G)*amount),(byte)(a.B+(b.B-a.B)*amount));
        }
        static Color[] Ramp(string shadow,string baseColor,string face,string light){
            var set=new Color[256];var a=Read(shadow);var b=Read(baseColor);var c=Read(face);var d=Read(light);
            for(int i=0;i<256;i++){
                if(i<105)set[i]=a;
                else if(i<193)set[i]=Mix(a,b,(i-105)/88.0);
                else if(i<237)set[i]=Mix(b,c,(i-193)/44.0);
                else set[i]=Mix(c,d,(i-237)/18.0);
            }
            return set;
        }
        static Brush Dye(string value){
            var b=new SolidColorBrush(Read(value));b.Freeze();return b;
        }
        static Brush Glaze(string start,string middle,string end){
            var b=new LinearGradientBrush(Read(start),Read(end),85);b.GradientStops.Add(new GradientStop(Read(middle),.49));b.Freeze();return b;
        }
        static Pen Stitch(string color,double size){
            var p=new Pen(Dye(color),size){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;
        }
        static readonly Brush butter=Glaze("#FFFDF3","#FFE998","#E3A746"),pearl=Glaze("#FFF","#FFF8EE","#D7E4F5"),
            coral=Glaze("#B5616B","#F7AFA0","#C66D77"),ink=Glaze("#414F7B","#253252","#15203B"),
            jade=Glaze("#86F5E7","#56E5D1","#10BEB8"),pool=Glaze("#387D90","#53B5BB","#286478"),
            ruby=Glaze("#950D37","#D32747","#AD1432");
        static readonly Pen edge=Stitch("#76556A91",2.5), gold=Stitch("#FFF1AC",2.5),turq=Stitch("#6CF6DB",3),
                            seam=Stitch("#CCFFFADE",2.6),pink=Stitch("#FFDDCE",2.4),gray=Stitch("#827891A5",2);
        static readonly Geometry moon=Path("M7,-22 C-25,-24 -31,17 -4,23 C9,25 21,18 23,8 C1,18 -12,-7 7,-22Z"),
            spark=Path("M0,-9 Q1,-1 8,0 Q1,1 0,9 Q-1,1 -8,0 Q-1,-1 0,-9Z"),
            code=Path("M-12,-10 L-24,0 L-12,10 M12,-10 L24,0 L12,10 M6,-18 L-6,18"),
            snow=Path("M-15,-15 L15,15 M-15,15 L15,-15 M-22,0 L22,0 M0,-22 L0,22 M-7,-17 L0,-10 L7,-17 M-7,17 L0,10 L7,17 M-17,-7 L-10,0 L-17,7 M17,-7 L10,0 L17,7"),
            petals=Path("M-4,-4 C-28,-30 -2,-39 0,-13 C8,-37 33,-18 10,-4 C37,-9 30,19 6,7 C16,31 -14,35 -4,8 C-25,23 -33,-7 -4,-4Z");
        static void Pin(DrawingContext d,Outfit style,double x,double y,double size){
            double s=size/24;
            d.PushTransform(new MatrixTransform(s,0,0,s,x,y));
            if(style==Outfit.Dream){
                d.DrawGeometry(butter,Stitch("#C6955D",1.8),moon);
                d.PushTransform(new TranslateTransform(12,-7));d.DrawGeometry(pearl,null,spark);d.Pop();
                d.DrawEllipse(pearl,null,new Point(-20,-19),2.7,2.7);
            }else if(style==Outfit.Byte){
                d.DrawRoundedRectangle(ink,Stitch("#42D7C9",2),new Rect(-30,-24,60,48),9,9);
                d.DrawGeometry(null,Stitch("#7EF7E8",5),code);
            }else if(style==Outfit.Spring){
                d.DrawGeometry(butter,Stitch("#A62A3B",1.5),petals);
                d.DrawEllipse(ruby,gold,new Point(),5,5);
                d.DrawEllipse(butter,null,new Point(20,-24),3,3);
            }else if(style==Outfit.Snow){
                d.DrawGeometry(null,Stitch("#FFEBD8",4.7),snow);
            }else{
                d.DrawRoundedRectangle(CoolWhite,gray,new Rect(-23,-21,46,42),3,3);
                d.DrawRectangle(pool,null,new Rect(-22,-20,44,10));
                d.DrawRectangle(jade,null,new Rect(-15,-5,12,18));
                d.DrawLine(Stitch("#3696A3",3),new Point(2,-2),new Point(17,-2));
                d.DrawLine(Stitch("#3696A3",3),new Point(2,8),new Point(13,8));
                d.DrawRoundedRectangle(ink,null,new Rect(-6,-27,12,12),2,2);
            }
            d.Pop();
        }
        static readonly Brush CoolWhite=Glaze("#D8E9F1","#FFFFFF","#D8EBF3");
        static void Collar(DrawingContext d,Outfit style,Cut c){
            if(c.Sx==0)return;
            d.PushClip(c.Top);
            d.PushTransform(new TranslateTransform(c.X,c.Y));
            d.PushTransform(new RotateTransform(c.Angle));
            d.PushTransform(new ScaleTransform(c.Sx,c.Sy));
            if(style==Outfit.Dream){
                for(int i=-1;i<2;i+=2){
                    d.PushTransform(new ScaleTransform(i,1));
                    d.DrawGeometry(pearl,edge,Path("M0,6 Q40,7 48,-10 Q76,36 29,47 Q10,46 0,18Z"));
                    d.DrawGeometry(null,Stitch("#99B4DF",2.2),Path("M7,24 Q26,56 49,31"));
                    d.Pop();
                }
                d.DrawGeometry(Glaze("#4378BC","#769DE5","#345DA0"),seam,Path("M-17,24 L-32,59 L-19,56 L-11,70 L0,34 L12,70 L20,56 L32,60 L14,24Z"));
                Pin(d,style,0,25,16);
                for(int j=0;j<2;j++)d.DrawEllipse(pearl,edge,new Point(0,75+20*j),4.5,4.5);
            }else if(style==Outfit.Byte){
                for(int i=-1;i<2;i+=2){
                    d.PushTransform(new ScaleTransform(i,1));
                    d.DrawGeometry(pool,edge,Path("M0,34 Q20,9 43,-14 Q91,-6 79,35 L27,57Z"));
                    d.DrawGeometry(ink,turq,Path("M-2,32 Q29,22 46,1 Q85,-10 86,38 Q45,33 8,56Z"));
                    d.DrawGeometry(null,seam,Path("M26,39 Q21,63 28,84"));
                    d.DrawEllipse(jade,edge,new Point(28,84),4,6);d.Pop();
                }
                d.DrawGeometry(null,Stitch("#70ECDD",4),Path("M-9,67 L-17,74 L-9,81 M9,67 L17,74 L9,81 M4,62 L-3,84"));
            }else if(style==Outfit.Spring){
                d.DrawGeometry(ruby,gold,Path("M-31,-9 Q0,9 30,-9 L34,19 Q0,32 -34,19Z"));
                d.DrawGeometry(null,gold,Path("M-6,13 Q15,28 32,31 Q57,37 51,77"));
                for(int i=0;i<3;i++){
                    d.PushTransform(new TranslateTransform(24,39+i*24));
                    d.DrawGeometry(null,gold,Path("M-12,0 C-29,-11 -32,13 -12,0 L8,0 C25,-9 25,9 8,0Z"));
                    d.DrawEllipse(butter,gold,new Point(-3,0),3,3);d.Pop();
                }
                Pin(d,style,-22,26,14);
            }else if(style==Outfit.Lab){
                d.DrawGeometry(pool,null,Path("M-36,-6 L34,-6 L13,120 L-19,120Z"));
                for(int i=-1;i<2;i+=2){
                    d.PushTransform(new ScaleTransform(i,1));
                    d.DrawGeometry(CoolWhite,gray,Path("M28,-7 L67,14 L45,33 L61,48 L3,109Z"));
                    d.Pop();
                }
                d.DrawGeometry(null,Stitch("#125467",3),Path("M-16,0 L2,53 L20,1"));
                Pin(d,style,31,72,13);
            }else{
                d.DrawGeometry(coral,pink,Path("M-31,29 L7,20 Q-13,62 1,98 L-31,99 Q-45,70 -31,29Z"));
                d.DrawGeometry(coral,Stitch("#A65568",2),Path("M-68,-7 Q-8,9 61,-11 Q86,30 47,52 Q-4,62 -70,40Z"));
                d.DrawGeometry(null,pink,Path("M-69,1 Q-21,16 62,5 M-64,30 Q-30,45 33,36"));
                Pin(d,style,25,29,16);
            }
            d.Pop();d.Pop();d.Pop();d.Pop();
        }
        static void Trim(DrawingContext d,Outfit style,Cut c){
            d.PushClip(c.Skirt);
            Pen thread=style==Outfit.Byte?turq:style==Outfit.Spring?gold:seam;
            d.DrawGeometry(null,thread,c.Seam);
            d.PushTransform(new TranslateTransform(0,5));
            d.PushOpacity(.51);d.DrawGeometry(null,thread,c.Seam);d.Pop();d.Pop();
            if(style==Outfit.Spring||style==Outfit.Dream){
                var r=c.Skirt.Bounds;
                d.PushOpacity(.78);
                for(double x=r.Left+11;x<r.Right;x+=47){
                    for(double y=r.Top+18;y<r.Bottom;y+=42){
                        double m=.35+.45*Math.Abs(Math.Cos(x*.6+y));
                        d.PushTransform(new MatrixTransform(m,0,0,m,x+9*Math.Sin(x+y*.2),y+11*Math.Cos(y+x*.14)));
                        d.DrawGeometry(butter,null,spark);d.Pop();
                    }
                }
                d.Pop();
            }
            if(style!=Outfit.Lab||c.Sx==0)Pin(d,style,c.PinX,c.PinY,c.Size);
            d.Pop();
            Collar(d,style,c);
        }
        static byte[] Render(int w,int h,Action<DrawingContext> draw){
            var v=new DrawingVisual();using(var d=v.RenderOpen())draw(d);
            var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            b.Render(v);var data=new byte[w*h*4];b.CopyPixels(data,w*4,0);
            return data;
        }
        static readonly Cut[][] cuts=new Cut[2][];
        internal static void Fit(bool big,Outfit style,byte[] data,int w,int h){
            if(style==Outfit.Pearl)return;
            int variant=big?1:0;
            var pieces=cuts[variant]??(cuts[variant]=big?Adult():Little());
            var mask=Render(w,h,delegate(DrawingContext d){
                foreach(var cut in pieces){
                    d.DrawGeometry(Brushes.Lime,null,cut.Skirt);
                    d.DrawGeometry(Brushes.Red,null,cut.Top);
                    foreach(var area in cut.Protected)d.DrawGeometry(Brushes.Blue,null,area);
                }
            });
            var detail=Render(w,h,delegate(DrawingContext d){foreach(var cut in pieces)Trim(d,style,cut);});
            var baseDye=Tints[(int)style];
            var top=style==Outfit.Lab?Cool:style==Outfit.Snow?Ivory:baseDye;
            var bottom=style==Outfit.Snow?Plaid:baseDye;
            bool winter=style==Outfit.Snow;
            for(int y=0;y<h;y++){
                for(int x=0,k=y*w*4;x<w;x++,k+=4){
                    if(data[k+3]<1)continue;
                    int alpha=mask[k+1]+mask[k+2];
                    if(alpha==0)continue;
                    bool sleeve=mask[k+2]>=mask[k+1];
                    int light=(data[k]*2+data[k+1]*5+data[k+2]*3)/10;
                    if(winter){
                        if(sleeve){
                            light+=((x+2*(y%4))%6<3?3:-2);
                        }else{
                            int a=(x+y)%42,b=(x+1600-y)%42;
                            light-=(a<10?16:0)+(b<10?18:0);
                            if(a==18||b==18)light+=12;
                        }
                        light=Math.Max(0,Math.Min(255,light));
                    }
                    var shade=(sleeve?top:bottom)[light];
                    int m=255-detail[k+3];
                    int red=shade.R*m/255+detail[k+2],green=shade.G*m/255+detail[k+1],blue=shade.B*m/255+detail[k];
                    data[k]=(byte)((blue*alpha+data[k]*(255-alpha))/255);
                    data[k+1]=(byte)((green*alpha+data[k+1]*(255-alpha))/255);
                    data[k+2]=(byte)((red*alpha+data[k+2]*(255-alpha))/255);
                }
            }
        }
    }
}