using System;
using System.IO;
using System.Net;
using System.Diagnostics;
using System.Reflection;
namespace BrandjuhNL {
class Tests {
    static void CheckRetired(Library installed){
        var l=new Library{Root=installed.Root};
        var bytes=new byte[]{3,7,5};
        var sha=Library.Hash(bytes);
        string current="Live\t1.0.0\tActive\tDetails\t"+sha;
        string changes="Live\t1.0.0\t2026-01-01\tActive";
        string history="Live\t1.0.0\t"+sha+"\nGone\t1.0.0\t"+sha+"\nEditedGone\t1.0.0\t"+sha;
        l.Parse(current);
        var scan=new ModUpdates(l,history);
        var sub=Directory.CreateDirectory(Path.Combine(l.Plugins,"retired")).FullName;
        var active=Path.Combine(sub,"BrandjuhNL.Gone.dll");
        var disabled=active+".disabled";
        var edited=Path.Combine(sub,"BrandjuhNL.EditedGone.dll");
        var unrelated=Path.Combine(sub,"BrandjuhNL.Unpublished.dll");
        foreach(var f in new[]{active,disabled,unrelated})File.WriteAllBytes(f,bytes);
        File.WriteAllText(edited,"local");
        scan.Scan();Check(scan.Retired.Count==0);
        Reject(()=>l.ReadChanges(changes+"\nGone\t1.0.0\t2026-01-01\tMissing"));
        scan.Scan();Check(scan.Retired.Count==0);
        l.ReadChanges(changes);
        scan.Scan();Check(scan.Retired.Count==3);
        var a=scan.Retired.Find(x=>x.Path==active);
        var b=scan.Retired.Find(x=>x.Path==disabled);
        var c=scan.Retired.Find(x=>x.Path==edited);
        Check(a.Number!=null && b.State=="Disabled" && c.Number==null);
        Reject(()=>scan.RemoveRetired(a,false,()=>{throw new IOException("Game open");}));
        Reject(()=>scan.RemoveRetired(c,false,()=>{}));
        Check(File.Exists(active)&&File.Exists(edited));
        File.WriteAllText(active,"changed");
        Reject(()=>scan.RemoveRetired(a,true,()=>{}));
        scan.RemoveRetired(b,false,()=>{});
        Check(!File.Exists(disabled)&&Library.Hash(File.ReadAllBytes(b.Backup))==sha);
        scan.RemoveRetired(c,true,()=>{});
        Check(!File.Exists(edited)&&File.ReadAllText(c.Backup)=="local");
        scan.Scan();Check(scan.Retired.Count==1&&File.Exists(active)&&File.Exists(unrelated));
        l.Parse(current+"\nGone\t1.0.0\tBack\tRestored\t"+sha);
        l.ReadChanges(changes+"\nGone\t1.0.0\t2026-01-01\tBack");
        Reject(()=>scan.RemoveRetired(scan.Retired[0],true,()=>{}));
        scan.Scan();Check(scan.Retired.Count==0);
        Console.WriteLine("Passed retired mod detection, keep, disabled files, confirmations, revalidation and backups.");
    }
    static void CheckBatch(Library l,bool live){
        var history=live?System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"versions.tsv")):File.ReadAllText("versions.tsv");
        var catalog=new ModUpdates(l,history);
        foreach(var m in l.Mods)foreach(var entry in m.History)
            Check(history.Contains(m.Id+"\t"+entry.Number+"\t"));
        var fixture=new Library{Root=l.Root};
        byte[] old={12,34},fresh={56,78};
        string records="";
        foreach(string id in new[]{"Enabled","Disabled","Edited","Absent","Current","Newer","Conflict"}){
            var m=new Mod{Id=id,Title=id,Version="1.10.0",Sha=Library.Hash(fresh)};
            fixture.Mods.Add(m);
            records+=id+"\t1.10.0\t"+m.Sha+"\n"+id+"\t"+(id=="Newer"?"2.0.0":"1.9.0")+"\t"+Library.Hash(old)+"\n";
            if(id=="Absent")continue;
            if(id=="Conflict")File.WriteAllBytes(fixture.On(m)+".disabled",old);
            File.WriteAllBytes(fixture.On(m)+(id=="Disabled"?".disabled":""),id=="Edited"?new byte[]{7}:id=="Current"?fresh:old);
        }
        var batch=new ModUpdates(fixture,records);
        string sub=Directory.CreateDirectory(Path.Combine(l.Plugins,"nested")).FullName;
        var off=fixture.Mods[1];
        var nested=Path.Combine(sub,off.FileName+".disabled");
        File.Move(fixture.On(off)+".disabled",nested);
        batch.Scan();Check(batch.Pending.Count==2 && batch.Skipped.Count==4);
        var first=fixture.Mods[0];var second=fixture.Mods[1];
        Reject(()=>batch.Apply(m=>m==first?fresh:old,()=>{},null));
        Check(!fixture.Current(first) && !fixture.Current(second));
        int calls=0;
        Reject(()=>batch.Apply(m=>fresh,()=>{if(++calls==3)throw new IOException("Game opened");},null));
        Check(calls==3 && !fixture.Current(first) && !fixture.Current(second));
        File.WriteAllText(fixture.On(first),"modified");
        Reject(()=>batch.Apply(m=>fresh,()=>{},null));
        Check(File.ReadAllText(fixture.On(first))=="modified");
        File.WriteAllBytes(fixture.On(first),old);
        batch.Apply(m=>fresh,()=>{},null);
        batch.Scan();
        Check(batch.Pending.Count==0 && batch.Skipped.Count==4);
        Check(fixture.Current(first) && fixture.Current(second));
        Check(fixture.State(first)=="Enabled" && fixture.State(second)=="Disabled");
        Check(File.Exists(nested));
        Check(File.ReadAllBytes(fixture.On(fixture.Mods[2]))[0]==7);
        Check(fixture.State(fixture.Mods[3])=="Not installed");
        Check(!fixture.Current(fixture.Mods[5]) && fixture.State(fixture.Mods[6])=="Conflict");
        Check(Directory.GetFiles(Path.Combine(l.Root,"BrandjuhNL-Backups")).Length==l.Mods.Count*2+2);
        var offPlan=fixture.PlanSwitch(false);
        Check(offPlan.Moves.Count==4 && offPlan.Skipped.Count==1);
        Reject(()=>fixture.SwitchAll(false,offPlan,()=>{throw new IOException("Running");},File.Move));
        int moved=0;
        Reject(()=>fixture.SwitchAll(false,offPlan,()=>{},(src,dst)=>{
            if(++moved==3)throw new IOException("Simulated lock");
            File.Move(src,dst);
        }));
        Check(moved==3);
        foreach(var file in offPlan.Moves.Keys)Check(File.Exists(file));
        fixture.SwitchAll(false,offPlan,()=>{},File.Move);
        Check(fixture.PlanSwitch(false).Moves.Count==0);
        var onPlan=fixture.PlanSwitch(true);
        Check(onPlan.Moves.Count==5 && onPlan.Different.Count==2 && onPlan.Moves.ContainsKey(nested));
        File.WriteAllBytes(nested,old);
        Reject(()=>fixture.SwitchAll(true,onPlan,()=>{},File.Move));
        File.WriteAllBytes(nested,fresh);
        fixture.SwitchAll(true,onPlan,()=>{},File.Move);
        Check(fixture.PlanSwitch(true).Moves.Count==0);
        Check(fixture.State(fixture.Mods[3])=="Not installed" && fixture.State(fixture.Mods[6])=="Conflict");
        Check(File.Exists(Path.Combine(sub,second.FileName)) && File.Exists(Path.Combine(l.Plugins,"Other.dll")));
        Console.WriteLine("Passed bulk switches, conflicts, nested mods, file changes and rollback.");
        Console.WriteLine("Passed update batch, disabled state, skips, file changes and rollback.");
    }
    static void Check(bool ok,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){if(!ok)throw new Exception("Test failure on line "+line);}
    static void Reject(Action a){try{a();}catch(IOException){return;}throw new Exception("Unexpected success");}
    static void Invalid(Action a){try{a();}catch(InvalidDataException){return;}throw new Exception("Accepted invalid update");}
    static void TestUpdate(string dir){
        string manifest=File.ReadAllText("manager-update.txt");
        var pkg=UpdatePackage.Parse(manifest);
        var zip=File.ReadAllBytes(pkg.Archive);
        var data=File.ReadAllBytes(pkg.Executable);
        Check(pkg.Target==Assembly.GetExecutingAssembly().GetName().Version);
        Check(Library.Hash(pkg.Validate(zip))==Library.Hash(data));
        Invalid(()=>pkg.Validate(new byte[1]));
        Invalid(()=>UpdatePackage.Parse(manifest.TrimEnd()+"\nextra"));
        Invalid(()=>UpdatePackage.Parse(manifest.Replace(pkg.Tag,"v1.2.0-beta")));
        string path=Path.Combine(dir,pkg.Executable);
        File.WriteAllText(path,"previous");
        pkg.Target=new Version(0,0,0,0);
        Invalid(()=>pkg.Install(zip,path,x=>{}));
        pkg.Target=Assembly.GetExecutingAssembly().GetName().Version;
        Reject(()=>pkg.Install(zip,path,x=>{throw new IOException("Startup failed");}));
        Check(File.ReadAllText(path)=="previous");
        File.Copy(Assembly.GetExecutingAssembly().Location,path,true);
        using(var p=Process.Start(new ProcessStartInfo(path,"--swap-public"){UseShellExecute=false})){
            Check(p.WaitForExit(20000) && p.ExitCode==0);
        }
        Check(Library.Hash(File.ReadAllBytes(path))==Library.Hash(data));
        Console.WriteLine("Passed running upgrade and rollback for "+pkg.Executable);
    }
    public static void Main(string[] args){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        if(args.Length==1 && args[0]=="--swap-public"){
            var pkg=UpdatePackage.Parse(File.ReadAllText("manager-update.txt"));
            string path=Assembly.GetExecutingAssembly().Location;
            Check(Path.GetFileName(path)==pkg.Executable);
            pkg.Install(File.ReadAllBytes(pkg.Archive),path,x=>Check(AssemblyName.GetAssemblyName(x).Version==pkg.Target));
            return;
        }
        string dir=Path.Combine(Path.GetTempPath(),"DS-"+Guid.NewGuid().ToString("N").Substring(0,16));
        var l=new Library{Root=dir};
        try{
            Directory.CreateDirectory(Path.Combine(dir,"DeepShaft_Data/Managed"));
            TestUpdate(dir);
            File.WriteAllText(Path.Combine(dir,"DeepShaft.exe"),"test");
            File.WriteAllText(Path.Combine(dir,"DeepShaft_Data/Managed/DeepShaft.Runtime.dll"),"test");
            byte[] zip=args.Length==0?Library.Fetch(Library.LoaderUrl):File.ReadAllBytes(args[0]);
            Reject(()=>l.InstallLoader(new byte[0]));
            l.InstallLoader(zip); Check(l.Loaded);Reject(()=>l.InstallLoader(zip));
            Reject(()=>l.Parse("../bad"));
            bool live=args.Length>1;
            if(live){
                string text=System.Text.Encoding.ASCII.GetString(UpdatePackage.Download(UpdatePackage.Manifest,512));
                {
                    var pkg=UpdatePackage.Parse(text);
                    Check(pkg.Target==Assembly.GetExecutingAssembly().GetName().Version);
                    var downloaded=pkg.Validate(UpdatePackage.Download(pkg.Url,16777216));
                    var target=Path.Combine(dir,pkg.Executable);
                    File.WriteAllBytes(target,downloaded);
                    Check(AssemblyName.GetAssemblyName(target).Version==pkg.Target);
                    Console.WriteLine("Verified live release "+pkg.Tag+" "+pkg.Executable);
                }
            }
            l.Parse(live?System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"catalog.tsv")):File.ReadAllText("catalog.tsv"));
            string notes=live?System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"changes.tsv")):File.ReadAllText("changes.tsv");
            Reject(()=>l.ReadChanges(""));
            Reject(()=>l.ReadChanges("bad row"));
            Reject(()=>l.ReadChanges(notes+"\n"+notes));
            l.ReadChanges(notes);
            int count=0;
            foreach(var mod in l.Mods){
                Check(mod.History[0].Number==mod.Version);
                count+=mod.History.Count;
            }
            var sample=new Library();
            sample.Mods.Add(new Mod{Id="Example",Version="1.10.0"});
            Reject(()=>sample.ReadChanges("Example\t1.9.0\t2026-01-01\tOlder"));
            sample.ReadChanges("Example\t1.9.0\t2026-01-01\tOlder\nExample\t1.10.0\t2026-01-01\tNewer");
            Check(sample.Mods[0].History[0].Summary=="Newer");
            Console.WriteLine("Validated "+count+" changelog entries and newest-first ordering.");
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
            CheckBatch(l,live);
            CheckRetired(l);
            Console.WriteLine("Passed loader, validation, backups and complete lifecycle for "+l.Mods.Count+" mods.");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
}
