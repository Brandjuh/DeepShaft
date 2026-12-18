using System;
using System.IO;
using System.Net;
namespace BrandjuhNL {
class Tests {
    static void Check(bool ok){if(!ok)throw new Exception("Test failure");}
    static void Reject(Action a){try{a();}catch(IOException){return;}throw new Exception("Unexpected success");}
    public static void Main(string[] args){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        string dir=Path.Combine(Path.GetTempPath(),"DS-"+Guid.NewGuid().ToString("N").Substring(0,16));
        var l=new Library{Root=dir};
        try{
            Directory.CreateDirectory(Path.Combine(dir,"DeepShaft_Data/Managed"));
            File.WriteAllText(Path.Combine(dir,"DeepShaft.exe"),"test");
            File.WriteAllText(Path.Combine(dir,"DeepShaft_Data/Managed/DeepShaft.Runtime.dll"),"test");
            byte[] zip=args.Length==0?Library.Fetch(Library.LoaderUrl):File.ReadAllBytes(args[0]);
            Reject(()=>l.InstallLoader(new byte[0]));
            l.InstallLoader(zip); Check(l.Loaded);Reject(()=>l.InstallLoader(zip));
            Reject(()=>l.Parse("../bad"));
            bool live=args.Length>1;
            l.Parse(live?System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"catalog.tsv")):File.ReadAllText("catalog.tsv"));
            string other=Path.Combine(l.Plugins,"Other.dll");File.WriteAllText(other,"unchanged");
            foreach(var m in l.Mods){
                byte[] data=live?Library.Fetch(Library.Base+"packages/"+m.FileName+"?sha="+m.Sha):File.ReadAllBytes("packages/"+m.FileName);
                Reject(()=>l.Apply(m,"Install",new byte[0]));
                l.Apply(m,"Install",data);Check(l.Current(m));
                l.Apply(m,"Disable",null);Check(l.State(m)=="Disabled");
                File.WriteAllText(l.On(m)+".disabled","old");
                l.Apply(m,"Update",data);Check(l.State(m)=="Disabled" && l.Current(m));
                l.Apply(m,"Enable",null);Check(l.State(m)=="Enabled");
                l.Apply(m,"Remove",null);Check(l.State(m)=="Not installed");
            }
            Check(File.ReadAllText(other)=="unchanged");
            Check(Directory.GetFiles(Path.Combine(dir,"BrandjuhNL-Backups")).Length==l.Mods.Count*2);
            Console.WriteLine("Passed loader, validation, backups and complete lifecycle for "+l.Mods.Count+" mods.");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
}
