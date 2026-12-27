using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace LauncherLab;

// Draw in device independent pixels so labels keep their original layout.
public sealed class Timber : FrameworkElement
{
    static SolidColorBrush Paint(Color c){var b=new SolidColorBrush(c);b.Freeze();return b;}
    static Color Mix(Color a,Color b,double t) => Color.FromRgb(
        (byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
    public static readonly DependencyProperty FaceProperty=DependencyProperty.Register(
        nameof(Face),typeof(Brush),typeof(Timber),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush? Face {get=>(Brush?)GetValue(FaceProperty);set=>SetValue(FaceProperty,value);}
    public static readonly DependencyProperty CarvedProperty=DependencyProperty.Register(
        nameof(Carved),typeof(bool),typeof(Timber),new FrameworkPropertyMetadata(true,FrameworkPropertyMetadataOptions.AffectsRender));
    public bool Carved {get=>(bool)GetValue(CarvedProperty);set=>SetValue(CarvedProperty,value);}
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;
        if(w<=0||h<=0)return;
        void R(double x,double y,double width,double height,Brush brush){
            if(width>0&&height>0)dc.DrawRectangle(brush,null,new Rect(x,y,width,height));
        }
        if(!Carved||Face is not SolidColorBrush fill||fill.Color.A<240||w<32||h<30||h>83||Tag is "plain"){
            R(0,0,w,h,Face??Brushes.Transparent);
            if(!Carved){R(0,0,2,h,Paint(Color.FromArgb(42,255,255,255)));R(w-2,0,2,h,Paint(Color.FromArgb(52,0,0,0)));}
            if(Face!=Brushes.Transparent){
                R(0,0,w,2,Paint(Color.FromArgb(42,255,255,255)));
                R(0,h-3,w,3,Paint(Color.FromArgb(52,0,0,0)));
            }
            return;
        }
        var c=fill.Color;
        bool bright=c.R*.299+c.G*.587+c.B*.114>155;
        var night=Color.FromRgb(17,14,30);
        var rim=Paint(Mix(c,night,bright?.55:.71));
        var shadow=Paint(Mix(c,night,.43));
        var shine=Paint(Mix(c,Colors.White,bright?.54:.24));
        var glint=Paint(Mix(c,Colors.White,.65));
        var grain=Paint(Mix(c,night,.105));
        var grain2=Paint(Mix(c,Colors.White,.065));
        var stud=Paint(Mix(c,Color.FromRgb(255,199,112),bright?.45:.74));
        bool hero=Tag is "hero";
        R(0,4,w,h-8,rim);R(4,0,w-8,h,rim);R(2,2,w-4,h-4,rim);
        R(2,5,w-4,h-10,shadow);R(4,2,w-8,h-6,shadow);
        R(3,5,w-6,h-10,fill);R(5,3,w-10,h-7,fill);
        R(5,2,w-10,2,shine);R(3,5,2,h-10,shine);
        R(5,h-6,w-10,2,grain);R(w-5,5,2,h-10,grain);
        if(w>=80){
            for(int j=0;j<3;j++){
                double y=j==0?7:j==1?h-12:Math.Floor(h*.5);
                for(int x=12+17*j;x<w-13;x+=53){
                    R(x,y,Math.Min(12+(x%19),w-10-x),2,j==1?grain:grain2);
                }
            }
            if(w>=110&&h>=38){
                foreach(double x in new[]{7d,w-11})foreach(double y in new[]{7d,h-12}){
                    R(x,y,4,5,shadow);R(x,y,4,3,stud);R(x,y,2,2,glint);
                }
            }
        }
        if(hero && w>=128 && h>=42){
            var snow=Paint(Color.FromRgb(255,244,227));
            // Keep the snow on the face, inside the hover and focus borders.
            R(12,4,42,3,snow);R(16,7,5,3,snow);R(33,7,3,2,snow);
            R(w-65,4,53,3,snow);R(w-27,7,6,3,snow);
        }
    }
}

