#if METRICS
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
internal static class LayoutTest {
    internal static int Export() {
        int w=1920,h=1080;
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"adaptive.gray");
        var art=new Artwork();
        var size=new Size(w,h);
        var surface=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        byte[] raw=new byte[w*h*4], gray=new byte[w*h];
        using(var writer=File.Create(path)) {
            for (int i=0;i<Film.Frames;i++) {
                art.ShowFrame(i);
                art.Measure(size);
                art.Arrange(new Rect(size));
                art.UpdateLayout();
                surface.Clear();
                surface.Render(art);
                surface.CopyPixels(raw,w*4,0);
                for (int k=0;k<gray.Length;k++) gray[k]=raw[k*4];
                writer.Write(gray,0,gray.Length);
            }
        }
        return 0;
    }
    // Drive a private transparent test host. No calls to the actual DSH
    // window and no input simulation are needed for the resize checks.
    internal static int Follow() {
        var report=new System.Text.StringBuilder();
        int result=0;
        try {
            var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var host=new Window {
                Title="Layout fixture",Width=1024,Height=700,Left=90,Top=52,
                WindowStyle=WindowStyle.None, AllowsTransparency=true,Opacity=0,
                ResizeMode=ResizeMode.CanResize,ShowActivated=false,ShowInTaskbar=false
            };
            host.Show();
            var root=new WindowInteropHelper(host).Handle;
            var view=new Splash {Opacity=0};
            view.TestOwner(root);
            view.Show();
            IntPtr win=new WindowInteropHelper(view).Handle;
            int step=0;
            var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(215)};
            timer.Tick+=(s,e)=>{
                try {
                    var expected=ClientArea.Body(root);
                    var actual=ClientArea.Position(win);
                    bool pass=!expected.IsEmpty && expected==actual;
                    if(step==2 && host.WindowState!=WindowState.Maximized) pass=false;
                    if(step>=13) pass=!view.IsVisible;
                    report.AppendLine(step+" "+host.WindowState+" expected="+expected+" got="+actual+" match="+pass);
                    if(!pass) result=1;
                    step++;
                    if (step==1) {host.Left=223; host.Top=114;}
                    if (step==2) host.WindowState=WindowState.Maximized;
                    if (step==3) host.WindowState=WindowState.Normal;
                    if (step==4) {host.Left=30;host.Top=50;host.Width=520;host.Height=600;}
                    if (step==5) host.Height=948;
                    if (step==6) host.Width=746;
                    if (step==7) host.Width=965;
                    if (step==8) {host.Width=1260;host.Height=634;}
                    if (step==9) {host.Left=-108;host.Top=38;}
                    if (step==10) host.WindowState=WindowState.Maximized;
                    if (step==11) host.WindowState=WindowState.Normal;
                    if (step==12) {host.Width=520;host.Height=925;}
                    if (step==13) host.WindowState=WindowState.Minimized;
                    if (step==14) {timer.Stop();app.Shutdown();}
                } catch(Exception problem) {
                    report.AppendLine(problem.ToString());
                    result=2; timer.Stop();app.Shutdown();
                }
            };
            timer.Start();
            app.Run();
        } catch(Exception problem) {report.AppendLine(problem.ToString());result=3;}
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tracking.txt"),report.ToString());
        return result;
    }
    static bool Overlap(Rect a,Rect b) {
        return Math.Min(a.Right,b.Right)-Math.Max(a.Left,b.Left)>0.001 &&
               Math.Min(a.Bottom,b.Bottom)-Math.Max(a.Top,b.Top)>0.001;
    }
    internal static int Sample() {
        string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"layout");
        Directory.CreateDirectory(dir);
        try {
            int scans=0;
            for (int w=320;w<=3840;w+=8) for (int h=255;h<=2160;h+=11) {
                var s=new Artwork.Layout(w,h);
                var rects=new Rect[]{s.NW,s.NE,s.SW,s.SE,s.Progress};
                if(s.Scale<=0 || s.Y<s.Radius || s.X<s.Radius || s.Y+s.Radius>h || s.Arm<500*s.Scale)
                    throw new Exception("radar outside window at "+w+" x "+h);
                for (int r=0;r<rects.Length;r++){
                    Rect block=rects[r];
                    double dx=Math.Max(0,Math.Max(block.Left-s.X,s.X-block.Right));
                    double dy=Math.Max(0,Math.Max(block.Top-s.Y,s.Y-block.Bottom));
                    if(dx*dx+dy*dy+.001<s.Radius*s.Radius || block.Left<0 || block.Right>w || block.Top<0 || block.Bottom>h)
                        throw new Exception("clip at "+w+" x "+h+", block "+r);
                    for(int k=r+1;k<rects.Length;k++)
                        if (Overlap(block,rects[k])) throw new Exception("overlap at "+w+" x "+h);
                }
                scans++;
            }
            var sizes=new int[,]{{1280,780},{520,560},{520,966},{1920,1040},{2560,1000},
                {940,1130},{836,1100},{688,950},{384,760},{1707,979},{980,560},{1120,875}};
            var art=new Artwork();
            for(int i=0;i<sizes.GetLength(0);i++) {
                int w=sizes[i,0],h=sizes[i,1];
                art.ShowFrame(144);
                art.Measure(new Size(w,h));
                art.Arrange(new Rect(0,0,w,h));
                art.UpdateLayout();
                var surface=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
                surface.Render(art);
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(surface));
                using (var stream=File.Create(Path.Combine(dir,w+"x"+h+".png"))) png.Save(stream);
            }
            File.WriteAllText(Path.Combine(dir,"checked.txt"),scans.ToString());
            return 0;
        } catch (Exception ex) {
            File.WriteAllText(Path.Combine(dir,"failure.txt"),ex.ToString());
            return 2;
        }
    }
}
#endif
