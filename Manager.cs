using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

[assembly:System.Reflection.AssemblyCompany("BrandjuhNL")]
[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
namespace BrandjuhNL {
class Mod {
    public string Id,Version,Title,Info,Sha;
    public string FileName { get {return "BrandjuhNL."+Id+".dll";} }
}
class Library {
    public const string Base="https://raw.githubusercontent.com/Brandjuh/DeepShaft/main/";
    public const string LoaderUrl="https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.3/BepInEx_win_x64_5.4.23.3.zip";
    const string LoaderHash="41A089E5B1B1F0713B331346BAF6677B1184C69EABEBF51101097954E854C749";
    public string Root;
    public List<Mod> Mods=new List<Mod>();
    public string Plugins {get{return Path.Combine(Root,"BepInEx","plugins");}}
    public bool Loaded {get{return File.Exists(Path.Combine(Root,"BepInEx/core/BepInEx.dll")) && File.Exists(Path.Combine(Root,"winhttp.dll")) && File.Exists(Path.Combine(Root,"doorstop_config.ini"));}}
    public static string Hash(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    public static byte[] Fetch(string url){
        using(var wc=new WebClient()){
            wc.Headers["User-Agent"]="BrandjuhNL-DeepShaftManager/1.0";
            wc.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            return wc.DownloadData(url);
        }
    }
    public void Parse(string text){
        var rows=new List<Mod>();
        foreach(string line in text.TrimStart('\uFEFF').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            string[] r=line.Split('\t');
            if(r.Length!=5 || !Regex.IsMatch(r[0],"^[A-Za-z0-9]{1,60}$") || !Regex.IsMatch(r[4],"^[0-9A-F]{64}$")
                || rows.Any(m=>String.Equals(m.Id,r[0],StringComparison.OrdinalIgnoreCase)))throw new IOException("Invalid catalog.");
            rows.Add(new Mod{Id=r[0],Version=r[1],Title=r[2],Info=r[3],Sha=r[4]});
        }
        if(rows.Count==0) throw new IOException("Empty catalog.");
        Mods=rows;
    }
    static void CheckDir(string path){
        if(Directory.Exists(path) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Linked directory detected. Choose a regular game folder.");
    }
    public void Check(){
        if(!File.Exists(Path.Combine(Root,"DeepShaft.exe")) || !File.Exists(Path.Combine(Root,"DeepShaft_Data/Managed/DeepShaft.Runtime.dll")))
            throw new IOException("Select DeepShaft.exe in a valid game installation.");
        CheckDir(Path.Combine(Root,"BepInEx"));CheckDir(Plugins);
        CheckDir(Path.Combine(Root,"BepInEx/core"));CheckDir(Path.Combine(Root,"BrandjuhNL-Backups"));
    }
    public static void Closed(){
        if(Process.GetProcessesByName("DeepShaft").Length>0)throw new IOException("Close Deep Shaft before changing files.");
    }
    public void InstallLoader(byte[] archive){
        Check();
        if(Hash(archive)!=LoaderHash)throw new IOException("BepInEx checksum failed.");
        string[] reserved={"winhttp.dll","doorstop_config.ini",".doorstop_version","BepInEx/core"};
        if(reserved.Any(x=>File.Exists(Path.Combine(Root,x)) || Directory.Exists(Path.Combine(Root,x))))
            throw new IOException("Existing loader files found. Check your installation manually.");
        var created=new List<string>();
        try {
            using(var zip=new ZipArchive(new MemoryStream(archive),ZipArchiveMode.Read)){
                foreach(var e in zip.Entries){
                    if(!e.FullName.StartsWith("BepInEx/core/",StringComparison.Ordinal) && !reserved.Contains(e.FullName))continue;
                    if(e.FullName.Contains("..") || e.Name=="")continue;
                    string path=Path.Combine(Root,e.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using(var dst=new FileStream(path,FileMode.CreateNew)){
                        created.Add(path);
                        using(var src=e.Open())src.CopyTo(dst);
                    }
                }
            }
            if(!Loaded)throw new IOException("Incomplete archive.");
            Directory.CreateDirectory(Plugins);
        }catch{
            foreach(string path in created)File.Delete(path);
            throw;
        }
    }
    public string On(Mod m){return Path.Combine(Plugins,m.FileName);}
    public string State(Mod m){
        string p=On(m);
        if(File.Exists(p)&&File.Exists(p+".disabled"))return "Conflict";
        return File.Exists(p)?"Enabled":File.Exists(p+".disabled")?"Disabled":"Not installed";
    }
    public bool Current(Mod m){
        string p=On(m);
        if(!File.Exists(p))p+=".disabled";
        return File.Exists(p)&&Hash(File.ReadAllBytes(p))==m.Sha;
    }
    public void Apply(Mod m,string action,byte[] data){
        Check();
        string state=State(m),on=On(m),off=on+".disabled";
        if(state=="Conflict")throw new IOException("Both enabled and disabled files exist. Resolve the duplicate first.");
        bool exists=state!="Not installed";
        string path=state=="Disabled"?off:on;
        if(!exists && action!="Install")throw new IOException("Refresh the catalog and try again.");
        if(action!="Remove" && action!="Disable"){
            if(!Loaded)throw new IOException("Install BepInEx first.");
            Mod op=Mods.FirstOrDefault(x=>x.Id=="RoadheaderOperator");
            if(m.Id=="MoneyTrainer" && op!=null && State(op)!="Not installed" && !Current(op))
                throw new IOException("Update Roadheader Operator first to avoid a duplicate money trainer.");
        }
        if(action=="Disable" && state=="Enabled"){File.Move(on,off);return;}
        if(action=="Enable" && state=="Disabled"){File.Move(off,on);return;}
        string backup=Path.Combine(Root,"BrandjuhNL-Backups",Guid.NewGuid().ToString("N").Substring(0,12)+"-"+m.FileName+".bak");
        if(exists)Directory.CreateDirectory(Path.GetDirectoryName(backup));
        if(action=="Remove"){File.Move(path,backup);return;}
        if((action!="Install" && action!="Update") || (action=="Install")==exists || data==null || Hash(data)!=m.Sha)
            throw new IOException("File or catalog changed. Refresh and retry.");
        Directory.CreateDirectory(Plugins);
        string tmp=Path.Combine(Plugins,Path.GetRandomFileName());
        try{
            File.WriteAllBytes(tmp,data);
            if(exists)File.Replace(tmp,path,backup);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
class Manager : Form {
    Library lib=new Library();
    Label folder=new Label(),status=new Label(),details=new Label();
    ListView list=new ListView();
    Button install,toggle,remove,loader;
    bool valid;
    string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BrandjuhNL","DeepShaftManager","folder.txt");
    Mod Selected {get{return list.SelectedItems.Count==1?(Mod)list.SelectedItems[0].Tag:null;}}
    Color orange=Color.FromArgb(255,172,78);
    T Put<T>(T c,int x,int y,int w,int h,string text) where T:Control {
        c.SetBounds(x,y,w,h);c.Text=text;Controls.Add(c);return c;
    }
    Button ButtonAt(string label,int x,int y,int w,EventHandler click){
        var b=Put(new Button(),x,y,w,36,label);
        b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=Color.FromArgb(53,66,79);b.Click+=click;return b;
    }
    Manager(){
        Text="Deep Shaft  /  BrandjuhNL";
        Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(850,676);FormBorderStyle=FormBorderStyle.FixedSingle;
        StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;
        BackColor=Color.FromArgb(21,29,38);ForeColor=Color.WhiteSmoke;
        Put(new Label(),22,17,550,40,"DEEP SHAFT    /    MOD MANAGER").Font=new Font("Segoe UI",18,FontStyle.Bold);
        ButtonAt("Refresh",699,17,128,delegate{Reload();});
        Put(folder,24,66,795,25,"Choose your game folder to begin.").AutoEllipsis=true;
        ButtonAt("Select DeepShaft.exe",24,97,208,delegate{
            using(var d=new OpenFileDialog{Filter="Deep Shaft|DeepShaft.exe",Title="Select DeepShaft.exe"}){
                if(d.ShowDialog()!=DialogResult.OK)return;
                try{Choose(Path.GetDirectoryName(d.FileName));Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,lib.Root);}
                catch(Exception e){Error(e);}
            }
        });
        loader=ButtonAt("Install BepInEx",244,97,205,delegate{Change("Loader");});
        Put(list,24,151,803,327,"");
        list.View=View.Details;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;
        list.BackColor=Color.FromArgb(30,40,52);list.ForeColor=ForeColor;list.BorderStyle=BorderStyle.None;
        list.Columns.Add("MOD",265);list.Columns.Add("VERSION",120);list.Columns.Add("STATE",160);list.Columns.Add("PACKAGE",225);
        list.SmallImageList=new ImageList{ImageSize=new Size(1,25)};
        list.SelectedIndexChanged+=delegate{Actions();};
        Put(details,24,493,797,60,"");
        install=ButtonAt("Install",24,558,146,delegate{Change(install.Text);});
        install.BackColor=orange;install.ForeColor=Color.Black;
        toggle=ButtonAt("Disable",182,558,146,delegate{Change(toggle.Text);});
        remove=ButtonAt("Remove",340,558,146,delegate{Change("Remove");});
        Put(status,24,614,800,52,"").ForeColor=orange;
        Actions();
        Shown+=delegate{
            try{var dir=File.Exists(config)?File.ReadAllText(config):AppDomain.CurrentDomain.BaseDirectory;
                if(File.Exists(Path.Combine(dir,"DeepShaft.exe")))Choose(dir);
            }catch(Exception e){Error(e);}
            Reload();
        };
    }
    void Choose(string dir){
        var test=new Library{Root=dir};test.Check();
        lib.Root=dir;valid=true;folder.Text=dir;ShowMods(null);
    }
    void Error(Exception e){status.Text=e.Message;}
    void ShowMods(Mod focus){
        list.Items.Clear();
        foreach(var m in lib.Mods){
            string state=valid?lib.State(m):"Select game";
            bool present=state=="Enabled"||state=="Disabled";
            var row=new ListViewItem(new[]{m.Title,m.Version,state,present?(lib.Current(m)?"Current":"Different version"):"-"});
            row.Tag=m;list.Items.Add(row);
            if(state=="Enabled")row.ForeColor=Color.LightGreen;
            if(m==focus){row.Selected=true;row.EnsureVisible();}
        }
        Actions();
    }
    void Actions(){
        loader.Enabled=valid&&!lib.Loaded;
        loader.Text=valid&&lib.Loaded?"BepInEx detected":"Install BepInEx";
        var m=Selected;
        details.Text=m==null?"Select a mod to view its controls and installation options.":m.Info;
        string s=valid&&m!=null?lib.State(m):"";
        bool present=s=="Enabled"||s=="Disabled";
        install.Text=present?"Update":"Install";
        toggle.Text=s=="Disabled"?"Enable":"Disable";
        toggle.Enabled=remove.Enabled=present;
        install.Enabled=valid&&lib.Loaded&&(s=="Not installed" || (present&&!lib.Current(m)));
    }
    async void Reload(){
        Enabled=false;status.Text="Checking GitHub...";
        try{
            byte[] data=await Task.Run(()=>Library.Fetch(Library.Base+"catalog.tsv"));
            lib.Parse(Encoding.UTF8.GetString(data));ShowMods(null);
            status.Text=lib.Mods.Count+" mods available   /   Close the game before making changes.";
        }catch(Exception e){Error(e);}
        finally{Enabled=true;}
    }
    async void Change(string action){
        Mod m=Selected;
        if(!valid || (action!="Loader" && m==null))return;
        if(action=="Loader" || action=="Remove" || action=="Update"){
            string prompt=action=="Loader"?"Download and install BepInEx 5.4.23.3 (Windows x64) from GitHub?":
                action+" "+m.Title+"? The current file will be backed up in BrandjuhNL-Backups.";
            if(MessageBox.Show(prompt,Text,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        }
        Enabled=false;status.Text="Working...";
        try{
            Library.Closed();
            string url=action=="Loader"?Library.LoaderUrl:action=="Update"||action=="Install"?Library.Base+"packages/"+m.FileName+"?sha="+m.Sha:null;
            byte[] data=null;
            if(url!=null)data=await Task.Run(()=>Library.Fetch(url));
            Library.Closed();
            if(action=="Loader")lib.InstallLoader(data);else lib.Apply(m,action,data);
            status.Text="Done. Start Deep Shaft normally through Steam.";
        }catch(Exception e){Error(e);}
        finally{Enabled=true;try{ShowMods(m);}catch(Exception e){Error(e);}}
    }
    [STAThread] public static void Main(){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Application.EnableVisualStyles();
        Application.Run(new Manager());
    }
}
}
