using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
namespace TwinDragon {
 // Keys are played by the two wrists independently, never by translating the upper arms off the shoulder.
 internal sealed class Typing {
  const double Tau=Math.PI*2;
  readonly BitmapSource art;
  readonly Rect sheet;
  static readonly double[] near={.01,.28,.56,.79,1.11,1.42,1.78,1.96,2.69,2.94,3.23,3.64};
  static readonly double[] far={.13,.44,.71,.94,1.29,1.62,1.87,2.56,2.82,3.05,3.46,3.81};
  internal Typing():this(Outfit.Pearl){}
  internal Typing(Outfit dress){
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Typing.png")){
    var source=BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
    var image=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
    int w=image.PixelWidth,h=image.PixelHeight;
    sheet=new Rect(0,0,w,h);
    byte[] data=new byte[w*h*4];image.CopyPixels(data,w*4,0);
    for(int i=3;i<data.Length;i+=4) data[i]=data[i]<50?(byte)0:data[i]>235?(byte)255:data[i];
    var b=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4);
    var original=new FormatConvertedBitmap(b,PixelFormats.Pbgra32,null,0);original.Freeze();
    art=dress==Outfit.Pearl?original:TypeClothes.Wear(original,data,dress);
   }
  }
  static Geometry PathOf(string s){var g=Geometry.Parse(s);g.Freeze();return g;}
  static Color C(string s){return (Color)ColorConverter.ConvertFromString(s);}
  static Brush B(string s){var b=new SolidColorBrush(C(s));b.Freeze();return b;}
  static double Ramp(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
  static double Tap(double[] score,double t) {
   double p=0;
   for(int i=0;i<score.Length;i++){
    double dt=t-score[i];dt-=4*Math.Round(dt/4);
    double k=(dt<0?Ramp(1+dt/.078):Ramp(1-dt/.109));
    p=Math.Max(p,k);
   }
   return p;
  }
  static double Blink(double t,double at) {
   double z=t-at;
   return z<0?Ramp(1+z/.085):Ramp(1-(z-.038)/.14);
  }
  static Pen Line(string c,double width){
   var p=new Pen(B(c),width);p.EndLineCap=PenLineCap.Round;p.StartLineCap=PenLineCap.Round;p.LineJoin=PenLineJoin.Round;return p;
  }
  static void Spot(DrawingContext d,double x,double y,double w,double h,string c,double a){
   var col=C(c);var br=new RadialGradientBrush(col,Color.FromArgb(0,col.R,col.G,col.B));
   d.PushOpacity(Math.Max(0,Math.Min(a,1)));d.DrawEllipse(br,null,new Point(x,y),w,h);d.Pop();
  }
  internal void Draw(DrawingContext d,bool big,double phase){
   phase=phase-Math.Floor(phase);
   double t=phase*4,s=big?.83:1.16;
   double breath=Math.Sin(Tau*phase-.38),p=Ramp((t-1.95)/.29)*Ramp((2.8-t)/.38);
   double close=Math.Max(Blink(t,1.17),Blink(t,2.40));
   double a=Tap(near,t),b=Tap(far,t);
   double angle=-.81*breath-1.43*p+.12*(a+b-.8)+.21*Math.Sin(Tau*phase*3);
   d.PushTransform(new ScaleTransform(s,s));
   d.PushTransform(new TranslateTransform(big?-1292:-391,big?-876:-858));
   var area=big?new Rect(806,-25,966,920):new Rect(0,95,780,785);
   d.PushClip(new RectangleGeometry(area));
   var shoulder=big?new Point(1298,538):new Point(435,603);
   // Seated knees and the computer have a separate, rigid support plane.
   d.PushClip(big?baseN:baseQ);
   d.DrawImage(art,sheet);d.Pop();
   d.PushTransform(new TranslateTransform(0,-2.6*breath-1.6*p));
   d.PushTransform(new RotateTransform(angle,shoulder.X,shoulder.Y));
   d.PushClip(big?topN:topQ);
   d.DrawImage(art,sheet);
   Face(d,big,close,p,t);
   d.Pop();d.Pop();d.Pop();
   d.PushClip(new RectangleGeometry(big?new Rect(1545,380,240,525):new Rect(612,478,165,411)));
   d.DrawImage(art,sheet);d.Pop();
   Arms(d,big,t,a,b,p);
   d.Pop();d.Pop();d.Pop();
  }
  // The wing tips lie in front of the curl of the tail but behind the cuffs.
  static readonly Geometry topQ=PathOf("M-5,90 H632 V462 L590,552 L549,598 Q511,593 476,618 L416,611 Q379,642 327,612 Q315,604 297,594 Q248,586 235,579 L212,573 L183,562 L145,561 L122,594 L116,608 L108,600 L107,568 L85,532 H-5 Z");
  static readonly Geometry topN=PathOf("M812,-12 H1546 V548 L1484,548 L1460,533 L1418,527 L1409,537 Q1362,546 1338,548 L1230,528 Q1201,553 1177,547 Q1115,564 1098,537 L1020,540 L958,541 L948,505 L933,503 L902,483 H812 Z");
  static readonly Geometry qBack=PathOf("M524,628 Q526,618 529,612 L539,615 L569,603 Q578,602 594,612 Q605,617 604.5,639 Q603,646 592,644 Q589,644 583,630 L582,629 Q581,643 572,640 L563,639 L550,642 L524,637 Z");
  static readonly Geometry qFront=PathOf("M454,661 C453,651 457,641 461,635 Q470,638 475,637 L510,622 L533,625 C540,626 550,644 553,655 Q554,661 541,663 L534,658 Q535,667 529,667 Q526,667 515,658 Q508,653 497,660 Q485,668 467,664 L455,663 Z");
  static readonly Geometry nBack=PathOf("M1447,571 L1455,557 L1471,560 L1517,547 Q1538,550 1555,567 L1560,592 Q1559,599 1546,598 Q1541,597 1528,577 L1524,578 Q1534,586 1526,592 L1496,594 L1448,587 Z");
  static readonly Geometry nFront=PathOf("M1384,614 Q1382,594 1390,582 Q1405,585 1411,583 L1464,562 L1495,567 Q1508,577 1521,607 Q1520,617 1505,614 L1498,610 Q1498,619 1491,618 Q1485,618 1473,606 Q1462,597 1444,605 Q1430,618 1411,617 L1384,614 Z");
  // Uncover just the surfaces hidden under the fingers. The rest stays on the original cel.
  static Geometry Plate(bool big) {
   Geometry g=big
    ?PathOf("M800,490 L910,490 L941,507 L944,529 L956,536 L991,533 L1026,521 L1189,506 L1255,476 L1300,503 L1387,515 L1400,526 L1420,527 L1455,532 L1479,546 L1600,546 V896 H800 Z")
    :PathOf("M0,535 H95 L107,561 V608 L114,599 L121,595 L138,574 L157,569 L194,567 L251,577 L313,573 L431,584 L492,584 L515,587 L549,590 L625,600 V881 H0 Z");
   var handCutout=new CombinedGeometry(GeometryCombineMode.Intersect,big?nBack:qBack,new RectangleGeometry(big?new Rect(1445,540,120,50):new Rect(524,598,90,39)));
   g=new CombinedGeometry(GeometryCombineMode.Exclude,g,handCutout);
   g.Freeze();return g;
  }
  static readonly Geometry baseQ=Plate(false),baseN=Plate(true);
  void Wrist(DrawingContext d,Geometry clip,Point center,double angle){
   d.PushTransform(new RotateTransform(angle,center.X,center.Y));
   d.PushClip(clip);
   d.DrawImage(art,sheet);
   d.Pop();d.Pop();
  }
  void Arms(DrawingContext d,bool big,double t,double a,double b,double pause){
   Geometry back=big?nBack:qBack,front=big?nFront:qFront;
   double baseX=big?1380:452,baseY=big?589:636;
   double u=big?1.23:1;
   var wrist1=big?new Point(1391,598):new Point(461,648);
   var wrist2=big?new Point(1458,572):new Point(529,623);
   var key1=big?new Point(1501,612):new Point(539,661);
   var key2=big?new Point(1546,595):new Point(595,641);
   var grip=new CombinedGeometry(GeometryCombineMode.Union,front,back);
   var groundMask=new CombinedGeometry(GeometryCombineMode.Union,grip,grip.GetWidenedPathGeometry(new Pen(Brushes.Black,1.2)));
   d.PushClip(groundMask);
   var cuff=big?PathOf("M1379,618 L1380,580 L1428,580 L1449,562 L1461,558 L1488,587 L1509,594 L1507,619 Z")
               :PathOf("M448,671 L454,627 L494,624 L522,615 L536,612 L561,637 L561,664 Z");
   d.DrawGeometry(new LinearGradientBrush(C("#f4d6e6"),C("#865790"),90),null,cuff);
   d.DrawRectangle(B("#efd3e4"),null,new Rect(wrist2.X-6*u,wrist2.Y-2*u,13*u,7*u));
   double refX=big?1525:555, refY=big?600:644;
   double tileWidth=big?31:37,tileHeight=big?20:22;
   var keys=new ImageBrush(art);
   keys.ViewboxUnits=BrushMappingMode.Absolute;
   keys.ViewportUnits=BrushMappingMode.Absolute;
   keys.TileMode=TileMode.Tile;
   keys.Viewbox=new Rect(refX,refY,tileWidth,tileHeight);
   keys.Viewport=new Rect(refX-tileWidth*5,refY-tileHeight,tileWidth,tileHeight);
   var face=new Rect(baseX,baseY+1*u,190*u,33*u);
   d.DrawRectangle(keys,null,face);
   var shade=new LinearGradientBrush(C("#A845285f"),C("#1646296a"),0);
   shade.GradientStops.Add(new GradientStop(C("#74442870"),.39));
   d.DrawRectangle(shade,null,face);
   d.DrawLine(Line("#e2cff4",2.4*u),new Point(baseX+99*u,baseY),new Point(baseX+190*u,baseY));
   d.Pop();
   // Preserve overlapping skin at the wrist where it rests against the cuff.
   d.PushClip(groundMask);
   var blend=new LinearGradientBrush(C("#e89daa"),C("#ffdfdf"),0);
   d.DrawRoundedRectangle(blend,null,new Rect(wrist1.X-7*u,wrist1.Y-9*u,16*u,20*u),3,4);
   d.Pop();
   Spot(d,key2.X-14*u,key2.Y-1,34*u,6*u,"#432350",.42+.4*b);
   Spot(d,key2.X+1,key2.Y,24*u,8*u,"#abf7ff",b);
   // Both hands pivot within the opening of their own sleeve. Short recovery, longer settle.
   double flutter=Math.Sin(Tau*t*1.75);
   Wrist(d,back,wrist2,(-8+flutter-.42*Math.Cos(Tau*t*3))*(1-b)*(1-.95*pause)+b*.45);
   Spot(d,key1.X-21*u,key1.Y-1,41*u,8*u,"#42224d",.45+.42*a);
   Spot(d,key1.X+7,key1.Y,27*u,8*u,"#a8f7ff",a);
   Wrist(d,front,wrist1,(-6.7-.93*flutter+.47*Math.Sin(Tau*t*3.5))*(1-a)*(1-.97*pause)+a*.38);
   double logoX=big?1641:683,logoY=big?524:582;
   double glow=.3+.17*Math.Sin(Tau*t/4)+.28*a+.18*b;
   Spot(d,logoX,logoY,46*u,45*u,"#c8a5ff",glow*.7);
   Spot(d,logoX,logoY,15*u,19*u,"#ffffec",glow);
   Spot(d,logoX,logoY,31*u,2.5*u,"#fdf0ff",glow*.88);
   Spot(d,logoX,logoY,3*u,29*u,"#fffeed",glow*.9);
  }
  static Point P(double x,double y){return new Point(x,y);}
  static Point Mix(Point a,Point b,double t){return a+(b-a)*t;}
  static void Lid(DrawingContext d,double weight,Geometry area,double size,Point outer,Point a0,Point b0,Point inner,Point a1,Point b1,Point end){
   Point a=Mix(a0,a1,weight),b=Mix(b0,b1,weight),tip=Mix(inner,end,weight);
   double sign=outer.X<inner.X?1:-1;
   var mask=new StreamGeometry();
   using(var m=mask.Open()){
    m.BeginFigure(outer,true,true);
    m.BezierTo(a,b,tip,true,true);
    m.LineTo(tip+new Vector(6*sign,2),true,false);
    m.LineTo(tip+new Vector(10*sign,-70),true,false);
    m.LineTo(outer+new Vector(-20*sign,-70),true,false);
    m.LineTo(outer+new Vector(-20*sign,2),true,false);
   }
   if(weight<.975)d.PushClip(mask);
   var skin=new LinearGradientBrush(C("#ffd0d4"),C("#ffdfe0"),90);
   skin.GradientStops.Add(new GradientStop(C("#ffe6e5"),.45));
   d.DrawGeometry(skin,null,area);
   if(weight<.975)d.Pop();
   var v=new Vector(0,1.2*size);
   var lash=new StreamGeometry();
   var outerLash=new StreamGeometry();
   using(var l=lash.Open()){
    l.BeginFigure(outer,true,true);
    l.BezierTo(a+v,b+v*.4,tip,true,true);
    l.BezierTo(b-v*.5,a-v*1.5,outer,true,true);
   }
   using(var l=outerLash.Open()){
    var w=Mix(outer,a,.31);
    l.BeginFigure(w,true,true);
    l.QuadraticBezierTo(outer+new Vector(2*sign,-1.6*size),outer+new Vector(-size*sign,-3.4*size),true,true);
    l.QuadraticBezierTo(outer+new Vector(1.8*size*sign,-1.6*size),Mix(outer,a,.54),true,true);
   }
   d.DrawGeometry(B("#4f2452"),null,outerLash);
   d.DrawGeometry(new LinearGradientBrush(C("#391e52"),C("#702c4f"),90),null,lash);
  }
  static readonly Geometry eyeQ1=PathOf("M386,432 Q399,434 401,422 Q414,422 428,410 Q464,405 480,433 Q474,465 445,463 Q426,465 413,454 Q404,444 386,432 Z");
  static readonly Geometry eyeQ2=PathOf("M514,436 Q529,412 548,410 Q557,424 568,428 L552,439 Q536,469 513,460 Z");
  static readonly Geometry eyeN1=PathOf("M1281,247 Q1302,247 1318,241 Q1347,245 1357,268 Q1351,284 1329,284 Q1303,284 1298,261 Z");
  static readonly Geometry eyeN2=PathOf("M1375,294 Q1376,279 1384,270 Q1401,262 1410,258 Q1412,273 1424,277 Q1401,282 1389,296 Z");
  // Only shift the irises inside their real lid openings. Her gaze reaches the display before her chin rises.
  static readonly Geometry glanceQ=PathOf("M421,441 Q446,422 468,431 Q475,457 450,460 Q430,463 421,441 Z M517,442 Q526,426 541,427 Q540,447 528,456 Q513,460 517,442 Z");
  static readonly Geometry glanceN=PathOf("M1306,263 Q1324,251 1345,262 Q1343,279 1331,281 Q1311,282 1306,263 Z M1380,286 L1390,274 L1400,272 L1390,289 Q1379,295 1380,286 Z");
  void Face(DrawingContext d,bool big,double blink,double pause,double t){
   double gaze=Ramp((t-1.92)/.17)*Ramp((2.78-t)/.21);
   if(gaze>0){
    d.PushClip(big?glanceN:glanceQ);
    var pos=sheet;
    pos.Offset((big?1.5:2.1)*gaze,(big?-1.8:-2.4)*gaze);
    d.DrawImage(art,pos);d.Pop();
    Spot(d,big?1336:457,big?265:433,big?6:9,big?6:9,"#f0f6ff",.68*gaze*(1-blink));
    Spot(d,big?1331:452,big?293:468,big?24:32,big?13:18,"#f79baa",.35*pause);
   }
   if(blink<.03)return;
   d.PushOpacity(Ramp(blink*3.8));
   if(big) {
    Lid(d,blink,eyeN1,3.4,P(1286,251),P(1314,251),P(1334,243),P(1354,266),P(1301,270),P(1322,284),P(1348,275));
    Lid(d,blink,eyeN2,2.5,P(1418,275),P(1406,265),P(1396,266),P(1383,278),P(1406,289),P(1394,294),P(1381,290));
   } else {
    Lid(d,blink,eyeQ1,4.8,P(391,435),P(409,436),P(448,399),P(476,435),P(411,458),P(444,469),P(470,451));
    Lid(d,blink,eyeQ2,3.8,P(565,429),P(548,415),P(533,414),P(516,438),P(551,449),P(530,464),P(515,454));
   }
   d.Pop();
  }
 }
}
