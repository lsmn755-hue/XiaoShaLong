using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TwinDragon {
 // Each outfit is fitted to the two seated poses once, in the original rig's
 // coordinates. Typing then animates the same wrists, keyboard, gaze and shoulders.
 internal sealed class TypeClothes {
  readonly DrawingContext d;
  readonly Outfit style;
  readonly Brush skirt,coat;
  readonly string ink,edge,seam,light;
  static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
  static Brush Solid(string hex){var b=new SolidColorBrush(C(hex));b.Freeze();return b;}
  static LinearGradientBrush Silk(string a,string b,string c,double angle){
   var brush=new LinearGradientBrush(C(a),C(c),angle);
   brush.GradientStops.Add(new GradientStop(C(b),.49));brush.Freeze();return brush;
  }
  static Pen Edge(string hex,double size){
   if(hex==null)return null;
   var pen=new Pen(Solid(hex),size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
   pen.Freeze();return pen;
  }
  static Geometry G(string s){var g=Geometry.Parse(s);g.Freeze();return g;}
  void Path(string s,Brush fill,string color,double size){d.DrawGeometry(fill,Edge(color,size),G(s));}
  void Line(string s,string color,double size){Path(s,null,color,size);}
  void Dot(double x,double y,double r,string color){d.DrawEllipse(Solid(color),null,new Point(x,y),r,r);}
  // A luminance response for each fabric retains the small folds and seams
  // beneath the new panels. The image brush has an absolute origin on the rig.
  static Brush Weave(byte[] pix,int w,int h,string ramp){
   var colors=Array.ConvertAll(ramp.Split(' '),C);
   var stops=new[]{0,115,170,209,242,255};
   var lut=new byte[768];
   for(int k=1;k<stops.Length;k++){
    for(int i=stops[k-1];i<=stops[k];i++){
     double f=(i-stops[k-1])/(double)(stops[k]-stops[k-1]);
     var a=colors[k-1];var b=colors[k];
     lut[i*3]=(byte)(a.B+(b.B-a.B)*f);lut[i*3+1]=(byte)(a.G+(b.G-a.G)*f);lut[i*3+2]=(byte)(a.R+(b.R-a.R)*f);
    }
   }
   byte[] cloth=new byte[pix.Length];
   for(int j=0;j<cloth.Length;j+=4){
    int alpha=pix[j+3];if(alpha==0)continue;
    int lum=((pix[j]+2*pix[j+1]+pix[j+2])>>2)*3;
    cloth[j]=(byte)(lut[lum]*alpha/255);cloth[j+1]=(byte)(lut[lum+1]*alpha/255);cloth[j+2]=(byte)(lut[lum+2]*alpha/255);cloth[j+3]=(byte)alpha;
   }
   var frame=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,cloth,w*4);frame.Freeze();
   var rect=new Rect(0,0,w,h);
   var brush=new ImageBrush(frame){ViewboxUnits=BrushMappingMode.Absolute,ViewportUnits=BrushMappingMode.Absolute,Viewbox=rect,Viewport=rect};
   brush.Freeze();return brush;
  }
  TypeClothes(DrawingContext dc,Outfit dress,byte[] pix,int w,int h){
   d=dc;style=dress;
   string top,bottom=null;
   switch(style){
    case Outfit.Byte:
     top="101323 141B35 1F2B4E 2A3865 374879 596F9E";
     bottom="0F1425 151832 21274B 26345B 31416D 465C85";
     ink="141E36";edge="56E5D1";seam="566E99";light="C9FFF5";break;
    case Outfit.Snow:
     top="493349 98777A C8AC9F F5DFC9 FFF6E2 FFFFF6";
     bottom="352843 69414F A3726F B98F84 D4AF9C E3C3AD";
     ink="8D535B";edge="DA846F";seam="DDA591";light="FFF5DE";break;
    case Outfit.Lab:
     top="23385B 536887 9BAFC9 DAEBF8 F6FCFF FFFFFF";
     bottom="16213B 1A324E 1C505F 236372 377686 5498A5";
     ink="365575";edge="228191";seam="9ABBCF";light="F5FEFF";break;
    case Outfit.Spring:
     top="340F30 761D41 9E1637 CB2C44 EB4552 F97968";
     ink="711636";edge="FFD884";seam="F07A64";light="FFF2B4";break;
    default:
     top="1A2F68 405091 607DC1 86AAE8 ACCFFB DBEFFF";
     ink="5365A5";edge="FFF3D4";seam="BADCFA";light="FFEB95";break;
   }
   coat=Weave(pix,w,h,top);
   skirt=bottom==null?coat:Weave(pix,w,h,bottom);
  }
  internal static BitmapSource Wear(BitmapSource atlas,byte[] neutral,Outfit dress){
   int w=atlas.PixelWidth,h=atlas.PixelHeight;
   var v=new DrawingVisual();
   using(var dc=v.RenderOpen()){
    dc.DrawImage(atlas,new Rect(0,0,w,h));
    var cut=new TypeClothes(dc,dress,neutral,w,h);
    cut.Fit(true);cut.Fit(false);
   }
   var flat=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);flat.Render(v);
   // The working vector layers are released. Only the final Pbgra texture lives
   // as long as the selected outfit.
   // Keep the original silhouette exactly, including the gaps between locks of
   // hair and the loop of the tail. Limit the new fabric to its original alpha.
   var rgba=new byte[neutral.Length];flat.CopyPixels(rgba,w*4,0);
   for(int p=3;p<rgba.Length;p+=4){
    int a=neutral[p],alpha=rgba[p];if(alpha<=a)continue;
    rgba[p-3]=(byte)(rgba[p-3]*a/alpha);
    rgba[p-2]=(byte)(rgba[p-2]*a/alpha);
    rgba[p-1]=(byte)(rgba[p-1]*a/alpha);
    rgba[p]=(byte)a;
   }
   var result=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,rgba,w*4);
   result.Freeze();return result;
  }
  const string TrainN="M814 817 Q834 802 858 792 Q889 785 899 764 Q917 731 960 724 Q962 705 989 697 Q993 678 1010 677 Q1115 633 1189 568 L1230 547 L1353 615 L1336 646 L1556 643 L1619 624 Q1755 691 1786 860 L1680 874 L1442 865 L1430 842 Q1526 831 1603 817 C1653 803 1686 745 1639 715 L1613 710 Q1557 684 1504 664 Q1487 663 1481 687 L1446 699 Q1434 728 1408 722 Q1369 757 1313 765 L1253 798 L1238 890 H808Z";
  const string TrainQ="M25 803 Q61 777 136 760 Q134 738 175 723 Q178 710 213 706 Q233 682 299 671 L329 651 L410 645 L427 683 L603 687 L652 669 L711 704 L777 764 L766 874 L560 874 L503 815 Q565 803 637 799 C676 799 688 738 651 717 Q616 730 582 701 C560 706 569 730 536 721 Q518 722 514 744 Q504 773 473 761 Q451 783 424 777 L391 797 C362 804 369 840 363 867 L21 867Z";
  const string HemN="M1254 798 Q1294 772 1313 765 Q1369 757 1408 722 Q1434 728 1446 699 L1481 687 Q1487 663 1504 664 Q1557 684 1613 710 L1639 715 Q1683 745 1650 786";
  const string HemQ="M383 803 L424 777 Q451 783 473 761 Q504 773 514 744 Q518 722 536 721 C569 730 560 706 582 701 Q616 730 651 717";
  const string BodiceN="M1271 320 L1303 335 L1318 359 L1343 373 Q1367 379 1368 413 Q1409 439 1395 474 L1378 496 L1357 543 L1323 574 L1253 548 Q1257 464 1272 437 Q1312 418 1271 320 Z";
  const string BodiceQ="M414 497 L455 510 L465 526 Q482 524 486 554 Q486 585 470 596 L474 623 L404 612 Q414 581 408 560 Q443 541 414 497Z";
  const string SleeveN="M1188 422 C1183 368 1199 333 1241 351 Q1266 367 1251 420 L1258 436 Q1278 457 1255 480 L1273 528 Q1263 532 1270 542 Q1298 542 1318 566 Q1354 565 1380 573 Q1407 569 1407 584 L1390 583 Q1382 597 1386 614 L1396 614 Q1386 625 1366 620 L1351 637 Q1335 643 1328 647 Q1304 708 1188 703 Q1179 680 1199 654 L1188 618 L1200 590 Q1168 607 1129 566 L1159 520 L1138 496 L1171 458 L1156 445 L1186 428 L1180 420 Z";
  const string SleeveQ="M356 549 Q360 511 390 516 Q409 524 403 558 L420 593 L406 596 L407 612 Q421 609 437 621 Q476 619 480 638 L462 637 Q453 648 457 663 L464 664 Q458 670 436 669 Q428 672 425 687 Q407 733 320 716 Q301 677 320 665 L287 657 L305 624 L308 609 L331 589 L313 581 L345 564 L340 549 Z";
  const string BackN="M1356 547 Q1384 521 1415 537 Q1459 535 1476 561 L1456 558 L1451 566 L1409 584 L1397 578 Q1376 565 1351 572Z";
  const string BackQ="M469 612 Q477 594 513 599 Q542 599 546 615 L530 612 L524 623 L480 638 L470 626 Z";
  void Fit(bool tall){
   var cut=G(tall?TrainN:TrainQ);
   d.DrawGeometry(skirt,null,cut);d.PushClip(cut);
   Skirt(tall);d.Pop();
   Path(tall?BackN:BackQ,coat,null,0);
   Path(tall?BodiceN:BodiceQ,coat,null,0);
   Path(tall?SleeveN:SleeveQ,coat,null,0);
   if(!tall)d.PushTransform(new MatrixTransform(.59,0,0,.534,-343,331));
   Upper();
   if(!tall)d.Pop();
   if(!tall)d.PushTransform(new MatrixTransform(.661,0,0,.564,-463,317));
   Sleeve();if(!tall)d.Pop();
   // Match the atlas lighting on the folded parts of the foreground sleeve.
   // The far cuff stays on its own arm, behind the two animated hands.
   d.PushOpacity(.21);
   Path(tall?SleeveN:SleeveQ,coat,null,0);
   d.Pop();
   if(!tall)d.PushTransform(new MatrixTransform(.70,0,0,.72,-488,211));
   RearCuff();
   if(!tall)d.Pop();
   if(tall)d.PushTransform(new TranslateTransform(1210,179));
   else d.PushTransform(new TranslateTransform(330,332));
   Ornament();
   d.Pop();
  }
  void RearCuff(){
   string cuff="M1419 538 Q1452 532 1467 548 Q1451 550 1444 564 L1410 575 Q1404 557 1419 538 Z";
   var b=style==Outfit.Byte?Silk("172141","3B4878","1B2344",36):
    style==Outfit.Snow?Silk("E4C5B6","FFF7E0","D0B09B",19):
    style==Outfit.Lab?Silk("BAD1E0","FAFEFF","AFC5E1",33):
    style==Outfit.Spring?Silk("CD2046","D7344C","98153B",35):Silk("FFDCAE","FFF8DC","DBB3A3",36);
   Path(cuff,b,ink,2.3);
   Line("M1455 543 Q1439 544 1430 568",edge,3.3);
   if(style==Outfit.Spring||style==Outfit.Dream)Star(1426,550,9,.14);
   else if(style==Outfit.Lab)Dot(1422,555,4,edge);
   else Line("M1423 540 L1442 545 M1417 547 L1435 551 M1414 555 L1430 558 M1413 565 L1427 566",seam,1.8);
  }
  static Brush Gold(){return Silk("E99C50","FFF7CB","EAB56C",40);}
  void Star(double x,double y,double r,double spin){
   double c=r*Math.Cos(spin),s=r*Math.Sin(spin);
   d.PushTransform(new MatrixTransform(c,s,-s,c,x,y));
   Path("M0 -1 Q.06 -.14 .82 0 Q.06 .1 0 1 Q-.06 .1 -.82 0 Q-.06 -.14 0 -1Z",Gold(),"B88243",.047);d.Pop();
  }
  void Moon(double x,double y,double r){
   d.PushTransform(new MatrixTransform(r,0,0,r,x,y));
   Path("M.44 -.90 C-.55 -1.19 -1.32 -.35 -.86 .52 C-.44 1.35 .81 1.06 .98 .19 Q.51 .64 .00 .18 Q-.44 -.49 .44 -.90Z",Gold(),"B68961",.08);
   Star(.53,-.33,.45,.11);d.Pop();
  }
  void Plum(double x,double y,double r,double angle){
   d.PushTransform(new MatrixTransform(r,0,0,r,x,y));
   d.PushTransform(new RotateTransform(angle));
   var b=Silk("FFE7CC","FFBBB2","EF5860",90);
   for(int i=0;i<5;i++){
    d.PushTransform(new RotateTransform(72*i));
    Path("M0 0 Q-.71 -.78 -.2 -.99 L-.08 -.9 Q.12 -1.16 .35 -.89 Q.66 -.53 0 0Z",b,"C13245",.05);
    d.DrawLine(Edge("FFF0A4",.045),new Point(0,0),new Point(.06,-.53));Dot(.06,-.53,.07,"FFF3CA");
    d.Pop();
   }
   Dot(0,0,.25,"C62F4C");Dot(0,0,.15,"FFE18D");d.Pop();d.Pop();
  }
  void Ornament(){
   switch(style){
    case Outfit.Byte:
     Line("M-34 24 L-11 41 M-24 16 L-1 33",ink,8);
     Line("M-34 24 L-11 41 M-24 16 L-1 33",edge,5);break;
    case Outfit.Snow:
     Dot(-25,19,14,"BB7376");Dot(-25,19,12,"F7B69F");
     for(int i=0;i<3;i++){
      d.PushTransform(new RotateTransform(i*60,-25,19));
      Line("M-25 10 L-25 28",light,2.7);d.Pop();
     }break;
    case Outfit.Spring:
     Plum(1,0,31,14);Plum(-22,22,19,40);Star(24,20,12,.18);break;
    case Outfit.Dream:Moon(-24,17,16);Star(12,29,12,.06);break;
    case Outfit.Lab:
     Line("M-26 29 Q-14 38 -9 29 L-21 17 Q-31 13 -34 19Z",ink,4);
     Line("M-26 29 Q-14 38 -9 29 L-21 17 Q-31 13 -34 19Z",edge,2);break;
   }
  }
  void Skirt(bool tall){
   string hem=tall?HemN:HemQ;
   double l=tall?862:96,r=tall?1725:712,t=tall?646:688,b=tall?836:832;
   var navy=Solid("591B213F");
   if(style==Outfit.Snow){
    d.PushTransform(new RotateTransform(-11,(l+r)*.5,(t+b)*.5));
    double a=tall?44:32;
    for(double x=l-a*2;x<r+a;x+=a){
     d.DrawLine(Edge("5579444D",a*.33),new Point(x,t-120),new Point(x,b+122));
     d.DrawLine(Edge("BDFFF4DD",a*.084),new Point(x+a*.28,t-122),new Point(x+a*.28,b+122));
    }
    for(double y=t-128;y<b+118;y+=a){
     d.DrawLine(Edge("4E63374B",a*.32),new Point(l-a*2,y),new Point(r+a*2,y));
     d.DrawLine(Edge("D2FFF0C9",a*.077),new Point(l-a*2,y+a*.28),new Point(r+a*2,y+a*.28));
    }
    d.Pop();
   }
   if(style==Outfit.Byte||style==Outfit.Lab){
    double x0=tall?1330:456;
    for(double x=l;x<r+105;x+=tall?73:52){
     var g=new StreamGeometry();
     using(var c=g.Open()){
      c.BeginFigure(new Point(x0+(x-x0)*.49,t-65),true,true);
      c.BezierTo(new Point(x0+(x-x0)*.85,t+46),new Point(x-34,b-19),new Point(x,b+72),true,true);
      c.LineTo(new Point(x+26,b+70),true,true);
     }
     d.DrawGeometry(navy,Edge(style==Outfit.Byte?"A1536F96":"363D476E",1.7),g);
    }
    if(style==Outfit.Lab){
     var side=tall?"M818 835 Q853 778 901 760 L945 744 Q1067 670 1193 564 L1309 613 Q1266 704 1176 760 Q1132 814 1053 872 L844 867Z":
      "M32 815 Q119 738 324 621 L399 681 Q313 809 203 852 L39 848Z";
     Path(side,coat,"92B6CC",2.7);Line(side,"91B4D3",4);
    }
   }
   if(style==Outfit.Spring){
    string stem=tall?"M927 830 Q1049 817 1086 734 Q1094 787 1183 803 M1004 809 Q1041 801 1080 820":"M94 828 Q206 811 248 734 Q259 785 306 805 M187 800 Q207 786 267 825";
    Line(stem,"E7B771",4);Plum(l+150,b-28,tall?24:18,7);Plum(l+122,b-18,tall?18:13,38);Plum(l+168,b-54,16,37);
    Star(l+183,b-23,12,.22);Star(l+110,b-34,10,.29);
    Line(tall?"M1015 863 Q1228 818 1337 602 M1426 621 Q1566 609 1694 797":"M202 849 Q309 797 402 624 M564 642 Q642 690 701 793","D7FFD776",5);
   }
   if(style==Outfit.Dream){
    Moon(l+166,b-39,tall?24:16);
    for(int i=0;i<14;i++)Star(l+66+i*(tall?47:36),t+32+(i*53)%124,i%4==0?13:8,i*.44);
    Line(hem,edge,tall?22:16);
   }
   d.PushTransform(new TranslateTransform(0,-8));
   Line(hem,ink,5);Line(hem,style==Outfit.Snow?light:edge,3.5);d.Pop();
   if(style==Outfit.Byte||style==Outfit.Spring){
    d.PushTransform(new TranslateTransform(0,-17));Line(hem,edge,2.2);d.Pop();
   }
  }
  void Upper(){
   var basePanel=G("M1250 355 L1286 332 L1312 353 Q1352 372 1366 383 L1373 415 Q1425 454 1380 489 L1359 546 Q1357 563 1366 574 Q1313 559 1254 566 L1236 481Z");
   var bust=style==Outfit.Byte?Silk("243556","3F527A","1D2847",15):
       style==Outfit.Spring?Silk("921238","E84752","B21939",29):
       style==Outfit.Dream?Silk("7296DC","B8D9FB","637CC0",22):
       style==Outfit.Lab?Silk("1E5070","37A1A8","175978",27):Silk("E7CBB7","FFF5DD","D7B5AE",25);
   d.DrawGeometry(bust,Edge(ink,2),basePanel);
   d.PushClip(basePanel);
   Line("M1278 474 Q1357 521 1406 464 M1282 478 Q1315 508 1309 535 L1298 560","2B2C204F",11);
   Line("M1302 423 Q1351 404 1389 440","38FFFFFF",9);
   d.Pop();
   if(style==Outfit.Byte){
    const string hood="M1287 335 C1248 328 1187 310 1144 378 Q1134 410 1173 422 Q1202 369 1243 394 L1316 427 Q1341 423 1349 402 L1350 386 Q1281 381 1287 335 Z";
    Path(hood,Silk("0F1A36","394D75","28365F",53),ink,4);
    Path("M1157 393 Q1183 318 1281 342 L1278 354 Q1201 336 1162 402Z",Silk("3090A5","90F7E8","48BAAD",31),null,0);
    Line("M1281 344 Q1275 387 1349 402",edge,3.7);
    Line("M1261 385 Q1281 395 1316 411 L1340 413",seam,3);
    Line("M1292 508 Q1316 493 1333 510 L1341 545 M1369 516 L1359 546",ink,4);
    Line("M1304 508 Q1316 502 1329 513 L1336 544 M1366 517 L1356 545",seam,2);
    Line("M1321 422 L1356 486 L1346 565",ink,5);
    Line("M1321 422 L1356 486 L1346 565",seam,2.5);
    Line("M1294 400 Q1303 456 1294 496 M1340 403 Q1371 433 1370 479",ink,8);
    Line("M1294 400 Q1303 456 1294 496 M1340 403 Q1371 433 1370 479",light,3.5);
    Line("M1294 485 L1294 498 M1370 469 L1370 481",edge,6);
    Dot(1294,400,5,edge);Dot(1340,403,5,edge);
   }else if(style==Outfit.Lab){
    Path("M1271 347 Q1336 469 1343 568 L1237 557 L1207 392 Q1225 349 1271 347Z",Silk("AAC4DB","FAFDFF","D8EBF9",33),ink,2);
    Path("M1277 335 L1242 383 L1268 386 L1253 409 L1344 531 Q1335 445 1277 335Z",Silk("C7DBF1","FFFFFF","B5D4EA",18),"6991B4",2.7);
    Path("M1345 369 Q1386 415 1374 423 Q1385 425 1399 452 L1344 547 Q1384 429 1345 369Z",Silk("B0C8E8","FFFFFF","ABC7E1",32),"7596B7",2.5);
    Line("M1279 336 Q1288 373 1331 383 L1341 377",ink,5);
    d.PushTransform(new RotateTransform(-10,1296,486));
    Path("M1263 456 H1322 V516 Q1297 536 1263 519Z",Solid("EEF6FC"),"6386A7",2);
    Line("M1273 448 V470 M1284 446 V470",edge,5);
    d.DrawRoundedRectangle(Solid("F4FBFF"),Edge("448399",3),new Rect(1266,464,57,42),5,5);
    Line("M1270 470 H1319",edge,8);
    Dot(1280,483,5,edge);Line("M1275 496 Q1280 486 1285 496 M1293 483 H1316 M1293 491 H1309",edge,3);
    d.Pop();Dot(1345,544,5,edge);
   }else if(style==Outfit.Snow){
    d.PushClip(basePanel);
    for(int i=-1;i<4;i++) {
     d.PushTransform(new TranslateTransform(i*30,0));
     Line("M1290 423 Q1307 488 1298 557 M1316 423 Q1334 489 1327 565","83CC937F",2.4);
     for(int j=0;j<5;j++){
      d.PushTransform(new TranslateTransform(j<2?j*2:4,j*23));
      Line("M1292 429 Q1293 440 1315 447 M1314 429 Q1309 434 1302 440","A6D9AE97",5.3);
      Line("M1292 426 Q1293 437 1315 444 M1314 426 Q1309 431 1302 437","FFFFEA",3.5);d.Pop();
     }d.Pop();
    }
    d.Pop();
    var scarf=Silk("B86466","F4B89C","DD887E",42);
    Path("M1265 326 Q1225 320 1183 362 Q1170 435 1113 476 L1157 506 Q1213 474 1233 387 L1285 397Z",scarf,ink,3);
    for(int i=0;i<6;i++)d.DrawLine(Edge("EDAA8F",5),new Point(1116+7*i,478+5*i),new Point(1107+7*i,491+5*i));
    Path("M1255 307 Q1239 319 1227 354 Q1262 431 1340 434 Q1368 428 1366 396 L1358 373 Q1294 377 1255 307Z",scarf,ink,3);
    Line("M1247 332 Q1281 393 1355 394 M1246 353 Q1282 407 1350 416",light,5);
    Line("M1255 356 Q1300 415 1364 405","CF756D",3);
    Dot(1247,361,18,"FFF3D9");
   }else if(style==Outfit.Spring){
    Path("M1271 320 Q1288 340 1316 337 L1331 369 Q1305 377 1274 359Z",Silk("9A113D","D5364A","8B1734",25),edge,3.4);
    Line("M1314 342 Q1330 411 1264 435 L1266 512",ink,9);
    Line("M1314 342 Q1330 411 1264 435 L1266 512",edge,4.8);
    for(int i=0;i<3;i++){
     d.PushTransform(new TranslateTransform(i==0?1317:i==1?1302:1272,368+i*32));
     d.PushTransform(new RotateTransform(i*26));
     Line("M0 0 C-31 -21 -33 21 0 0 C29 -21 33 21 0 0Z",edge,3.3);
     Dot(0,0,5,light);d.Pop();d.Pop();
    }
    Line("M1310 536 Q1366 515 1360 456 M1354 492 Q1330 478 1338 451",edge,2.4);
    Plum(1367,456,17,5);Plum(1333,475,15,-11);Plum(1367,489,10,11);Star(1345,444,9,.13);
   }else{
    Path("M1286 336 Q1292 378 1341 396 L1288 435 Q1242 396 1250 355Z",Silk("D1D5EB","FFFCEE","F3E9CF",34),ink,2);
    Path("M1342 364 L1341 396 L1371 416 Q1378 381 1342 364 Z",Solid(edge),ink,1.7);
    Line("M1340 402 Q1377 468 1347 550",edge,4);
    Dot(1357,478,5,edge);Dot(1355,512,5,edge);
    Moon(1339,402,19);Star(1308,454,13,.11);Star(1320,526,9,.24);Star(1384,448,9,.44);
   }
  }
  void Sleeve(){
   var cloth=style==Outfit.Byte?Silk("455B8B","354877","202849",29):
    style==Outfit.Snow?Silk("F2DBBD","FFFAE7","D6BAAA",41):
    style==Outfit.Lab?Silk("D3E6F8","F4FBFF","9CB6CE",17):
    style==Outfit.Spring?Silk("EB4C59","C1213E","8F1240",16):Silk("BADFF9","94BAF1","5B83CA",11);
   string shape="M1186 418 Q1178 340 1224 347 Q1262 348 1258 410 Q1250 448 1268 522 L1280 564 Q1268 581 1236 611 L1196 622 L1167 562 L1187 432Z";
   Path(shape,cloth,ink,2.2);
   Line("M1203 354 Q1229 345 1242 371 Q1247 390 1242 407","53FFFFFF",8);
   Line("M1220 534 Q1247 520 1266 526 Q1237 534 1237 545 M1204 545 Q1242 526 1245 522","46312C5B",6);
   if(style==Outfit.Byte){
    Line("M1190 367 Q1200 373 1194 458 L1184 541",ink,10);
    Line("M1190 367 Q1200 373 1194 458 L1184 541",edge,3);
    d.PushTransform(new RotateTransform(-7,1223,446));
    d.DrawRoundedRectangle(Solid("18203C"),Edge(edge,2.7),new Rect(1190,418,67,46),10,10);
    Line("M1210 432 L1200 442 L1210 452 M1236 431 L1247 441 L1236 451 M1228 428 L1218 455",edge,4.4);
    d.Pop();
   }else if(style==Outfit.Snow){
    for(int i=0;i<5;i++){
     d.PushTransform(new TranslateTransform(0,28*i));
     Line("M1194 385 Q1207 408 1238 408 M1237 383 L1214 397","DBB59B",7);
     Line("M1194 382 Q1207 405 1238 405 M1237 381 L1214 394","FFFFEC",5);d.Pop();
    }
   }else if(style==Outfit.Spring){
    Line("M1196 363 Q1211 384 1244 378 M1188 410 Q1221 407 1247 439 M1200 511 Q1205 480 1234 463",edge,3);
    Plum(1216,417,23,3);Plum(1240,442,14,22);Star(1198,444,12,.2);
   }else if(style==Outfit.Lab){
    Line("M1187 404 Q1217 419 1256 401",seam,4);
    Line("M1185 411 Q1216 427 1256 409",edge,4);
   }else{
    Line("M1187 407 Q1210 423 1251 404",edge,11);Moon(1220,458,22);Star(1207,503,11,.23);
   }
   Path("M1194 608 Q1231 550 1283 547 Q1305 551 1327 565 L1387 573 Q1370 595 1378 617 L1328 631 Q1265 679 1202 661 Q1179 650 1194 608Z",cloth,ink,2.2);
   Line("M1323 566 Q1312 571 1261 616 L1282 589 Q1253 594 1222 629 Q1228 616 1256 595 M1220 635 Q1244 643 1272 622","4C392551",5);
   Line("M1201 613 Q1251 538 1294 557 M1298 594 Q1324 564 1356 576","46FFFFFF",7);
   string cuff="M1360 567 Q1385 566 1396 575 Q1381 584 1384 618 L1346 628 Q1334 597 1360 567Z";
   Path(cuff,style==Outfit.Dream?Solid(edge):cloth,ink,2);
   Line("M1360 568 Q1335 590 1346 627",edge,4);
   if(style==Outfit.Byte||style==Outfit.Snow){
    for(int i=0;i<6;i++){
     d.PushTransform(new TranslateTransform(-i*2.1,i*8));Line("M1358 576 L1384 581",seam,1.8);d.Pop();
    }
    Line("M1312 572 Q1250 561 1207 623",style==Outfit.Byte?edge:light,4);
   }else if(style==Outfit.Spring){
    Line("M1367 573 Q1343 601 1355 625 M1208 648 Q1242 653 1273 618 Q1304 582 1338 587",edge,3);
    Plum(1271,622,15,21);Plum(1294,608,11,12);Star(1300,623,9,.11);
   }else if(style==Outfit.Dream){
    Star(1251,606,14,.28);Star(1304,595,9,.14);Star(1279,642,8,.45);
   }else{
    Line("M1358 579 Q1348 598 1355 621",edge,2);Dot(1368,586,5,edge);
   }
  }
 }
}
