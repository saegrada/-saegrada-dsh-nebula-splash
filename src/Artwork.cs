using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The film is the original 1920 x 1080 HUD. Keep its central circular radar
// isotropic and pin the four telemetry fields to their respective corners.
internal sealed class Artwork : FrameworkElement {
    readonly Film film=new Film();
    readonly WriteableBitmap image=new WriteableBitmap(Film.W,Film.H,96,96,PixelFormats.Gray8,null);
    int frame=-1;
    internal Artwork() {
        ClipToBounds=true;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
    }
    internal void ShowFrame(int number) {
        if (number==frame) return;
        film.Decode(number);
        image.WritePixels(new Int32Rect(0,0,Film.W,Film.H),film.Pixels,Film.W,0);
        frame=number;
        InvalidateVisual();
    }
    static double Smooth(double a,double b,double value) {
        double p=Math.Max(0,Math.Min(1,(value-a)/(b-a)));
        return p*p*(3-2*p);
    }
    static double Distance(double x,double y) {
        x=Math.Max(x,0); y=Math.Max(y,0);
        return Math.Sqrt(x*x+y*y);
    }
    internal struct Layout {
        internal double X,Y,Scale,U,ProgressY,Radius,Arm;
        internal Rect NW,NE,SW,SE,Progress;
        internal Layout(double w,double h) {
            X=w*.5;
            double baseScale=h/1080.0;
            // Scale up telemetry relative to the dial in compact windows.
            double u=baseScale+Math.Max(0,.74-baseScale)*(1-Smooth(1.23,1.74,w/h));
            U=u=Math.Min(u,Math.Min(w/864,h/760));
            double compact=1-Smooth(1220,1510,w/u);
            double lift=128*compact*u;
            ProgressY=h-lift;
            Y=h*.5+19*compact*u;
            NW=new Rect(18*u,18*u,350*u,216*u);
            NE=new Rect(w-368*u,18*u,350*u,216*u);
            SW=new Rect(18*u,h-152*u,350*u,134*u);
            SE=new Rect(w-396*u,h-152*u,378*u,134*u);
            Progress=new Rect(X-206*u,ProgressY-64*u,412*u,40*u);
            // Bound the disk by its distance to each occupied corner and the
            // progress readout. The extra slack keeps the outer ticks visible.
            double top=Distance(X-NW.Right,Y-NW.Bottom)-5*u;
            double low=Distance(SE.Left-X,SE.Top-Y)-5*u;
            double limit=Math.Min(Math.Min(top,low),Progress.Top-Y);
            Scale=Math.Min(Math.Min(baseScale,w/1250),limit/476.0);
            Radius=476*Scale;
            Arm=X-70*Scale;
        }
    }
    void Slice(DrawingContext dc,Rect dest,double sx,double sy,double s) {
        dc.PushClip(new RectangleGeometry(dest));
        dc.DrawImage(image,new Rect(dest.Left-sx*s,dest.Top-sy*s,Film.W*s,Film.H*s));
        dc.Pop();
    }
    static Brush Gray(byte level) {
        var brush=new SolidColorBrush(Color.FromRgb(level,level,level));
        brush.Freeze();
        return brush;
    }
    static readonly Brush Sub=Gray(190),Fine=Gray(133),Tick=Gray(143);
    static readonly double[] Starts={.9,1.05,1.20};
    static readonly double[] Fractions={1,.66,.38};
    static void Rails(DrawingContext dc,Layout l,double t) {
        if (t<=.9) return;
        double s=l.Scale,inner=497*s, run=l.Arm-inner;
        if(run<1) return;
        var main=new Pen(Brushes.White,Math.Max(.75,2.85*s));
        var tick=new Pen(Tick,Math.Max(.60,s));
        var thin=new Pen(Brushes.White,Math.Max(.65,s));
        for(int sign=-1;sign<=1;sign+=2) {
            double start=l.X+sign*inner;
            for (int i=0;i<3;i++) {
                double p=Smooth(Starts[i],Starts[i]+.9,t);
                if(p<=0) continue;
                double length=run*p*Fractions[i],end=start+sign*length;
                if (i>0) {
                    Brush brush=i==1?Sub:Fine;
                    var pen=new Pen(brush,Math.Max(.60,s));
                    for(int dir=-1;dir<=1;dir+=2) {
                        double y=l.Y+dir*16*i*s;
                        dc.DrawLine(pen,new Point(start,y),new Point(end,y));
                        dc.DrawEllipse(brush,null,new Point(end,y),2.15*s,2.15*s);
                    }
                    continue;
                }
                dc.DrawLine(main,new Point(start,l.Y),new Point(end,l.Y));
                for(int k=1;48*s*k<length-20*s;k++) {
                    double x=start+sign*48*s*k;
                    double height=(k%4==0?13:7)*s;
                    dc.DrawLine(tick,new Point(x,l.Y-height),new Point(x,l.Y-3*s));
                    dc.DrawLine(tick,new Point(x,l.Y+height),new Point(x,l.Y+3*s));
                }
                double a=4.95*s;
                dc.PushTransform(new RotateTransform(45,end,l.Y));
                dc.DrawRectangle(Brushes.Black,thin,new Rect(end-a,l.Y-a,a*2,a*2));
                dc.Pop();
                if(t>3.3 && t<4.1) {
                    double p2=Smooth(3.3,4.1,t);
                    var beam=new RadialGradientBrush(Colors.White,Color.FromArgb(0,255,255,255));
                    dc.PushOpacity(.83*Math.Sin(Math.PI*p2));
                    dc.DrawEllipse(beam,null,new Point(start+sign*run*p2,l.Y),Math.Min(64*s,run*.4),8*s);
                    dc.Pop();
                }
            }
        }
    }
    protected override void OnRenderSizeChanged(SizeChangedInfo change) {
        base.OnRenderSizeChanged(change);
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc) {
        double w=RenderSize.Width,h=RenderSize.Height;
        if(w<2 || h<2) return;
        var all=new Rect(0,0,w,h);
        dc.DrawRectangle(Brushes.Black,null,all);
        if(frame<0) return;
        if(Math.Abs(w-h*16/9)<.001) {
            dc.DrawImage(image,all);
            return;
        }
        var m=new Layout(w,h);
        double u=m.U,s=m.Scale;
        // One quiet 200 x 200 tile of the provided film contains the original
        // grid, including its brightness ramp. No new labels are introduced.
        var grid=new ImageBrush(image) {
            ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(100,260,200,200),
            ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(100*s,260*s,200*s,200*s),
            TileMode=TileMode.Tile,Stretch=Stretch.Fill
        };
        dc.DrawRectangle(grid,null,all);
        Slice(dc,m.NW,18,18,u);
        Slice(dc,m.NE,1552,18,u);
        Slice(dc,m.SW,18,928,u);
        Slice(dc,m.SE,1524,928,u);
        Slice(dc,m.Progress,754,1016,u);
        dc.PushClip(new EllipseGeometry(new Point(m.X,m.Y),m.Radius,m.Radius));
        dc.DrawImage(image,new Rect(m.X-960*s,m.Y-540*s,1920*s,1080*s));
        dc.Pop();
        Rails(dc,m,frame/(double)Film.Fps);
    }
}
