using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

class Trayify : ApplicationContext {
    static string Title;
    static string Home = AppDomain.CurrentDomain.BaseDirectory;
    static EventWaitHandle stop;
    delegate bool Visitor(IntPtr h, IntPtr arg);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor v, IntPtr arg);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
    struct Rect {public int x,y,right,bottom;}
    class Owner : IWin32Window { public IntPtr Handle {get;set;} }
    class CloseButton : Form {
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
        public CloseButton(){
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.None;
            BackColor=SystemColors.Window;
            Text=Manager.T("Hide to tray","收起到托盘");
            MouseEnter+=delegate{BackColor=Color.FromArgb(196,43,28);};
            MouseLeave+=delegate{BackColor=SystemColors.Window;};
        }
        protected override void OnPaint(PaintEventArgs e){
            int x=Width/2,y=Height/2,d=Math.Max(4,Height/7);
            using(var p=new Pen(BackColor==SystemColors.Window?SystemColors.WindowText:Color.White,Math.Max(1,Height/32))){
                e.Graphics.DrawLine(p,x-d,y-d,x+d,y+d);
                e.Graphics.DrawLine(p,x-d,y+d,x+d,y-d);
            }
        }
    }
    IntPtr target;
    CloseButton close;
    ToolTip tip=new ToolTip();
    NotifyIcon icon=new NotifyIcon();
    System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    EventWaitHandle wake;
    DateTime nextLaunch, nextCheck;
    bool quiet;
    Rect last;
    static bool Match(IntPtr h){
        var name=new StringBuilder(1024);
        GetWindowText(h,name,name.Capacity);
        if(name.ToString()!=Title)return false;
        int id;
        GetWindowThreadProcessId(h,out id);
        try{using(var p=Process.GetProcessById(id))return p.ProcessName=="msedge";}
        catch(ArgumentException){return false;}
    }
    static IntPtr Find(){
        IntPtr found=IntPtr.Zero;
        EnumWindows(delegate(IntPtr h,IntPtr arg){
            if(!Match(h))return true;
            found=h;
            return !IsWindowVisible(h);
        },IntPtr.Zero);
        return found;
    }
    void HideApp(){
        if(close!=null)close.Hide();
        if(Match(target))ShowWindowAsync(target,0);
    }
    void Open(){
        quiet=false;
        if(!Match(target))target=Find();
        if(Match(target)){
            ShowWindowAsync(target,IsIconic(target)?9:5);
            SetForegroundWindow(target);
        }else Launch();
    }
    void Launch(){
        if(DateTime.UtcNow<nextLaunch)return;
        nextLaunch=DateTime.UtcNow.AddSeconds(30);
        try{Process.Start(new ProcessStartInfo(Path.Combine(Home,"Original.lnk")){UseShellExecute=true});}
        catch(Exception){icon.ShowBalloonTip(5000,"Trayify",Manager.T("Check the original Edge app shortcut.","请检查 Edge 应用快捷方式。"),ToolTipIcon.Warning);}
    }
    void Tick(){
        if(stop.WaitOne(0)){
            if(Match(target))ShowWindowAsync(target,5);
            ExitThread();
            return;
        }
        if(wake.WaitOne(0))Open();
        if(!Match(target)){
            if(close!=null){close.Dispose();close=null;}
            target=Find();
            if(target==IntPtr.Zero){if(quiet && DateTime.UtcNow>nextLaunch)quiet=false;return;}
        }
        if(quiet){quiet=false;HideApp();return;}
        if(!IsWindowVisible(target)||IsIconic(target)){
            if(close!=null)close.Hide();
            return;
        }
        Rect r;
        if(!GetWindowRect(target,out r))return;
        if(last.Equals(r)&&DateTime.UtcNow<nextCheck&&close!=null&&close.Visible)return;
        last=r;
        nextCheck=DateTime.UtcNow.AddSeconds(3);
        try{
            var window=AutomationElement.FromHandle(target);
            // Edge exposes its caption close button as view_7. Check bounds before covering it.
            var button=window.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"view_7"));
            if(button==null||button.Current.ControlType!=ControlType.Button||button.Current.IsOffscreen){
                if(close!=null)close.Hide();
                return;
            }
            var b=button.Current.BoundingRectangle;
            if(b.IsEmpty||b.Width<20||b.Width>200||b.Height<16||b.Height>130||Math.Abs(b.Right-r.right)>45||Math.Abs(b.Top-r.y)>45){
                if(close!=null)close.Hide();
                return;
            }
            if(close==null||close.IsDisposed){
                close=new CloseButton();
                close.Click+=delegate{HideApp();};
                tip.SetToolTip(close,Manager.T("Hide to tray","收起到托盘"));
            }
            close.Bounds=new Rectangle((int)b.X,(int)b.Y,(int)b.Width,(int)b.Height);
            if(!close.Visible)close.Show(new Owner{Handle=target});
        }catch(Exception){if(close!=null&&!close.IsDisposed)close.Hide();}
    }
    Trayify(bool hidden,EventWaitHandle signal){
        quiet=hidden;
        wake=signal;
        var menu=new ContextMenuStrip();
        menu.Items.Add(Manager.T("Open","打开"),null,delegate{Open();});
        menu.Items.Add(Manager.T("Hide to tray","收起到托盘"),null,delegate{HideApp();});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Manager.T("Stop Trayify","停止托管"),null,delegate{
            if(Match(target))ShowWindowAsync(target,5);
            ExitThread();
        });
        menu.Items.Add(Manager.T("Quit app and Trayify","退出应用和 Trayify"),null,delegate{
            timer.Stop();
            if(Match(target)){
                ShowWindowAsync(target,5);
                PostMessage(target,0x10,IntPtr.Zero,IntPtr.Zero);
            }
            ExitThread();
        });
        icon.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        try{
            var info=File.ReadAllLines(Path.Combine(Home,"info.txt"));
            if(info.Length==5 && File.Exists(info[4]))icon.Icon=new Icon(info[4],32,32);
        }catch(Exception){}
        icon.Text=Title.Substring(0,Math.Min(63,Title.Length));
        icon.ContextMenuStrip=menu;
        icon.DoubleClick+=delegate{Open();};
        icon.Visible=true;
        target=Find();
        if(target==IntPtr.Zero)Launch();
        else if(!quiet)Open();
        timer.Interval=250;
        timer.Tick+=delegate{Tick();};
        timer.Start();
    }
    protected override void ExitThreadCore(){
        timer.Dispose();
        icon.Visible=false;
        icon.Dispose();
        if(close!=null)close.Dispose();
        tip.Dispose();
        base.ExitThreadCore();
    }
    [STAThread] static void Main(string[] args){
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        if(args.Length==2 && args[0]=="--open" && WebApp.ValidKey(args[1])){
            var app=WebApp.Scan().Find(a=>a.Key==args[1]);
            if(app!=null){app.Start();return;}
        }
        if(args.Length>=2 && args[0]=="--app" && WebApp.ValidKey(args[1]))
            Home=Path.Combine(WebApp.Root,args[1]);
        else if(!File.Exists(Path.Combine(Home,"Original.lnk"))){
            new Manager().Run();
            return;
        }
        string path=Path.Combine(Home,"title.txt");
        Title=File.Exists(path)?File.ReadAllText(path).Trim():"";
        if(Title.Length==0 || Title.Length>=1023 || !File.Exists(Path.Combine(Home,"Original.lnk"))){
            MessageBox.Show(Manager.T("Enable the app in Trayify first.","请先在 Trayify 中启用此应用。"),"Trayify");
            return;
        }
        bool first;
        bool hidden=Array.IndexOf(args,"--tray")>=0;
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,WebApp.Signal(Title),out first)){
            if(!first){if(!hidden)signal.Set();return;}
            stop=new EventWaitHandle(false,EventResetMode.AutoReset,WebApp.Signal(Title)+".Stop");
            Application.EnableVisualStyles();
            using(stop)Application.Run(new Trayify(hidden,signal));
        }
    }
}
