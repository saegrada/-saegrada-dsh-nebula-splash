using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Rectangle = System.Drawing.Rectangle;
using Screen = System.Windows.Forms.Screen;

// All coordinates crossing this boundary are physical monitor pixels. The WPF
// renderer lays out its content separately in the target monitor's DIP space.
internal static class ClientArea {
    [StructLayout(LayoutKind.Sequential)]
    struct Box { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)]
    struct XY { public int X,Y; }
    delegate bool Visitor(IntPtr win,IntPtr context);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor fn,IntPtr context);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr win,out Box r);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr win,out Box r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr win,ref XY p);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr win);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr win,int index);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr win,uint command);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr win,StringBuilder name,int length);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr win, out int pid);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr win);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr win);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr win);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr win,int attr,out Box r,int size);

    internal static IntPtr Find() {
#if METRICS
        var trace=new StringBuilder();
#endif
        var ids=new HashSet<int>();
        foreach (var proc in Process.GetProcessesByName("DeepSeek Harness")) {
            using (proc) {
                try {
                    if (String.Equals(proc.MainModule.FileName,Launch.Exe,StringComparison.OrdinalIgnoreCase))
                        ids.Add(proc.Id);
                } catch (Exception) { }
            }
        }
        if (ids.Count==0) return IntPtr.Zero;
        IntPtr choice=IntPtr.Zero, front=GetForegroundWindow();
        long best=-1;
        EnumWindows(delegate(IntPtr w,IntPtr unused) {
            int pid;
            GetWindowThreadProcessId(w,out pid);
            if (!ids.Contains(pid) || GetWindow(w,4)!=IntPtr.Zero ||
                (GetWindowLong(w,-20)&0x80)!=0) return true;
            var name=new StringBuilder(127);
            GetClassName(w,name,127);
#if METRICS
            if (name.ToString().StartsWith("Chrome_WidgetWin_")) trace.AppendLine(name+" 0x"+GetWindowLong(w,-16).ToString("X8")+" "+Describe(w));
#endif
            // The hidden Chrome_WidgetWin_0 helper can be larger than the
            // minimized main window. It must never become the splash owner.
            if (name.ToString()!="Chrome_WidgetWin_1" || !IsWindowVisible(w) || IsIconic(w)) return true;
            Box r;
            if (!GetWindowRect(w,out r)) return true;
            int width=r.R-r.L,height=r.B-r.T;
            if (width<400 || height<340) return true;
            bool resizable=(GetWindowLong(w,-16)&0x40000)!=0;
            if (!resizable && Screen.FromHandle(w).Bounds!=Rectangle.FromLTRB(r.L,r.T,r.R,r.B)) return true;
            long score=(long)width*height + (w==front?4000000000L:0);
            if (score>best) { choice=w; best=score; }
            return true;
        },IntPtr.Zero);
#if METRICS
        System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"candidates.txt"),trace.ToString());
#endif
        return choice;
    }

    internal static Rectangle Position(IntPtr window) {
        Box box;
        return GetWindowRect(window,out box) ? Rectangle.FromLTRB(box.L,box.T,box.R,box.B) : Rectangle.Empty;
    }

    internal static Rectangle Body(IntPtr win) {
        Box client;
        XY origin=new XY();
        if (win==IntPtr.Zero || IsIconic(win) || !GetClientRect(win,out client) ||
            !ClientToScreen(win,ref origin)) return Rectangle.Empty;
        var rect=new Rectangle(origin.X,origin.Y,client.R-client.L,client.B-client.T);
        if (rect.Width<150 || rect.Height<150) return Rectangle.Empty;
        int dpi=(int)GetDpiForWindow(win);
        if (dpi<=0) dpi=96;
        Box edge;
        if (IsWindowVisible(win) && DwmGetWindowAttribute(win,9,out edge,16)==0 &&
            edge.R>edge.L && edge.B>edge.T) {
            var visible=Rectangle.FromLTRB(edge.L,edge.T,edge.R,edge.B);
            var intersect=Rectangle.Intersect(rect,visible);
            if (intersect.Width>rect.Width-40 && intersect.Height>rect.Height-40)
                rect=intersect;
        }
        bool zoomed=IsZoomed(win);
        bool full=false;
        if ((GetWindowLong(win,-16)&0x40000)==0) {
            full=rect==Screen.FromHandle(win).Bounds;
        } else if (zoomed) {
            rect=Rectangle.Intersect(rect,Screen.FromHandle(win).WorkingArea);
        }
        // This DSH build has an Electron titleBarOverlay of 40 logical pixels.
        // Expose the real caption controls and sizing edges during playback.
        int top=full?0:(int)Math.Round(40*dpi/96.0);
        return rect.Height>top+48 ? Rectangle.FromLTRB(rect.Left,rect.Top+top,rect.Right,rect.Bottom) : Rectangle.Empty;
    }

#if METRICS
    internal static string Describe(IntPtr w) {
        Box a,b;
        GetWindowRect(w,out a);
        DwmGetWindowAttribute(w,9,out b,16);
        var p=new XY();
        ClientToScreen(w,ref p);
        return String.Format("HWND {0}, visible={1}, iconic={2}, zoomed={3}, dpi={4}, window=({5},{6})-({7},{8}), frame=({9},{10})-({11},{12}), client origin={13},{14}, body={15}",
            w,IsWindowVisible(w),IsIconic(w),IsZoomed(w),GetDpiForWindow(w),a.L,a.T,a.R,a.B,
            b.L,b.T,b.R,b.B,p.X,p.Y,Body(w));
    }
#endif
}
