using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Net;
using System.Reflection;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BrandjuhNL {
internal sealed class UpdatePackage {
    const string Releases="https://github.com/Brandjuh/DeepShaft/releases/";
    public const string Manifest=Releases+"latest/download/manager-update.txt";
    public string Tag,Hash,Archive,Executable;
    public Version Target;
    public string Url {get{return Releases+"download/"+Tag+"/"+Archive;}}
    public static UpdatePackage Parse(string text,bool classic){
        var rows=text.TrimStart('\uFEFF').Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        Version v;
        if(rows.Length!=3 || !Regex.IsMatch(rows[0],@"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$")
           || !Version.TryParse(rows[0].Substring(1)+".0",out v)
           || !Regex.IsMatch(rows[1],"^[0-9A-F]{64}$") || !Regex.IsMatch(rows[2],"^[0-9A-F]{64}$"))
            throw new InvalidDataException("Invalid manager release information.");
        return new UpdatePackage {
            Target=v,Tag=rows[0],Hash=rows[classic?2:1],
            Archive=classic?"DeepShaft-Classic.zip":"DeepShaft-Mod-Manager.zip",
            Executable=classic?"BrandjuhNL.ModLoader.exe":"DeepShaftManager.exe"
        };
    }
    public static byte[] Download(string url,int max){
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.UserAgent="BrandjuhNL-DeepShaftManager";req.Timeout=15000;req.ReadWriteTimeout=15000;
        req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        using(var response=req.GetResponse())
        using(var stream=response.GetResponseStream())
        using(var data=new MemoryStream()){
            if(response.ResponseUri.Scheme!="https")throw new IOException("HTTPS required.");
            byte[] buf=new byte[8192];
            int n;
            while((n=stream.Read(buf,0,buf.Length))>0){
                if(data.Length+n>max)throw new IOException("Unexpected download size.");
                data.Write(buf,0,n);
            }
            return data.ToArray();
        }
    }
    public byte[] Validate(byte[] data){
        if(Library.Hash(data)!=Hash)throw new InvalidDataException("Update checksum mismatch.");
        using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
            var e=zip.GetEntry(Executable);
            if(e==null || e.Length<1 || e.Length>8388608)throw new InvalidDataException("Missing or invalid manager executable.");
            using(var src=e.Open())
            using(var dest=new MemoryStream()){src.CopyTo(dest);return dest.ToArray();}
        }
    }
    public void Install(byte[] data,string path,Action<string> launch){
        var exe=Validate(data);
        string tmp=Path.Combine(Path.GetDirectoryName(path),Path.GetRandomFileName());
        string backup=path+"."+Guid.NewGuid().ToString("N").Substring(0,12)+".previous";
        try{
            using(var dst=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))dst.Write(exe,0,exe.Length);
            var identity=AssemblyName.GetAssemblyName(tmp);
            if(identity.Version!=Target || identity.Name!=Path.GetFileNameWithoutExtension(Executable))
                throw new InvalidDataException("Manager version or edition does not match the release.");
            // Windows permits a running image to be renamed on the same volume.
            File.Move(path,backup);
            bool placed=false;
            try{
                File.Move(tmp,path);placed=true;
                launch(path);
            }catch{
                if(placed)File.Move(path,tmp);
                File.Move(backup,path);
                throw;
            }
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}

internal sealed class Updater {
    readonly Form owner;
    readonly Button button;
    readonly bool classic;
    readonly Func<bool> pending;
    readonly Version current=Assembly.GetExecutingAssembly().GetName().Version;
    UpdatePackage available;
    bool busy;
    public Updater(Form form,Button control,bool local,Func<bool> unsaved){
        owner=form;button=control;classic=local;pending=unsaved;
        owner.Text+="   /   v"+current.ToString(3);
        button.Text=classic?"Update controleren":"Check manager";
        owner.Shown+=delegate{Check(false);};
        owner.FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(busy && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;
        };
        button.Click+=delegate{if(available==null)Check(true);else Install();};
    }
    async void Check(bool manual){
        button.Enabled=false;
        button.Text=classic?"Controleren...":"Checking...";
        try{
            var pkg=await Task.Run(()=>UpdatePackage.Parse(Encoding.ASCII.GetString(
                UpdatePackage.Download(UpdatePackage.Manifest,512)),classic));
            if(owner.IsDisposed)return;
            if(pkg.Target>current){
                available=pkg;
                button.BackColor=Color.FromArgb(255,172,78);button.ForeColor=Color.Black;
                button.Text=classic?"Herstart met "+pkg.Tag:"Update & restart  "+pkg.Tag;
                button.UseMnemonic=false;
            }else button.Text=classic?"Versie is actueel":"Manager up to date";
        }catch(Exception e){
            if(owner.IsDisposed)return;
            button.Text=classic?"Opnieuw controleren":"Retry update check";
            if(manual)MessageBox.Show(owner,e.Message,owner.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }finally{if(!owner.IsDisposed)button.Enabled=true;}
    }
    async void Install(){
        if(busy || available==null)return;
        if(pending!=null && pending()){
            MessageBox.Show(owner,"Sla eerst je modkeuze op of klik op Vernieuwen om deze te verwerpen.",owner.Text);
            return;
        }
        busy=true;
        string label=button.Text;
        button.Text=classic?"Bijwerken...":"Updating...";
        owner.Enabled=false;
        try{
            var bytes=await Task.Run(()=>UpdatePackage.Download(available.Url,16777216));
            if(owner.IsDisposed)return;
            available.Install(bytes,Application.ExecutablePath,Restart);
            busy=false;owner.Close();
        }catch(Exception e){
            busy=false;
            if(!owner.IsDisposed){
                owner.Enabled=true;button.Text=label;
                MessageBox.Show(owner,(classic?"Bijwerken mislukt. ":"Update failed. ")+e.Message,
                    owner.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
    }
    static void Restart(string path){
        using(var child=Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)})){
            if(child==null || child.WaitForExit(900))throw new IOException("Could not start the new manager.");
        }
    }
}
}
