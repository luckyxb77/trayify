using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Linq;
using System.Text;

sealed class WebApp {
    public string Name, Profile, Id, Edge, IconPath, Title;
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static readonly string Root = Path.Combine(Local,"Trayify","Apps");
    public static string Exe { get { return System.Windows.Forms.Application.ExecutablePath; } }
    public string Key { get { return Hash(Profile + "/" + Id); } }
    public string Folder { get { return Path.Combine(Root,Key); } }
    public string Link { get { return Path.Combine(Folder,"Original.lnk"); } }
    public string Startup { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Trayify-"+Key+".lnk"); } }
    public bool Enabled { get { return File.Exists(Link); } }
    public bool Hidden { get { return File.Exists(Path.Combine(Folder,"hidden")); } }
    public string DisplayName {
        get {
            string path=Path.Combine(Folder,"alias.txt");
            return File.Exists(path)?File.ReadAllText(path).Trim():Name;
        }
        set {
            Directory.CreateDirectory(Folder);
            string path=Path.Combine(Folder,"alias.txt");
            if(string.IsNullOrWhiteSpace(value)||value.Trim()==Name)File.Delete(path);
            else File.WriteAllText(path,value.Trim());
        }
    }
    public void HideFromList(){
        Directory.CreateDirectory(Folder);
        if(Enabled||Auto)Disable();
        File.WriteAllText(Path.Combine(Folder,"hidden"),"");
    }
    public void Restore(){
        if(Hidden)File.Delete(Path.Combine(Folder,"hidden"));
    }
    public bool Auto { get { return File.Exists(Startup); } }
    public string Args { get { return "--app "+Key; } }
    public static string Hash(string s) {
        using(var sha=System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","").Substring(0,32);
    }
    public static bool ValidKey(string key) { return Regex.IsMatch(key, @"\A[A-F0-9]{32}\z"); }
    public static string Signal(string title) { return @"Local\Trayify.App."+Hash(title); }
    public bool Running {
        get { EventWaitHandle e; if(!EventWaitHandle.TryOpenExisting(Signal(Title),out e))return false;
            e.Dispose(); return true; }
    }
    public void Start() {
        if(Enabled)Process.Start(Exe,Args);
        else Process.Start(Edge,EdgeArgs);
    }
    string EdgeArgs { get { return "--profile-directory=\""+Profile+"\" --app-id="+Id; } }
    public void Enable() {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder,"title.txt"),Title);
        File.WriteAllLines(Path.Combine(Folder,"info.txt"),new[]{Name,Profile,Id,Edge,IconPath});
        SaveLink(Link,Edge,EdgeArgs);
        Restore();
    }
    void SaveLink(string path,string file,string args) {
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        link.TargetPath=file;
        link.Arguments=args;
        link.WorkingDirectory=Path.GetDirectoryName(file);
        if(File.Exists(IconPath))link.IconLocation=IconPath+",0";
        link.Save();
    }
    public void Login(bool on) {
        if(on)SaveLink(Startup,Exe,Args+" --tray");
        else if(Auto)File.Delete(Startup);
    }
    public void Disable() {
        Login(false);
        EventWaitHandle stop;
        if(Enabled && EventWaitHandle.TryOpenExisting(Signal(Title)+".Stop",out stop))
            using(stop)stop.Set();
        if(Enabled)File.Delete(Link);
    }
    public static IEnumerable<string> Entries(string folder,bool dirs,string pattern) {
        try { return dirs?Directory.GetDirectories(folder,pattern):Directory.GetFiles(folder,pattern); }
        catch(IOException){return new string[0];}
        catch(UnauthorizedAccessException){return new string[0];}
    }
    public static WebApp Import(string path) {
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(path);
        string args=link.Arguments;
        string edge=link.TargetPath;
        var id=Regex.Match(args,@"(?:^|\s)--app-id=([a-p]{32})(?:\s|$)");
        var profile=Regex.Match(args,"--profile-directory=(?:\"([^\"]+)\"|(\\S+))");
        string name=Path.GetFileNameWithoutExtension(path);
        string dir=profile.Success?profile.Groups[1].Value+profile.Groups[2].Value:"Default";
        if(!id.Success || !File.Exists(edge) || !Regex.IsMatch(Path.GetFileName(edge),@"^msedge(_proxy)?\.exe$",RegexOptions.IgnoreCase)
            || dir.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
            throw new Exception(Manager.T("Choose an installed Edge app shortcut.","请选择 Edge 安装的网页应用原始快捷方式。"));
        var app=Scan().FirstOrDefault(a=>a.Id==id.Groups[1].Value && a.Profile==dir);
        if(app!=null)return app;
        string icon=link.IconLocation;
        return new WebApp{Id=id.Groups[1].Value,Name=name,Title=name,Profile=dir,Edge=edge,IconPath=Regex.Replace(icon,@",-?\d+$","")};
    }
    public static List<WebApp> Scan() {
        var apps=new Dictionary<string,WebApp>();
        string edge=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Local}
            .Select(p=>Path.Combine(p,@"Microsoft\Edge\Application\msedge.exe")).FirstOrDefault(File.Exists);
        if(edge!=null)foreach(string profile in Entries(Path.Combine(Local,@"Microsoft\Edge\User Data"),true,"*")){
            foreach(string dir in Entries(Path.Combine(profile,"Web Applications"),true,"_crx_*")){
                string id=Path.GetFileName(dir).Substring(5).TrimStart('_');
                if(!Regex.IsMatch(id,"^[a-p]{32}$"))continue;
                string ico=Entries(dir,false,"*.ico").FirstOrDefault();
                if(ico==null)continue;
                string name=Path.GetFileNameWithoutExtension(ico);
                var a=new WebApp{Name=name,Title=name,Id=id,Edge=edge,Profile=Path.GetFileName(profile),IconPath=ico};
                apps[a.Key]=a;
            }
        }
        foreach(string folder in Entries(Root,true,"*")){
            try{
                if(!ValidKey(Path.GetFileName(folder)))continue;
                var data=File.ReadAllLines(Path.Combine(folder,"info.txt"));
                if(data.Length!=5)continue;
                WebApp a;
                if(!apps.TryGetValue(Path.GetFileName(folder),out a)){
                    if(edge==null||!Regex.IsMatch(data[2],"^[a-p]{32}$")||data[1].IndexOfAny(Path.GetInvalidFileNameChars())>=0)continue;
                    a=new WebApp{Name=data[0],Profile=data[1],Id=data[2],Edge=edge,IconPath=data[4]};
                    if(Path.GetFileName(folder)!=a.Key)continue;
                    apps[a.Key]=a;
                }
                string title=File.ReadAllText(Path.Combine(folder,"title.txt")).Trim();
                if(title.Length>0)a.Title=title;
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        return apps.Values.OrderByDescending(a=>a.Enabled).ThenBy(a=>a.Name).ToList();
    }
}
