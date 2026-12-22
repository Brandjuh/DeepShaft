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
[assembly:System.Reflection.AssemblyVersion("1.5.0.0")]
namespace BrandjuhNL {
class ReleaseNote {
    public string Number,Date,Summary;
}
class Mod {
    public string Id,Version,Title,Info,Sha;
    public List<ReleaseNote> History=new List<ReleaseNote>();
    public string FileName { get {return "BrandjuhNL."+Id+".dll";} }
}
class Library {
    public const string Base="https://raw.githubusercontent.com/Brandjuh/DeepShaft/main/";
    public const string LoaderUrl="https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.3/BepInEx_win_x64_5.4.23.3.zip";
    const string LoaderHash="41A089E5B1B1F0713B331346BAF6677B1184C69EABEBF51101097954E854C749";
    public string Root;
    public bool VerifiedChanges {get;private set;}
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
        VerifiedChanges=false;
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
    public void ReadChanges(string text){
        VerifiedChanges=false;
        var records=Mods.ToDictionary(m=>m.Id,m=>new List<ReleaseNote>());
        foreach(string line in text.TrimStart('\uFEFF').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
            var r=line.Split('\t');
            Version number;
            DateTime date;
            if(r.Length!=4 || !records.ContainsKey(r[0]) || !Version.TryParse(r[1],out number)
                || !DateTime.TryParseExact(r[2],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,out date) || String.IsNullOrWhiteSpace(r[3]))
                throw new IOException("Invalid changelog entry.");
            var entries=records[r[0]];
            if(entries.Any(n=>new Version(n.Number).Equals(number)))throw new IOException("Duplicate changelog version.");
            entries.Add(new ReleaseNote{Number=r[1],Date=r[2],Summary=r[3]});
        }
        foreach(var m in Mods){
            var notes=records[m.Id];
            notes.Sort((a,b)=>new Version(b.Number).CompareTo(new Version(a.Number)));
            if(notes.Count==0 || notes[0].Number!=m.Version)throw new IOException("Changelog out of date for "+m.Title);
        }
        foreach(var m in Mods)m.History=records[m.Id];
        VerifiedChanges=true;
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
    public static IEnumerable<string> PluginFiles(string folder){
        if(!Directory.Exists(folder) || (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)yield break;
        foreach(string file in Directory.GetFiles(folder)){
            if(file.EndsWith(".dll",StringComparison.OrdinalIgnoreCase) || file.EndsWith(".dll.disabled",StringComparison.OrdinalIgnoreCase))yield return file;
        }
        foreach(var child in Directory.GetDirectories(folder))
            foreach(var file in PluginFiles(child))yield return file;
    }
    IEnumerable<string> Copies(Mod m){
        return PluginFiles(Plugins).Where(p=>String.Equals(Path.GetFileName(p),m.FileName,StringComparison.OrdinalIgnoreCase)
            || String.Equals(Path.GetFileName(p),m.FileName+".disabled",StringComparison.OrdinalIgnoreCase));
    }
    public string On(Mod m){
        var existing=Copies(m).FirstOrDefault();
        return Path.Combine(existing==null?Plugins:Path.GetDirectoryName(existing),m.FileName);
    }
    public string State(Mod m){
        var files=Copies(m).Take(2).ToArray();
        if(files.Length>1)return "Conflict";
        if(files.Length==0)return "Not installed";
        return files[0].EndsWith(".disabled",StringComparison.OrdinalIgnoreCase)?"Disabled":"Enabled";
    }
    public sealed class SwitchPlan {
        public readonly Dictionary<string,string> Moves=new Dictionary<string,string>();
        public readonly List<string> Skipped=new List<string>();
        public readonly List<string> Different=new List<string>();
        internal readonly Dictionary<string,string> Hashes=new Dictionary<string,string>();
    }
    public SwitchPlan PlanSwitch(bool enable){
        Check();
        if(enable&&!Loaded)throw new IOException("Install BepInEx before enabling mods.");
        var plan=new SwitchPlan();
        foreach(var m in Mods){
            var files=Copies(m).Take(2).ToArray();
            if(files.Length==0)continue;
            var file=files[0];
            if(files.Length!=1 || (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0){
                plan.Skipped.Add(m.Title);continue;
            }
            if(file.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase)!=enable)continue;
            var target=enable?file.Substring(0,file.Length-9):file+".disabled";
            var hash=Hash(File.ReadAllBytes(file));
            if(enable && hash!=m.Sha)plan.Different.Add(m.Title);
            plan.Moves.Add(file,target);
            plan.Hashes.Add(file,hash);
        }
        return plan;
    }
    public void SwitchAll(bool enable,SwitchPlan expected,Action checkClosed,Action<string,string> rename){
        checkClosed();
        var plan=PlanSwitch(enable);
        if(plan.Moves.Count!=expected.Moves.Count || plan.Moves.Any(p=>
            !expected.Moves.ContainsKey(p.Key)||expected.Moves[p.Key]!=p.Value||
            expected.Hashes[p.Key]!=plan.Hashes[p.Key]||Directory.Exists(p.Value)||File.Exists(p.Value)))
            throw new IOException("Files changed. Refresh and retry.");
        var done=new Stack<KeyValuePair<string,string>>();
        try{
            foreach(var pair in plan.Moves){
                rename(pair.Key,pair.Value);
                done.Push(pair);
            }
        }catch(Exception e){
            var failed=new List<string>();
            foreach(var pair in done){
                try{File.Move(pair.Value,pair.Key);}
                catch(Exception){failed.Add(pair.Value);}
            }
            if(failed.Count>0)throw new IOException("Could not restore: "+String.Join(", ",failed),e);
            throw;
        }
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
    Button install,toggle,remove,loader,history;
    Button updateAll,skipped,enableAll,disableAll;
    ModUpdates updates;
    Label latest=new Label();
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
                try{Choose(Path.GetDirectoryName(d.FileName));Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,lib.Root);ReviewRemoved();}
                catch(Exception e){Error(e);}
            }
        });
        loader=ButtonAt("Install BepInEx",244,97,205,delegate{Change("Loader");});
        updateAll=ButtonAt("Update all",461,97,144,delegate{UpdateMods(null);});
        skipped=ButtonAt("Skipped",498,558,149,delegate{if(updates!=null)updates.Report(this);});
        ModUpdates.ResetButtons(updateAll,skipped);
        var update=ButtonAt("Check manager",615,97,212,delegate{});
        new Updater(this,update);
        enableAll=ButtonAt("Enable all",24,145,151,delegate{Bulk(true);});
        disableAll=ButtonAt("Disable all",185,145,151,delegate{Bulk(false);});
        Put(new Label(),350,151,475,28,"Applies to installed catalog mods only.").ForeColor=Color.Silver;
        Put(list,24,193,803,285,"");
        list.View=View.Details;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;
        list.BackColor=Color.FromArgb(30,40,52);list.ForeColor=ForeColor;list.BorderStyle=BorderStyle.None;
        list.Columns.Add("MOD",265);list.Columns.Add("VERSION",120);list.Columns.Add("STATE",160);list.Columns.Add("PACKAGE",225);
        list.SmallImageList=new ImageList{ImageSize=new Size(1,25)};
        list.SelectedIndexChanged+=delegate{Actions();};
        Put(details,24,483,803,42,"");
        Put(latest,24,529,803,24,"").ForeColor=orange;
        latest.AutoEllipsis=true;
        latest.UseMnemonic=false;
        history=ButtonAt("Changelog",659,558,168,delegate{ShowHistory(this,Selected);});
        install=ButtonAt("Install",24,558,146,delegate{if(install.Text=="Update")UpdateMods(Selected);else Change("Install");});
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
        ModUpdates.ResetButtons(updateAll,skipped);
        if(valid && updates!=null){
            updates.Scan();
            updates.Buttons(updateAll,skipped);
        }
        list.Items.Clear();
        foreach(var m in lib.Mods){
            string state=valid?lib.State(m):"Select game";
            bool present=state=="Enabled"||state=="Disabled";
            string package;
            if(updates==null || !updates.Labels.TryGetValue(m,out package))package=present?"Not checked":"-";
            var row=new ListViewItem(new[]{m.Title,m.Version,state,package});
            row.Tag=m;list.Items.Add(row);
            if(state=="Enabled")row.ForeColor=Color.LightGreen;
            if(updates!=null && updates.CanUpdate(m))row.ForeColor=orange;
            if(m==focus){row.Selected=true;row.EnsureVisible();}
        }
        Actions();
    }
    void Actions(){
        enableAll.Enabled=valid && lib.Loaded && list.Items.Cast<ListViewItem>().Any(i=>i.SubItems[2].Text=="Disabled");
        disableAll.Enabled=valid && list.Items.Cast<ListViewItem>().Any(i=>i.SubItems[2].Text=="Enabled");
        loader.Enabled=valid&&!lib.Loaded;
        loader.Text=valid&&lib.Loaded?"BepInEx detected":"Install BepInEx";
        var m=Selected;
        details.Text=m==null?"Select a mod to see its controls, recent changes and installation options.":m.Info;
        history.Enabled=m!=null && m.History.Count>0;
        latest.Text=m==null?"":history.Enabled?"Latest   /   v"+m.Version+"   "+m.History[0].Summary:"Changelog unavailable. Try Refresh.";
        string s=valid&&m!=null?lib.State(m):"";
        bool present=s=="Enabled"||s=="Disabled";
        install.Text=present?"Update":"Install";
        toggle.Text=s=="Disabled"?"Enable":"Disable";
        toggle.Enabled=remove.Enabled=present;
        install.Enabled=valid&&lib.Loaded&&(s=="Not installed" || (present&&updates!=null&&updates.CanUpdate(m)));
    }
    async void UpdateMods(Mod only){
        if(updates==null)return;
        var focus=Selected;
        status.Text=await updates.Run(this,status,only);
        try{ShowMods(focus);}catch(Exception e){Error(e);}
    }
    internal static void ShowHistory(Form owner,Mod m){
        if(m==null || m.History.Count==0)return;
        using(var dialog=new Form())
        using(var heading=new Font("Segoe UI",15,FontStyle.Bold))
        using(var version=new Font("Segoe UI",11,FontStyle.Bold))
        using(var body=new Font("Segoe UI",10)){
            dialog.Text=m.Title+"  /  Changelog";
            dialog.StartPosition=FormStartPosition.CenterParent;
            dialog.BackColor=owner.BackColor;dialog.ForeColor=owner.ForeColor;
            dialog.Font=body;dialog.AutoScaleMode=AutoScaleMode.Dpi;
            dialog.ClientSize=new Size(650,425);dialog.MinimumSize=new Size(500,340);
            dialog.Padding=new Padding(22);
            var title=new Label{Text=m.Title,UseMnemonic=false,Font=heading,Dock=DockStyle.Top,Height=46};
            var close=new Button{Text="Close",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,
                Dock=DockStyle.Right,Width=110,BackColor=Color.FromArgb(53,66,79)};
            var footer=new Panel{Dock=DockStyle.Bottom,Height=50,Padding=new Padding(0,14,0,0)};
            footer.Controls.Add(close);dialog.CancelButton=close;
            var log=new RichTextBox{ReadOnly=true,DetectUrls=false,BorderStyle=BorderStyle.None,
                BackColor=owner.BackColor,ForeColor=owner.ForeColor,Dock=DockStyle.Fill,ScrollBars=RichTextBoxScrollBars.Vertical};
            dialog.Controls.Add(log);dialog.Controls.Add(footer);dialog.Controls.Add(title);
            foreach(var entry in m.History){
                log.SelectionFont=version;log.SelectionColor=Color.FromArgb(255,172,78);
                log.AppendText("v"+entry.Number+"     /     "+entry.Date+(entry==m.History[0]?"     LATEST":"")+"\n");
                log.SelectionFont=body;log.SelectionColor=owner.ForeColor;
                log.AppendText(entry.Summary+"\n\n");
            }
            log.Select(0,0);log.ScrollToCaret();
            dialog.ShowDialog(owner);
        }
    }
    void Bulk(bool enable){
        var focus=Selected;
        try{
            Library.Closed();
            var plan=lib.PlanSwitch(enable);
            var verb=enable?"Enable":"Disable";
            string skippedInfo=plan.Skipped.Count==0?"":"\n\nSkipped duplicate or linked files: "+String.Join(", ",plan.Skipped);
            if(plan.Moves.Count==0){
                MessageBox.Show(this,"No eligible changes."+skippedInfo,Text);
                return;
            }
            string prompt=verb+" "+plan.Moves.Count+" installed catalog mod(s)? Other files will stay unchanged."+skippedInfo;
            if(plan.Different.Count>0)prompt+="\n\nThese files differ from the current release. Only enable them if you trust them: "+String.Join(", ",plan.Different);
            if(MessageBox.Show(this,prompt,verb+" all",MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            lib.SwitchAll(enable,plan,Library.Closed,File.Move);
            status.Text=(enable?"Enabled ":"Disabled ")+plan.Moves.Count+" mod(s). Skipped conflicts: "+plan.Skipped.Count+".";
        }catch(Exception e){Error(e);}
        finally{try{ShowMods(focus);}catch(Exception e){Error(e);}}
    }
    void ReviewRemoved(){
        if(valid && updates!=null && updates.ReviewRetired(this)>0){
            ShowMods(Selected);
            status.Text="Removed files are in BrandjuhNL-Backups.";
        }
    }
    async void Reload(){
        var selected=Selected;
        Enabled=false;status.Text="Checking GitHub...";
        updates=null;
        ModUpdates.ResetButtons(updateAll,skipped);
        try{
            byte[] data=await Task.Run(()=>Library.Fetch(Library.Base+"catalog.tsv"));
            lib.Parse(Encoding.UTF8.GetString(data));
            try{updates=await Task.Run(()=>ModUpdates.Load(lib));}catch(Exception){updates=null;}
            try{
                var notes=await Task.Run(()=>Library.Fetch(Library.Base+"changes.tsv"));
                lib.ReadChanges(Encoding.UTF8.GetString(notes));
                status.Text=lib.Mods.Count+" mods available   /   Close the game before making changes.";
            }catch(Exception){
                status.Text="Changelogs unavailable. You can still manage mods. Try Refresh later.";
            }
            ShowMods(selected==null?null:lib.Mods.Find(m=>m.Id==selected.Id));
            if(updates==null)status.Text="Could not check installed versions. Try Refresh later.";
            else {Enabled=true;ReviewRemoved();}
        }catch(Exception e){Error(e);Actions();}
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
