using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;

namespace BrandjuhNL {
sealed class Installed {
    public Mod Mod;
    public string Path,Hash,State,Backup;
    public Version Number;
    public byte[] Bytes;
}
sealed class ModUpdates {
    readonly Library lib;
    readonly Dictionary<string,Version> known=new Dictionary<string,Version>();
    public readonly List<Installed> Pending=new List<Installed>();
    public readonly List<string> Skipped=new List<string>();
    public readonly Dictionary<Mod,string> Labels=new Dictionary<Mod,string>();
    public ModUpdates(Library library,string text){
        lib=library;
        foreach(var line in text.TrimStart('\uFEFF').Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries)){
            var r=line.Split('\t');
            Version v;
            if(r.Length!=3 || !Version.TryParse(r[1],out v) || r[2].Length!=64 || known.ContainsKey(r[0]+":"+r[2]))
                throw new IOException("Invalid mod version history.");
            known.Add(r[0]+":"+r[2],v);
        }
        foreach(var m in lib.Mods){
            Version v;
            if(!known.TryGetValue(m.Id+":"+m.Sha,out v) || v.ToString()!=m.Version)
                throw new IOException("Version history does not match the catalog. Refresh later.");
        }
    }
    public static ModUpdates Load(Library lib){
        return new ModUpdates(lib,Encoding.UTF8.GetString(Library.Fetch(Library.Base+"versions.tsv")));
    }
    static string ReadHash(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked file");
        return Library.Hash(File.ReadAllBytes(path));
    }
    void Skip(Mod m,string why){
        Labels[m]="Skipped";
        Skipped.Add(m.Title+" - "+why);
    }
    public void Scan(){
        Labels.Clear();Pending.Clear();Skipped.Clear();
        lib.Check();
        foreach(var m in lib.Mods){
            string state=lib.State(m);
            if(state=="Not installed")continue;
            if(state=="Conflict"){Skip(m,"multiple copies found");continue;}
            string path=lib.On(m)+(state=="Disabled"?".disabled":"");
            string sha;
            try{sha=ReadHash(path);}
            catch(IOException){Skip(m,"unreadable or linked file");continue;}
            catch(UnauthorizedAccessException){Skip(m,"access denied");continue;}
            if(m.Sha==sha){Labels[m]="Current";continue;}
            Version v;
            if(!known.TryGetValue(m.Id+":"+sha,out v)){Skip(m,"unknown or modified build");continue;}
            if(v>=new Version(m.Version)){Skip(m,"installed version is not older");continue;}
            Labels[m]="Update from "+v;
            Pending.Add(new Installed{Mod=m,Path=path,State=state,Number=v,Hash=sha});
        }
        if(!Directory.Exists(lib.Plugins))return;
        foreach(string file in Library.PluginFiles(lib.Plugins)){
            var name=Path.GetFileName(file);
            if(name.EndsWith(".disabled",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-9);
            if(name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase) && !lib.Mods.Any(m=>String.Equals(m.FileName,name,StringComparison.OrdinalIgnoreCase)))
                Skipped.Add(name+" - outside the catalog");
        }
    }
    public bool CanUpdate(Mod m){return Pending.Any(p=>p.Mod==m);}
    public void Apply(Func<Mod,byte[]> download,Action ensureClosed,Mod only){
        var batch=Pending.Where(p=>only==null || p.Mod==only).ToArray();
        if(batch.Length==0)throw new IOException("No eligible updates. Refresh the list.");
        lib.Check();ensureClosed();
        if(!lib.Loaded)throw new IOException("Install BepInEx first.");
        foreach(var p in batch){
            p.Bytes=download(p.Mod);
            if(p.Bytes==null || Library.Hash(p.Bytes)!=p.Mod.Sha)
                throw new IOException(p.Mod.Title+" failed verification. No files changed.");
        }
        lib.Check();
        string dir=Path.Combine(lib.Root,"BrandjuhNL-Backups");
        Directory.CreateDirectory(dir);
        var done=new Stack<Installed>();
        try{
            foreach(var p in batch){
                ensureClosed();
                if(lib.State(p.Mod)!=p.State || lib.On(p.Mod)+(p.State=="Disabled"?".disabled":"")!=p.Path || ReadHash(p.Path)!=p.Hash)
                    throw new IOException(p.Mod.Title+" changed during the update. Refresh the list.");
                string tmp=Path.Combine(lib.Plugins,Path.GetRandomFileName());
                p.Backup=Path.Combine(dir,Guid.NewGuid().ToString("N").Substring(0,12)+"-"+Path.GetFileName(p.Path)+".bak");
                try{
                    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))f.Write(p.Bytes,0,p.Bytes.Length);
                    File.Replace(tmp,p.Path,p.Backup);done.Push(p);
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }
        }catch(Exception e){
            var errors=new List<string>();
            foreach(var p in done){
                try{
                    if(ReadHash(p.Path)!=p.Mod.Sha)throw new IOException();
                    File.Replace(p.Backup,p.Path,null);
                }catch{errors.Add(p.Backup);}
            }
            if(errors.Count!=0)throw new IOException(e.Message+"\nCheck these backups:\n"+String.Join("\n",errors));
            throw;
        }
    }
    public static void ResetButtons(Button all,Button skipped,bool classic){
        all.Enabled=skipped.Enabled=false;
        all.Text=classic?"Alles bijwerken":"Update all";
        skipped.Text=classic?"Overgeslagen":"Skipped";
    }
    public void Buttons(Button all,Button skipped,bool classic){
        ResetButtons(all,skipped,classic);
        all.Text+=" ("+Pending.Count+")";
        skipped.Text+=" ("+Skipped.Count+")";
        skipped.Enabled=Skipped.Count>0;
        all.Enabled=Pending.Count>0 && lib.Loaded;
        all.BackColor=all.Enabled?Color.FromArgb(255,172,78):Color.FromArgb(53,66,79);
        all.ForeColor=all.Enabled?Color.Black:Color.WhiteSmoke;
    }
    public void Report(Form owner){
        MessageBox.Show(owner,String.Join("\n",Skipped),"Skipped mods",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
    public async Task<string> Run(Form owner,Label status,bool classic,Mod only=null){
        int count=only==null?Pending.Count:1;
        owner.Enabled=false;
        FormClosingEventHandler guard=delegate(object s,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
        owner.FormClosing+=guard;
        status.Text=classic?"Downloads controleren...":"Downloading and verifying updates...";
        try{
            await Task.Run(()=>Apply(m=>UpdatePackage.Download(Library.Base+"packages/"+m.FileName+"?sha="+m.Sha,16777216),Library.Closed,only));
            return classic?"Bijgewerkt: "+count+".":"Updated "+count+(count==1?" mod.":" mods.");
        }catch(Exception e){
            MessageBox.Show(owner,e.Message,owner.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return classic?"Bijwerken afgebroken.":"Update stopped.";
        }finally{owner.FormClosing-=guard;owner.Enabled=true;}
    }
}
}
