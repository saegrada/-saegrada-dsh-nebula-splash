using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Rectangle = System.Drawing.Rectangle;

[assembly: AssemblyTitle("DeepSeek Harness · 启动动画")]
[assembly: AssemblyDescription("Local splash screen for DeepSeek Harness")]
[assembly: AssemblyVersion("3.0.0.0")]

internal static class Launch {
    internal const string Title = "DeepSeek Harness · 启动动画";
    internal static readonly string Exe = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Programs\DeepSeek Harness\DeepSeek Harness.exe");
    internal static bool preview;
    private static bool started;
    internal static string error;
    internal static void OpenHarness() {
        if (preview || started) return;
        try {
            var info = new ProcessStartInfo(Exe) {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(Exe)
            };
            using (Process proc = Process.Start(info)) {
                if (proc == null) throw new InvalidOperationException("无法创建客户端进程。");
                started = true;
            }
        } catch (Exception e) {
            error = "无法打开 DeepSeek Harness。\n\n" + Exe + "\n\n" + e.Message;
        }
    }

    [STAThread]
    public static int Main(string[] args) {
        string op = args.Length == 0 ? "" : args[0];
        if (op == "--verify") {
            try {
                var film = new Film();
                for (int i=0; i<Film.Frames; i++) film.Decode(i);
                return 0;
            } catch { return 1; }
        }
#if METRICS
        if (op == "--probe") {
            var w = ClientArea.Find();
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"geometry.txt"),
                w==IntPtr.Zero ? "waiting" : ClientArea.Describe(w));
            return w==IntPtr.Zero ? 1 : 0;
        }
        if (op == "--samples") return LayoutTest.Sample();
        if (op == "--follow-test") return LayoutTest.Follow();
        if (op == "--export") return LayoutTest.Export();
#endif
        preview = (op == "--preview");
#if PREVIEW
        preview = true;
#endif
        if (!preview && !File.Exists(Exe)) {
            MessageBox.Show("找不到 DeepSeek Harness，请检查客户端的位置。\n\n" + Exe,Title,
                MessageBoxButton.OK, MessageBoxImage.Information);
            return 2;
        }
        bool first;
        string mutex=@"Local\DeepSeekHarness.OrbitalSplash.v3"+(preview?".preview":"");
        using (var once = new Mutex(false, mutex, out first)) {
            if (!first) return 0;
            try {
                AppContext.SetSwitch("Switch.System.Windows.DoNotScaleForDpiChanges", false);
                var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
                app.DispatcherUnhandledException += (s,e) => {
                    e.Handled = true;
                    app.Shutdown();
                };
                var splash = new Splash();
                OpenHarness();
                if (error==null && splash.Prepare()) app.Run(splash);
            } catch (Exception e) {
#if METRICS
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"boot-error.txt"),e.ToString());
#endif
                if (preview) error = e.ToString();
            } finally {
                if (!started && error == null) OpenHarness();
            }
        }
        if (error == null) return 0;
        MessageBox.Show(error, Title, MessageBoxButton.OK, MessageBoxImage.Information);
        return 3;
    }
}

// Each frame is independent. A slow display can skip ahead without changing duration.
internal sealed class Film {
    internal const int W=1920, H=1080, Fps=30, Frames=150;
    internal readonly byte[] Pixels = new byte[W*H];
    readonly int[] starts = new int[Frames], lengths = new int[Frames];
    readonly byte[] data;
    internal Film() {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Animation"))
        using (var r = new BinaryReader(stream)) {
            data = r.ReadBytes(checked((int)stream.Length));
        }
        using (var r = new BinaryReader(new MemoryStream(data, false))) {
            if (r.ReadInt32()!=W || r.ReadInt32()!=H || r.ReadInt32()!=Fps ||
                r.ReadInt32()!=Frames) throw new InvalidDataException();
            for (int i=0; i<Frames; i++) {
                lengths[i] = r.ReadInt32();
                starts[i] = (int)r.BaseStream.Position;
                if (lengths[i] <= 0 || lengths[i] > data.Length-starts[i]) throw new InvalidDataException();
                r.BaseStream.Position += lengths[i];
            }
        }
    }
    internal void Decode(int i) {
        using (var stream = new MemoryStream(data,starts[i],lengths[i],false))
        using (var deflate = new DeflateStream(stream,CompressionMode.Decompress)) {
            int at=0;
            while (at<Pixels.Length) {
                int n = deflate.Read(Pixels, at, Pixels.Length-at);
                if (n==0) throw new EndOfStreamException();
                at += n;
            }
        }
    }
}

internal sealed class Splash : Window {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr win,IntPtr after,int x,int y,int width,int height,uint flags);
    readonly Artwork artwork = new Artwork();
    readonly Stopwatch clock = new Stopwatch();
    readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Render);
    IntPtr handle, client;
    Rectangle previous;
    bool ending, hadFocus;
    int last=-1;
#if METRICS
    readonly System.Text.StringBuilder log = new System.Text.StringBuilder();
    void Mark(string s) { log.AppendLine(clock.ElapsedMilliseconds.ToString()+" "+s); }
#else
    void Mark(string s) { }
#endif
    internal Splash() {
        Title=Launch.Title;
        Content=artwork;
        Background=System.Windows.Media.Brushes.Black;
        ShowInTaskbar=Launch.preview;
        ShowActivated=Launch.preview;
        if (Launch.preview) {
            Title="DeepSeek Harness  ·  拖动边框调整画幅  ·  空格重播  ·  Esc 退出";
            Width=1000; Height=688; MinWidth=280; MinHeight=260;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
        } else {
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;
            WindowStartupLocation=WindowStartupLocation.Manual;
            // Never cover a monitor before the client's bounds are known.
            Width=1; Height=1;
        }
        SourceInitialized += (s,e) => {
            handle=new WindowInteropHelper(this).Handle;
            if (!Launch.preview) Fit(true);
        };
        Loaded += (s,e) => {
            if (!Launch.preview) Fit(true);
            clock.Start();
            timer.Interval=TimeSpan.FromMilliseconds(10);
            timer.Tick+=Tick;
            timer.Start();
            Tick(this,EventArgs.Empty);
        };
        PreviewKeyDown += (s,e) => {
            if (Launch.preview && (e.Key==Key.Space || e.Key==Key.Enter)) {
                e.Handled=true;
                if (!e.IsRepeat) Replay();
                return;
            }
            if (e.Key==Key.Escape || e.Key==Key.Space || e.Key==Key.Enter) {
                e.Handled=true; Finish();
            }
        };
        PreviewMouseDown += (s,e) => {
            e.Handled=true;
            if (Launch.preview) Replay();
            else Finish();
        };
        Closed += (s,e) => {
            timer.Stop();
#if METRICS
            Mark("closed");
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"animation-test.txt"),log.ToString());
#endif
        };
    }
    void Replay() {
        last=-1;
        clock.Restart();
        timer.Start();
        Tick(this,EventArgs.Empty);
    }
    internal bool Prepare() {
        if (Launch.preview) return true;
        var boot=Stopwatch.StartNew();
        // Tray windows can start out minimized or hidden. Never guess a screen
        // or show a disconnected splash when the client has failed to start.
        while (boot.ElapsedMilliseconds<12000) {
            client=ClientArea.Find();
            if (client!=IntPtr.Zero && ClientArea.IsWindowVisible(client)
                && !ClientArea.Body(client).IsEmpty) {
                new WindowInteropHelper(this).Owner=client;
#if METRICS
                Mark("bound after " + boot.ElapsedMilliseconds + "ms: " + ClientArea.Describe(client));
#endif
                return true;
            }
            Thread.Sleep(30);
        }
        return false;
    }
#if METRICS
    internal void TestOwner(IntPtr owner) {
        client=owner;
        new WindowInteropHelper(this).Owner=client;
    }
#endif
    bool Fit(bool force) {
        if (!ClientArea.IsWindowVisible(client) || ClientArea.IsIconic(client)) return false;
        Rectangle r=ClientArea.Body(client);
        if (r.IsEmpty) return false;
        if (force || r!=previous || ClientArea.Position(handle)!=r) {
            // Only position this overlay. The client keeps its own size, screen,
            // window state, keyboard focus and native title-bar hit testing.
            if (!SetWindowPos(handle,IntPtr.Zero,r.X,r.Y,r.Width,r.Height,0x0214)) return false;
            previous=r;
            Mark("fit " + r.ToString());
        }
        return true;
    }
    void Finish() {
        if (ending) return;
        ending=true;
        timer.Stop();
        Close();
    }
    void Tick(object unused,EventArgs e) {
        if (ending) return;
        try {
            double t=clock.Elapsed.TotalSeconds;
            if (!Launch.preview) {
                if (!Fit(false)) { Finish(); return; }
                IntPtr front=ClientArea.GetForegroundWindow();
                if (front==client || front==handle) {
                    hadFocus=true;
                    if (GetAsyncKeyState(0x1B)<0) { Finish(); return; }
                } else if (hadFocus && front!=IntPtr.Zero && t>.25) {
                    Finish(); return;
                }
            }
            if (t>=5) {
                if (Launch.preview) {
                    artwork.ShowFrame(Film.Frames-1);
                    timer.Stop();
                } else Finish();
                return;
            }
            int number=Math.Min(Film.Frames-1,(int)(t*Film.Fps));
            if (number!=last) {
                artwork.ShowFrame(number);
                last=number;
                Mark("frame " + number);
#if METRICS
                if (number%15==0 || number==149) Mark("DIP " + ActualWidth + " x " + ActualHeight +
                    (Launch.preview ? "" : " " + ClientArea.Describe(handle)));
#endif
            }
            if (!Launch.preview && t>4.72) {
                double u=(5-t)/.28;
                Opacity=u*u*(3-2*u);
            }
        } catch (Exception problem) {
            Mark(problem.ToString()); Finish();
        }
    }
}
