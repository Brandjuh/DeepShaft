using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle("Deep Shaft Modbeheer")]
namespace BrandjuhNL.Local {
public class Manager:Form {
 const string suffix=".disabled";
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string folder=Path.Combine(root,"BepInEx","plugins");
 static readonly Color accent=Color.FromArgb(255,154,61);
 CheckedListBox list=new CheckedListBox();
 Label status=new Label();
 Button save;
 Button history;
 Label latest;
 Library library=new Library();
 BrandjuhNL.Mod SelectedMod(){
  var row=list.SelectedItem as Mod;
  if(row==null)return null;
  return library.Mods.Find(m=>String.Equals(row.file,Path.Combine(folder,m.FileName)+(row.on?"":suffix),StringComparison.OrdinalIgnoreCase));
 }
 void UpdateHistory(){
  var m=SelectedMod();
  history.Enabled=m!=null && m.History.Count!=0;
  latest.Text=list.SelectedIndex<0?"Select a mod to see its latest change.":history.Enabled?
   "Latest   /   v"+m.Version+"   "+m.History[0].Summary:"No public changelog for this file.";
 }
 async void RefreshHistory(){
  try{
   var updated=await System.Threading.Tasks.Task.Run(()=>{
    var data=new Library();
    data.Parse(System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"catalog.tsv")));
    data.ReadChanges(System.Text.Encoding.UTF8.GetString(Library.Fetch(Library.Base+"changes.tsv")));
    return data;
   });
   if(!IsDisposed){library=updated;UpdateHistory();}
  }catch(Exception){ /* Keep the bundled history available offline. */ }
 }
 class Mod {
  public string file;
  public bool on;
  public override string ToString(){
   string name=file.Substring(folder.Length+1);
   if(!on) name=name.Substring(0,name.Length-suffix.Length);
   switch(name){
    case "BrandjuhNL.TrainDriver.dll":return "NPC-machinist     ·     TrainDriver.dll";
    case "BrandjuhNL.StatusLights.dll":return "Statuslampen     ·     StatusLights.dll";
    case "BrandjuhNL.BeltHeight.dll":return "Bandhoogte     ·     BeltHeight.dll";
    case "BrandjuhNL.BuildGrid.dll":return "Bouwraster     ·     BuildGrid.dll";
    case "BrandjuhNL.ElevatorBelt.dll":return "Elevatoraansluiting     ·     ElevatorBelt.dll";
    case "BrandjuhNL.RoadheaderOperator.dll":return "NPC en crew     ·     RoadheaderOperator.dll";
   }
   return name;
  }
 }
 static bool Running(){return Process.GetProcessesByName("DeepShaft").Length!=0;}
 static IEnumerable<Mod> Read(string path){
  if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)yield break;
  foreach(string file in Directory.GetFiles(path)){
   if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)continue;
   bool on=file.EndsWith(".dll",StringComparison.OrdinalIgnoreCase);
   if(on || file.EndsWith(".dll"+suffix,StringComparison.OrdinalIgnoreCase))
    yield return new Mod{file=file,on=on};
  }
  foreach(string child in Directory.GetDirectories(path))foreach(Mod m in Read(child))yield return m;
 }
 static void Apply(List<Mod> mods,bool[] checks){
  if(Running())throw new IOException("Sluit Deep Shaft voordat je de wijzigingen opslaat.");
  var changes=new List<Tuple<string,string>>();
  for(int i=0;i<mods.Count;i++){
   Mod m=mods[i]; if(m.on==checks[i])continue;
   string target=m.on?m.file+suffix:m.file.Substring(0,m.file.Length-suffix.Length);
   if(!File.Exists(m.file)||File.Exists(target))throw new IOException("Bestandsconflict bij "+m.file+". Vernieuw de lijst.");
   changes.Add(Tuple.Create(m.file,target));
  }
  int done=0;
  try{
   foreach(var change in changes){
    if(Running())throw new IOException("Deep Shaft is gestart.");
    File.Move(change.Item1,change.Item2);done++;
   }
  }catch(Exception e){
   string msg=e.Message;
   for(int i=done-1;i>=0;i--)try{File.Move(changes[i].Item2,changes[i].Item1);}catch(Exception ex){msg+="\nHerstellen mislukt. "+ex.Message;}
   throw new IOException(msg);
  }
 }
 Label Caption(string value,int y,int size,Color color){
  var l=new Label{Text=value,Location=new Point(24,y),Size=new Size(650,36),ForeColor=color,Font=new Font("Segoe UI",size,FontStyle.Bold)};
  Controls.Add(l);return l;
 }
 Button ActionButton(string title,int x,int width,Action action){
  var b=new Button{Text=title,Location=new Point(x,399),Size=new Size(width,42),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(47,59,71),ForeColor=Color.White};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};Controls.Add(b);return b;
 }
 Manager(){
  Text="Deep Shaft  |  BrandjuhNL Modbeheer";
  Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(22,29,37);ForeColor=Color.White;
  ClientSize=new Size(700,536);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  Caption("DEEP SHAFT    /    MODBEHEER",19,17,accent).Width=405;
  var update=ActionButton("Update controleren",438,238,delegate{});
  update.Top=14;
  new Updater(this,update,true,delegate{
   return Enumerable.Range(0,list.Items.Count).Any(i=>list.GetItemChecked(i)!=((Mod)list.Items[i]).on);
  });
  Caption("Vink de mods aan die bij de volgende start geladen moeten worden.",64,10,Color.WhiteSmoke);
  list.SetBounds(24,105,652,230);list.CheckOnClick=false;list.IntegralHeight=false;list.HorizontalScrollbar=true;
  list.BackColor=Color.FromArgb(34,44,55);list.ForeColor=Color.White;list.BorderStyle=BorderStyle.None;list.Font=new Font("Segoe UI",12);
  Controls.Add(list);
  latest=Caption("",346,10,accent);
  latest.Height=48;
  status=Caption("",462,10,accent);
  ActionButton("Alles aan",24,106,delegate{All(true);});ActionButton("Alles uit",141,106,delegate{All(false);});
  ActionButton("Vernieuwen",258,115,delegate{Reload("");RefreshHistory();});
  history=ActionButton("Changelog",384,140,delegate{BrandjuhNL.Manager.ShowHistory(this,SelectedMod());});
  save=ActionButton("Opslaan",535,141,SaveMods);save.BackColor=accent;save.ForeColor=Color.Black;
  var assembly=Assembly.GetExecutingAssembly();
  using(var cat=new StreamReader(assembly.GetManifestResourceStream("catalog.tsv")))
  using(var notes=new StreamReader(assembly.GetManifestResourceStream("changes.tsv"))){
   library.Parse(cat.ReadToEnd());library.ReadChanges(notes.ReadToEnd());
  }
  list.SelectedIndexChanged+=delegate{UpdateHistory();};
  Shown+=delegate{RefreshHistory();};
  UpdateHistory();
  list.ItemCheck+=delegate(object sender,ItemCheckEventArgs e){status.Text="Keuze nog niet opgeslagen.";};
  Reload("");
 }
 void All(bool on){for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,on);}
 void Reload(string prefix){
  list.Items.Clear();save.Enabled=false;
  try{
   foreach(var m in Read(folder).OrderBy(m=>m.file))list.Items.Add(m,m.on);
   save.Enabled=list.Items.Count>0;
   status.Text=prefix+list.CheckedItems.Count+" van "+list.Items.Count+" actief. "+(Running()?"Sluit het spel voor het opslaan.":"");
  }catch(Exception ex){status.Text=ex.Message;}
 }
 void SaveMods(){
  try{
   var mods=list.Items.Cast<Mod>().ToList();
   Apply(mods,Enumerable.Range(0,mods.Count).Select(i=>list.GetItemChecked(i)).ToArray());
   Reload("Opgeslagen. ");
  }catch(Exception ex){MessageBox.Show(ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 [STAThread] public static int Main(string[] args){
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
  Application.EnableVisualStyles();
  if(args.Length==1 && args[0]=="--test"){
   try{
    using(var ui=new Manager()){
     int count=ui.list.Items.Count;
     if(!File.Exists(Path.Combine(root,"fixture.flag"))||count<2)return 2;
     ui.All(false);ui.SaveMods();if(ui.list.CheckedItems.Count!=0)return 3;
     ui.list.SetItemChecked(1,true);ui.SaveMods();if(ui.list.CheckedItems.Count!=1)return 4;
     ui.All(true);ui.SaveMods();if(ui.list.CheckedItems.Count!=count)return 5;
    }
    return 0;
   }catch{return 6;}
  }
  Application.Run(new Manager());return 0;
 }
}
}
