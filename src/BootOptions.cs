using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("DeepSeek Harness 启动动画开关")]
[assembly: AssemblyVersion("3.0.0.0")]

[ComImport, Guid("00021401-0000-0000-C000-000000000046")]
class ShellLink { }

[ComImport, Guid("000214F9-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellLinkW {
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, IntPtr data, uint flags);
    void GetIDList(out IntPtr id);
    void SetIDList(IntPtr id);
    void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int size);
    void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int size);
    void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
    void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int size);
    void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
    void GetHotkey(out short key);
    void SetHotkey(short key);
    void GetShowCmd(out int cmd);
    void SetShowCmd(int cmd);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, out int index);
    void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);
    void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
    void Resolve(IntPtr hwnd, uint flags);
    void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
}

static class Options {
    const string Title = "DeepSeek Harness · 启动动画";
    const string LinkName = "DeepSeek Harness.lnk";
    static readonly string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string app = Path.Combine(local, @"Programs\DeepSeek Harness\DeepSeek Harness.exe");
    static readonly string dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string boot = Path.Combine(dir,"HarnessBoot.exe");
    static readonly string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
    static readonly string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
    static readonly string[] paths = {
        Path.Combine(programs,LinkName),
        Path.Combine(desktop,LinkName)
    };
    static readonly string[] backupNames = {"StartMenu.original.lnk.bak","Desktop.original.lnk.bak"};
    [DllImport("shell32.dll", CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int change, uint flags, [MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr unused);

    static bool Same(string a, string b) {
        return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
    }
    static string Inspect(string path,string make) {
        object obj=new ShellLink();
        try {
            var link=(IShellLinkW)obj;
            var file=(IPersistFile)obj;
            file.Load(path,0);
            var target=new StringBuilder(1024);
            link.GetPath(target,target.Capacity,IntPtr.Zero,4);
            var args=new StringBuilder(1024);
            link.GetArguments(args,args.Capacity);
            if (args.Length!=0) return "";
            if (make!=null && Same(target.ToString(),app)) {
                link.SetPath(boot);
                link.SetWorkingDirectory(Path.GetDirectoryName(boot));
                link.SetIconLocation(app,0);
                file.Save(make,false);
            }
            return target.ToString();
        } finally { Marshal.FinalReleaseComObject(obj); }
    }
    static void Replace(string path,byte[] data) {
        string temp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
        try {
            File.WriteAllBytes(temp,data);
            File.Replace(temp,path,null);
            SHChangeNotify(0x2000,0x5,path,IntPtr.Zero);
        } finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    static void Change(bool on,List<int> ids) {
        if (!File.Exists(app)) throw new FileNotFoundException("无法找到 DeepSeek Harness 客户端。");
        if (on && !File.Exists(boot)) throw new FileNotFoundException("无法找到本机的启动动画程序。");
        string source=on?app:boot;
        string dest=on?boot:app;
        var previous=new Dictionary<string,byte[]>();
        var prepared=new Dictionary<string,byte[]>();
        foreach (int id in ids) {
            string path=paths[id];
            if (!Same(Inspect(path,null),source)) continue;
            byte[] before=File.ReadAllBytes(path);
            string backup=Path.Combine(dir,backupNames[id]);
            string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".lnk");
            try {
                if (on) {
                    File.Copy(path,backup,true);
                    Inspect(path,temp);
                } else {

                    File.Copy(backup,temp,false);
                }
                if (!Same(Inspect(temp,null),dest)) throw new IOException("快捷方式校验失败。");
                previous[path]=before;
                prepared[path]=File.ReadAllBytes(temp);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        var changed=new List<string>();
        try {
            foreach (var entry in prepared) {
                if (!Same(Inspect(entry.Key,null),source)) throw new IOException("快捷方式已被其他程序更改。");
                Replace(entry.Key,entry.Value);
                changed.Add(entry.Key);
                if (!Same(Inspect(entry.Key,null),dest)) throw new IOException("写入后校验失败。");
            }
        } catch {
            foreach (string path in changed) Replace(path,previous[path]);
            throw;
        }
    }
    [STAThread]
    public static int Main(string[] args) {
        bool ui=args.Length==0;
        try {
            var ids=new List<int>();
            int active=0;
            for (int id=0;id<paths.Length;id++) {
                if (!File.Exists(paths[id])) continue;
                string target=Inspect(paths[id],null);
                if (Same(boot,target)) active++;
                else if (!Same(app,target)) continue;
                ids.Add(id);
            }
            if (ids.Count==0) throw new IOException("未找到可切换的默认快捷方式。你仍然可以直接运行同目录的 HarnessBoot.exe。");
            bool enable=active==0;
            if (ui) {
                string prompt=enable ?
                    "要启用 5 秒启动动画吗？\n\n本工具会备份并更新桌面根目录和开始菜单中指向原客户端的快捷方式。请保留本文件夹。" :
                    "要关闭启动动画，恢复原来的快捷方式吗？\n\n关闭后，桌面和开始菜单将直接打开 DeepSeek Harness。再次运行本工具可以重新启用动画。";
                if (MessageBox.Show(prompt,Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return 0;
            } else if (args[0]=="--enable") enable=true;
            else if (args[0]=="--restore") enable=false;
            else if (args[0]=="--check") return active==ids.Count?0:1;
            else return 2;
            Change(enable,ids);
            if (ui) MessageBox.Show(enable ? "启动动画已开启。" : "已还原原来的快捷方式。",Title);
            return 0;
        } catch (Exception e) {
            if (ui) MessageBox.Show(e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Information);
            else Console.Error.WriteLine(e.ToString());
            return 3;
        }
    }
}
