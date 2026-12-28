using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Reflection;
using System.Text;

[assembly: AssemblyTitle("SaveMeMTGA")]
[assembly: AssemblyProduct("SaveMeMTGA")]
[assembly: AssemblyVersion("5.3.0.0")]
class Library:Form {
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ArenaLibrary");
 static string file=Path.Combine(dir,"Owned.json");
 static Stream resource(string key)=>Assembly.GetExecutingAssembly().GetManifestResourceStream(key);
 static JavaScriptSerializer Json()=>new JavaScriptSerializer{MaxJsonLength=30000000};
 static Dictionary<string,string[]> cards;
 Dictionary<string,int> owned=new Dictionary<string,int>();
 List<string> view=new List<string>();
 TextBox search=new TextBox{Width=265};
 ComboBox qty=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=125};
 ComboBox rarity=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
 CheckBox pin=new CheckBox{Text="Always on top",AutoSize=true};
 Label status=new Label{Dock=DockStyle.Bottom,Height=38,TextAlign=ContentAlignment.MiddleLeft};
 Label total=new Label{Dock=DockStyle.Top,Height=40,TextAlign=ContentAlignment.MiddleLeft};
 TextBox info=new TextBox{Dock=DockStyle.Bottom,Height=84,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None};
 DataGridView grid=new DataGridView();
 Button sync=new Button();
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=60000};
 int sort=0; bool desc=false,busy=false;
 string saved="";
 static Color bg=Color.FromArgb(20,29,41),panel=Color.FromArgb(31,44,60),mint=Color.FromArgb(112,229,192);
 Button action(string name,Action fn){
 var b=new Button{Text=name,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=mint};
 b.Click+=(s,e)=>fn();return b;
 }
 static string[] meta(string id)=>cards.ContainsKey(id)?cards[id]:new[]{"Unknown #"+id,"","","","","",""};
 class Wall:Panel {public Wall(){DoubleBuffered=true;ResizeRedraw=true;TabStop=true;SetStyle(ControlStyles.Selectable,true);}}
 Wall wall=new Wall{Dock=DockStyle.Fill};
 VScrollBar bar=new VScrollBar{Dock=DockStyle.Right};
 Panel host=new Panel{Dock=DockStyle.Fill};
 int cell=198,selected=-1;
 int cols=>Math.Max(1,wall.ClientSize.Width/cell);
 int width=>Math.Min(300,wall.ClientSize.Width/cols);
 int height=>Math.Max(100,(width-16)*680/488+38);
 int left=0;
 Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>();
 Dictionary<string,DateTime> failed=new Dictionary<string,DateTime>();
 SemaphoreSlim gate=new SemaphoreSlim(3);
 HashSet<string> loading=new HashSet<string>();
 bool gallery=true;
 Font badge=new Font("Segoe UI",11,FontStyle.Bold);
 void Setup(FlowLayoutPanel top){
 var toggle=action("Table",()=>{});
 toggle.Click+=(s,e)=>{gallery=!gallery;host.Visible=gallery;grid.Visible=!gallery;toggle.Text=gallery?"Table":"Gallery";if(gallery)LayoutCards();Details();};
 top.Controls.AddRange(new Control[]{toggle,action("−",()=>{cell=Math.Max(145,cell-40);LayoutCards();}),action("+",()=>{cell=Math.Min(300,cell+40);LayoutCards();})});
 var retry=action("Retry art",()=>{failed.Clear();errors.Clear();wall.Invalidate();});
 top.Controls.Add(retry);
 retryArt.Tick+=(s,e)=>{
  if(gallery&&failed.Count>0){
   int first=bar.Value/height*cols;
   if(view.Skip(first).Take((wall.Height/height+2)*cols).Any(k=>failed.ContainsKey(k)&&failed[k]<=DateTime.UtcNow&&!loading.Contains(k)))wall.Invalidate();
  }
  if(cacheWarning){status.Text="Images loaded but could not be saved. Check the Images folder permissions.";cacheWarning=false;}
 };
 Shown+=(s,e)=>retryArt.Start();
 FormClosed+=(s,e)=>retryArt.Dispose();
 grid.Visible=false;
 host.Controls.Add(wall);host.Controls.Add(bar);
 wall.Resize+=(s,e)=>LayoutCards();
 bar.ValueChanged+=(s,e)=>wall.Invalidate();
 wall.MouseWheel+=(s,e)=>bar.Value=Math.Max(0,Math.Min(bar.Maximum-bar.LargeChange+1,bar.Value-e.Delta));
 wall.MouseDown+=(s,e)=>{
 wall.Focus();int x=e.X-left;
 if(x<0||x>=width*cols)return;
 int i=((e.Y+bar.Value)/height)*cols+x/width;
 if(i>=view.Count)return;
 selected=i;Details();wall.Invalidate();
 if(e.Clicks==2)Preview(view[i]);
 };
 wall.Paint+=(s,e)=>{
 var g=e.Graphics;
 if(view.Count==0){TextRenderer.DrawText(g,owned.Count==0?"Open Arena and visit Decks → Collection to begin.":"No matching cards",Font,wall.ClientRectangle,mint,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
 int first=bar.Value/height*cols;
 int end=Math.Min(view.Count,first+(wall.Height/height+2)*cols);
 for(int i=first;i<end;i++){
 string id=view[i];int x=left+i%cols*width+8,y=i/cols*height-bar.Value+7;
 var rect=new Rectangle(x,y,width-16,height-38);
 if(rect.Width<1||rect.Top>=wall.Height||rect.Bottom<=0)continue;
 if(images.TryGetValue(id,out var img))g.DrawImage(img,rect);
 else{
 using(var b=new SolidBrush(panel))g.FillRectangle(b,rect);
 TextRenderer.DrawText(g,meta(id)[0],Font,Rectangle.Inflate(rect,-8,-8),ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
 TextRenderer.DrawText(g,errors.ContainsKey(id)?errors[id]:"Loading…",Font,new Rectangle(x,y+7,rect.Width,26),mint,TextFormatFlags.EndEllipsis|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix);
 if(!loading.Contains(id)&&(!failed.ContainsKey(id)||failed[id]<DateTime.UtcNow))LoadTile(id);
 }
 if(selected==i)using(var pen=new Pen(mint,2))g.DrawRectangle(pen,Rectangle.Inflate(rect,2,2));
 var tag=new Rectangle(rect.Right-62,rect.Bottom-29,59,26);
 using(var b=new SolidBrush(mint))g.FillRectangle(b,tag);
 TextRenderer.DrawText(g,"×"+owned[id],badge,tag,bg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 TextRenderer.DrawText(g,meta(id)[0],Font,new Rectangle(x,rect.Bottom+3,rect.Width,24),ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }
 };
 }
 void LayoutCards(){
 left=Math.Max(0,(wall.ClientSize.Width-width*cols)/2);
 int h=Math.Max(1,wall.ClientSize.Height);
 bar.Maximum=Math.Max(h,((view.Count+cols-1)/cols)*height)-1;
 bar.LargeChange=h;bar.SmallChange=60;
 bar.Value=Math.Min(bar.Value,bar.Maximum-h+1);wall.Invalidate();
 }
 static Bitmap Decode(byte[] bytes){
 using(var stream=new MemoryStream(bytes))using(var original=Image.FromStream(stream))return new Bitmap(original);
 }
 // One lookup per uncached printing. Keep the second face URL for the preview.
 public class ArtUris { public string normal {get;set;} public string large {get;set;} public string small {get;set;} }
 public class CardArt {
  public string name {get;set;} public string set {get;set;} public string collector_number {get;set;}
  public uint? arena_id {get;set;} public ArtUris image_uris {get;set;} public CardArt[] card_faces {get;set;}
 }
 static readonly Dictionary<string,CardArt> resolved=new Dictionary<string,CardArt>();
 static readonly object apiLock=new object();
 static readonly object[] locks=Enumerable.Range(0,37).Select(i=>new object()).ToArray();
 static DateTime nextCall=DateTime.MinValue, resume=DateTime.MinValue;
 static byte[] Request(string url,bool api){
  if(api){
   lock(apiLock){
    if(DateTime.UtcNow<resume)throw new IOException("Scryfall rate limit");
    int wait=(int)(nextCall-DateTime.UtcNow).TotalMilliseconds;
    if(wait>0)Thread.Sleep(Math.Min(wait,200));
    nextCall=DateTime.UtcNow.AddMilliseconds(165);
   }
  }
  var req=(HttpWebRequest)WebRequest.Create(url);
  req.UserAgent="SaveMeMTGA/5.3.0 (+https://github.com/amirol52/SaveMeMTGA)";
  req.Accept=api?"application/json":"image/jpeg, image/*;q=0.9";
  req.Timeout=12000;req.ReadWriteTimeout=12000;
  req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
  try{
   using(var res=(HttpWebResponse)req.GetResponse())
   using(var input=res.GetResponseStream())
   using(var bytes=new MemoryStream()){
    input.CopyTo(bytes);return bytes.ToArray();
   }
  }catch(WebException ex){
   using(var res=ex.Response as HttpWebResponse){
    if(res==null)throw new IOException(ex.Status.ToString(),ex);
    if((int)res.StatusCode==429){
     int seconds;
     if(!int.TryParse(res.Headers["Retry-After"],out seconds))seconds=60;
     lock(apiLock)resume=DateTime.UtcNow.AddSeconds(Math.Max(60,seconds));
    }
    throw new IOException("HTTP "+(int)res.StatusCode,ex);
   }
  }
 }
 static CardArt Lookup(string id,string[] m){
  lock(resolved)if(resolved.TryGetValue(id,out var hit))return hit;
  string root="https://api.scryfall.com/cards/";
  string set=Uri.EscapeDataString(m[1]),number=Uri.EscapeDataString(m[2]);
  bool known=m[1].Length>0&&m[2].Length>0;
  string[] queries=known?new[]{"named?exact="+Uri.EscapeDataString(m[0])+"&set="+set,set+"/"+number}:new[]{"arena/"+id};
  Exception last=null;
  foreach(string query in queries){
   try{
    var card=Json().Deserialize<CardArt>(Encoding.UTF8.GetString(Request(root+query,true)));
    if(card==null||!(card.arena_id?.ToString()==id||
      (known&&string.Equals(card.set,m[1],StringComparison.OrdinalIgnoreCase)&&card.collector_number==m[2])))
     throw new InvalidDataException("Printing mismatch");
    lock(resolved)resolved[id]=card;
    return card;
   }catch(Exception ex){
    last=ex;
    if(ex.Message.StartsWith("HTTP ")&&ex.Message!="HTTP 404")break;
    if(ex.InnerException is WebException&&ex.Message!="HTTP 404")break;
   }
  }
  throw last??new InvalidDataException("No printing found");
 }
 static Bitmap GetImage(string id,int face){
  lock(locks[uint.Parse(id)%locks.Length]){
   var folder=Path.Combine(dir,"Images");
   string path=Path.Combine(folder,id+"-"+face+".jpg");
   if(File.Exists(path))try{return Decode(File.ReadAllBytes(path));}catch(Exception){}
   var m=meta(id);
   var links=new List<string>();
   string reason="No artwork";
   try{
    var card=Lookup(id,m);
    var art=face==0?card.image_uris:null;
    if(art==null&&card.card_faces!=null&&face<card.card_faces.Length)art=card.card_faces[face].image_uris;
    if(art!=null)links.AddRange(new[]{art.normal,art.large,art.small});
   }catch(Exception ex){reason=ex.Message;}
   if(m.Length>7+face)links.Add(m[7+face]);
   foreach(var url in links.Where(u=>u!=null&&u.StartsWith("https://cards.scryfall.io/",StringComparison.OrdinalIgnoreCase)).Distinct()){
    Bitmap result;
    byte[] data;
    try{
     data=Request(url,false);
     result=Decode(data);
    }catch(Exception ex){
     reason=ex.Message;
     if(ex.InnerException is WebException&&reason!="HTTP 404")break;
     continue;
    }
    string temp=path+".tmp";
    try{
     Directory.CreateDirectory(folder);
     File.WriteAllBytes(temp,data);
     if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    }catch(IOException){cacheWarning=true;}catch(UnauthorizedAccessException){cacheWarning=true;}
    return result;
   }
   lock(resolved)resolved.Remove(id);
   throw new IOException(reason);
  }
 }
 static volatile bool cacheWarning;
 System.Windows.Forms.Timer retryArt=new System.Windows.Forms.Timer{Interval=3000};
 Dictionary<string,string> errors=new Dictionary<string,string>();
 async void LoadTile(string id){
 loading.Add(id);
 await Task.Yield();
 await gate.WaitAsync();
 try{
 int first=bar.Value/height*cols;
 if(IsDisposed||!gallery||!view.Skip(first).Take(((wall.Height+bar.Value%height+height-1)/height)*cols).Contains(id))return;
 var img=await Task.Run(()=>GetImage(id,0));
 if(IsDisposed){img.Dispose();return;}
 if(images.Count>=96){
 var keep=new HashSet<string>(view.Skip(bar.Value/height*cols).Take((wall.Height/height+2)*cols));
 foreach(var k in images.Keys.Where(k=>!keep.Contains(k)).Take(36).ToArray()){images[k].Dispose();images.Remove(k);}
 }
 images[id]=img;failed.Remove(id);errors.Remove(id);
 }catch(Exception ex){failed[id]=DateTime.UtcNow.AddSeconds(45);errors[id]=ex.Message;}
 finally{gate.Release();loading.Remove(id);if(!IsDisposed)wall.Invalidate();}
 }
 async void Preview(string id){
 var m=meta(id);
 var f=new Form{Text=m[0]+"  •  "+owned[id]+" owned",BackColor=bg,ClientSize=new Size(488,730),StartPosition=FormStartPosition.CenterParent,TopMost=TopMost};
 var pic=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
 int face=0;
 var b=action("Flip card",()=>{});b.Dock=DockStyle.Bottom;b.Visible=m.Length>8;
 async Task ShowFace(){
 b.Enabled=false;
 try{var img=await Task.Run(()=>GetImage(id,face));if(f.IsDisposed){img.Dispose();return;}pic.Image?.Dispose();pic.Image=img;}
 catch(Exception ex){if(!f.IsDisposed)f.Text=m[0]+" • "+ex.Message;}
 finally{if(!f.IsDisposed)b.Enabled=true;}
 }
 b.Click+=async(s,e)=>{face=1-face;await ShowFace();};
 f.Controls.Add(pic);f.Controls.Add(b);f.FormClosed+=(s,e)=>pic.Image?.Dispose();f.Show(this);await ShowFace();
 }
 // Scryfall attributes by printing. Keep the catalog and image cache keys unchanged.
 sealed class Attributes {
  public readonly string Colors,SetName,Cost,Produces;
  public readonly int ManaValue;
  public readonly string[] Types,Costs;
  public Attributes(string[] row){
   Colors=row[0];ManaValue=int.Parse(row[1]);SetName=row[2];Types=row[3].Split(' ');
   Cost=row[4];Produces=row[5];
   Costs=Cost.Split(new[]{" // "},StringSplitOptions.None).Select(CleanCost).ToArray();
  }
 }
 static string CleanCost(string s)=>s.Replace("{","").Replace("}","").Replace(" ","").ToUpperInvariant();
 static Dictionary<string,Attributes> ReadAttributes(){
  using(var r=new StreamReader(resource("filters")))
   return Json().Deserialize<Dictionary<string,string[]>>(r.ReadToEnd()).ToDictionary(k=>k.Key,k=>new Attributes(k.Value));
 }
 static readonly Dictionary<string,Attributes> attributes=ReadAttributes();
 static ComboBox ListBoxFor(string label,int size)=>new ComboBox{AccessibleName=label,Width=size,DropDownStyle=ComboBoxStyle.DropDownList,MaxDropDownItems=18};
 ComboBox kind=ListBoxFor("Card type",155), expansion=ListBoxFor("Set",250), match=ListBoxFor("Color matching",122);
 TextBox printed=new TextBox{Width=75,AccessibleName="Exact mana cost"};
 ToolTip tips=new ToolTip();
 List<Button> colorKeys=new List<Button>(),valueKeys=new List<Button>();
 List<string> codes=new List<string>();
 const string Symbols="WUBRGCM";
 int chosen=0,values=0;
 bool updating;
 static Label FieldLabel(string text)=>new Label{Text=text,AutoSize=true,Padding=new Padding(0,5,0,0)};
 void RefreshSets(){
  updating=true;
  string active=expansion.SelectedIndex>0?codes[expansion.SelectedIndex]:"";
  expansion.BeginUpdate();
  try{
   expansion.Items.Clear();codes.Clear();
   codes.Add("");expansion.Items.Add("All sets");
   var sets=owned.Keys.Where(i=>attributes.ContainsKey(i)).GroupBy(i=>meta(i)[1]).OrderBy(g=>attributes[g.First()].SetName);
   foreach(var g in sets){
    codes.Add(g.Key);expansion.Items.Add(attributes[g.First()].SetName+" ("+g.Key.ToUpperInvariant()+")");
   }
   expansion.SelectedIndex=Math.Max(0,codes.IndexOf(active));
  }finally{expansion.EndUpdate();updating=false;}
 }
 static readonly Color[] swatches={Color.FromArgb(255,241,200),Color.FromArgb(116,202,255),Color.FromArgb(198,171,231),Color.FromArgb(255,137,115),Color.FromArgb(131,222,146),Color.FromArgb(187,207,219),Color.FromArgb(255,199,88)};
 void PaintKeys(){
  for(int i=0;i<colorKeys.Count;i++)SetKey(colorKeys[i],swatches[i],(chosen&(1<<i))!=0);
  for(int i=0;i<valueKeys.Count;i++)SetKey(valueKeys[i],mint,(values&(1<<i))!=0);
 }
 void SetKey(Button b,Color color,bool on){
  b.BackColor=on?color:panel;b.ForeColor=on?bg:color;
  b.FlatAppearance.BorderColor=on?color:Color.FromArgb(64,85,102);
  b.FlatAppearance.MouseOverBackColor=on?ControlPaint.Light(color):Color.FromArgb(46,64,84);
  b.AccessibleDescription=on?"Selected":"Unselected";
 }
 void ClearFilters(){
  updating=true;
  chosen=values=0;printed.Clear();search.Clear();
  foreach(var cb in new[]{kind,expansion,match,qty,rarity})cb.SelectedIndex=0;
  updating=false;PaintKeys();Filter();
 }
 void AddFilters(FlowLayoutPanel top){
  updating=true;
  kind.Items.AddRange(new[]{"All card types","Creature","Instant","Sorcery","Enchantment","Artifact","Planeswalker","Land","Battle","Kindred","Legendary","Basic","Snow"});
  kind.SelectedIndex=0;
  match.Items.AddRange(new[]{"Any color","All selected","Exact colors","Produces"});match.SelectedIndex=0;
  tips.SetToolTip(match,"Any includes multicolor cards. All requires every selected color. Exact excludes extra colors. Produces uses mana output.");
  tips.SetToolTip(printed,"Exact printed cost, e.g. 1WW, XG or {1}{U/R}. Leave blank for all costs.");
  tips.SetToolTip(expansion,"Choose a set in your collection. Type the first letters of its name to jump.");
  expansion.DropDownWidth=470;
  foreach(var cb in new[]{kind,expansion,match})cb.SelectedIndexChanged+=(s,e)=>Filter();
  printed.TextChanged+=(s,e)=>Filter();
  top.SetFlowBreak(top.Controls[top.Controls.Count-1],true);
  var colors=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=Padding.Empty};
  colors.Controls.Add(match);
  var labels=new[]{"White","Blue","Black","Red","Green","Colorless","Multi"};
  for(int i=0;i<labels.Length;i++){
   int k=i;
   var b=action(labels[k],()=>{
    // Colorless and multicolor are stand-alone categories.
    chosen=(k>=5?(chosen==(1<<k)?0:1<<k):(chosen&31)^(1<<k));
    PaintKeys();Filter();
   });
   b.AutoSizeMode=AutoSizeMode.GrowAndShrink;b.Margin=new Padding(2,2,2,2);
   tips.SetToolTip(b,k==6?"Two or more colors":labels[k]+" ("+Symbols[k]+")");
   colors.Controls.Add(b);colorKeys.Add(b);
  }
  var costs=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=Padding.Empty};
  costs.Controls.Add(FieldLabel("Mana value"));
  for(int i=0;i<=8;i++){
   int k=i;
   var b=action(k==8?"X":k==7?"7+":k.ToString(),()=>{values^=1<<k;PaintKeys();Filter();});
   b.AutoSize=false;b.Size=new Size(33,30);b.Margin=new Padding(2);
   tips.SetToolTip(b,k==8?"Cost contains X":k==7?"Mana value 7 or more":"Mana value "+k);
   valueKeys.Add(b);costs.Controls.Add(b);
  }
  top.Controls.Add(colors);top.Controls.Add(costs);top.SetFlowBreak(costs,true);
  top.Controls.AddRange(new Control[]{kind,expansion,qty,rarity,FieldLabel("Exact cost"),printed,action("Clear filters",ClearFilters)});
  PaintKeys();updating=false;
 }
 static bool Matches(string id,int colors,int mode,int mana,string exact,string type,string set){
  if(colors==0&&mana==0&&exact==""&&type==""&&set=="")return true;
  if(!attributes.TryGetValue(id,out var a))return false;
  if(set!=""&&meta(id)[1]!=set)return false;
  if(type!=""&&Array.IndexOf(a.Types,type)<0)return false;
  if(mana!=0&&(mana&(1<<Math.Min(7,a.ManaValue)))==0&&((mana&256)==0||!a.Cost.Contains("{X}")))return false;
  if(exact!=""&&Array.IndexOf(a.Costs,exact)<0)return false;
  if(colors==0)return true;
  string symbols=mode==3?a.Produces:a.Colors;
  int bits=0;
  foreach(char c in symbols){int k=Symbols.IndexOf(c);if(k>=0)bits|=1<<k;}
  if(colors==32)return mode==3?(bits&32)!=0:bits==0;
  bits&=31;
  if(colors==64)return (bits&(bits-1))!=0;
  if(mode==2)return bits==colors;
  if(mode==1)return (bits&colors)==colors;
  return (bits&colors)!=0;
 }
 public Library(){
 Text="SaveMeMTGA 5.3  •  Local collection"; Font=new Font("Segoe UI",10);
 BackColor=bg;ForeColor=Color.WhiteSmoke;Padding=new Padding(18);MinimumSize=new Size(760,625);Size=new Size(1180,850);
 StartPosition=FormStartPosition.CenterScreen;
 var top=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(0,4,0,6)};
 sync=action("Sync now",RefreshCards);
 top.Controls.AddRange(new Control[]{new Label{Text="Search",AutoSize=true,Padding=new Padding(0,5,0,0)},search,sync,action("Export CSV",Export),action("Files",()=>Process.Start("explorer.exe",AppendQuotes(dir))),pin});
 qty.Items.AddRange(new[]{"All counts","1 copy","2 copies","3 copies","4+ copies"});qty.SelectedIndex=0;
 rarity.Items.AddRange(new[]{"All rarities","Common","Uncommon","Rare","Mythic","Special","Bonus"});rarity.SelectedIndex=0;
 pin.CheckedChanged+=(s,e)=>TopMost=pin.Checked;
 grid.Dock=DockStyle.Fill;grid.VirtualMode=true;grid.ReadOnly=true;grid.RowHeadersVisible=false;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;
 grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;grid.MultiSelect=false;
 grid.BackgroundColor=bg; grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.GridColor=panel;
 grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=panel;grid.ColumnHeadersDefaultCellStyle.ForeColor=mint;grid.ColumnHeadersHeight=36;grid.RowTemplate.Height=31;
 grid.DefaultCellStyle.BackColor=bg;grid.DefaultCellStyle.ForeColor=ForeColor;grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(36,92,96);
 foreach(string name in new[]{"Card","Owned","Set","Number","Rarity","Type","Arena ID"}){
 int i=grid.Columns.Add(name,name);var c=grid.Columns[i];c.SortMode=DataGridViewColumnSortMode.Programmatic;c.Width=new[]{260,85,70,90,106,205,95}[i];
 if(i==0||i==5){c.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;c.FillWeight=i==0?60:40;c.MinimumWidth=130;}
 }
 grid.Columns[1].DefaultCellStyle.ForeColor=mint;
 grid.CellValueNeeded+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<view.Count)e.Value=Value(view[e.RowIndex],e.ColumnIndex);};
 grid.ColumnHeaderMouseClick+=(s,e)=>{desc=e.ColumnIndex==sort?!desc:e.ColumnIndex==1;sort=e.ColumnIndex;Filter();};
 grid.SelectionChanged+=(s,e)=>Details();
 search.TextChanged+=(s,e)=>Filter();qty.SelectedIndexChanged+=(s,e)=>Filter();rarity.SelectedIndexChanged+=(s,e)=>Filter();
 info.BackColor=panel;info.ForeColor=ForeColor;status.ForeColor=mint;
 Setup(top);AddFilters(top);Controls.Add(host);Controls.Add(grid);Controls.Add(info);Controls.Add(status);Controls.Add(total);Controls.Add(top);

 if(File.Exists(file)){owned=Read(File.ReadAllText(file));saved=File.GetLastWriteTime(file).ToString("g");}
 RefreshSets();Filter();timer.Tick+=(s,e)=>RefreshCards();Shown+=(s,e)=>{timer.Start();RefreshCards();};
 }
 static string AppendQuotes(string s)=>"\""+s+"\"";
 static Dictionary<string,int> Read(string text){
 var d=Json().Deserialize<Dictionary<string,int>>(text);
 if(d==null||d.Count==0||d.Any(k=>!uint.TryParse(k.Key,out var id)||id==0||k.Value<=0))throw new InvalidDataException("Invalid collection");
 return d;
 }
 object Value(string id,int col){
 var m=meta(id);switch(col){case 0:return m[0];case 1:return owned[id];case 2:return m[1].ToUpperInvariant();case 3:return m[2];case 4:return m[3];case 5:return m[4];default:return uint.Parse(id);}
 }
 void Details(){
 int i=gallery?selected:(grid.CurrentCell?.RowIndex??-1);
 if(i<0||i>=view.Count){info.Text=owned.Count==0?"Open Arena, sign in and visit Decks > Collection. Your first successful sync will be saved here.":"No matching cards.";return;}
 string id=view[i];var m=meta(id);
 var detail=attributes.TryGetValue(id,out var a)?a.Cost+"   •   MV "+a.ManaValue+"   •   "+meta(id)[1].ToUpperInvariant():m[5];
 info.Text=m[0]+"    "+detail+"    •    "+owned[id]+" owned    •    "+m[4]+Environment.NewLine+m[6].Replace("\n",Environment.NewLine);
 }
 void Filter(){
 if(updating)return;
 string set=expansion.SelectedIndex>0?codes[expansion.SelectedIndex]:"";
 string type=kind.SelectedIndex>0?kind.Text:"";
 string cost=CleanCost(printed.Text);
 int mode=match.SelectedIndex;
 string q=search.Text.Trim();int n=qty.SelectedIndex;
 var ids=owned.Keys.Where(id=>Matches(id,chosen,mode,values,cost,type,set)&&(n==0||Math.Min(4,owned[id])==n)&&(rarity.SelectedIndex==0||meta(id)[3].Equals(rarity.Text,StringComparison.OrdinalIgnoreCase))&&(q==""||id.Contains(q)||meta(id).Take(7).Any(v=>v.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)));
 view=(desc?ids.OrderByDescending(i=>Value(i,sort)):ids.OrderBy(i=>Value(i,sort))).ThenBy(i=>i).ToList();
 selected=view.Count==0?-1:0;bar.Value=0;LayoutCards();grid.RowCount=view.Count;if(view.Count>0&&grid.Visible){grid.CurrentCell=grid[0,0];grid.FirstDisplayedScrollingRowIndex=0;}grid.Invalidate();
 foreach(DataGridViewColumn c in grid.Columns)c.HeaderCell.SortGlyphDirection=c.Index==sort?(desc?SortOrder.Descending:SortOrder.Ascending):SortOrder.None;
 total.Text=$"{view.Count:N0} of {owned.Count:N0} printings     •     {view.Sum(id=>(long)owned[id]):N0} copies shown     •     "+(saved==""?"No saved collection":"Last sync "+saved);
 Details();
 }
 void Export(){
 using(var dlg=new SaveFileDialog{Filter="CSV|*.csv",FileName="Owned.csv"}){
 if(dlg.ShowDialog()!=DialogResult.OK)return;
 try{using(var w=new StreamWriter(dlg.FileName,false,new UTF8Encoding(true))){
 w.WriteLine("ArenaID,Quantity,Name,Set,CollectorNumber,Rarity");
 foreach(var x in owned)w.WriteLine(x.Key+","+x.Value+","+string.Join(",",meta(x.Key).Take(4).Select(v=>AppendQuotes(("=+-@".Contains(v.FirstOrDefault())?"'":"")+v.Replace("\"","\"\"")))));
 }}catch(Exception ex){MessageBox.Show(ex.Message);}
 }}
 static Dictionary<string,int> Fetch(int port){
 using(var wc=new LocalClient()){
 var result=Json().Deserialize<Response>(wc.DownloadString("http://localhost:"+port+"/cards"));
 if(result?.cards==null||result.cards.Length==0)throw new InvalidDataException("Open Decks > Collection in Arena.");
 return Read(Json().Serialize(result.cards.ToDictionary(x=>x.grpId.ToString(),x=>x.owned)));
 }}
 public class Response{public Entry[] cards{get;set;}}
 public class Entry{public uint grpId{get;set;}public int owned{get;set;}}
 class LocalClient:WebClient{
 public LocalClient(){Proxy=null;}
 protected override WebRequest GetWebRequest(Uri u){var r=base.GetWebRequest(u);r.Timeout=20000;return r;}
 }
 static Dictionary<string,int> Poll(){
 if(Process.GetProcessesByName("MTGA").Length==0)throw new InvalidOperationException("Arena closed. Browsing locally. Automatic sync resumes when Arena opens.");
 string folder=Path.Combine(dir,"reader-1.0.12");
 if(!Directory.Exists(folder)){
 string temp=folder+Guid.NewGuid().ToString("N");
 Directory.CreateDirectory(temp);
 using(var zip=new ZipArchive(resource("reader"))){
 foreach(var entry in zip.Entries){
 var path=Path.GetFullPath(Path.Combine(temp,entry.FullName));
 if(!path.StartsWith(temp+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
 if(entry.Name.Length==0)continue;
 Directory.CreateDirectory(Path.GetDirectoryName(path));
 using(var input=entry.Open())using(var output=File.Create(path))input.CopyTo(output);
 }
 }
 Directory.Move(temp,folder);
 }
 var socket=new TcpListener(IPAddress.Loopback,0);socket.Start();int port=((IPEndPoint)socket.LocalEndpoint).Port;socket.Stop();
 string bin=Path.Combine(folder,"bin");
 var start=new ProcessStartInfo(Path.Combine(bin,"mtga-tracker-daemon.exe"),"-p "+port){WorkingDirectory=bin,UseShellExecute=false,CreateNoWindow=true};
 foreach(string key in new[]{"HTTP_PROXY","HTTPS_PROXY","ALL_PROXY"})start.EnvironmentVariables[key]="http://127.0.0.1:1";
 start.EnvironmentVariables["NO_PROXY"]="localhost,127.0.0.1";
 using(var p=Process.Start(start)){
 try{
 for(int i=0;i<20;i++){
 if(p.WaitForExit(500))break;
 try{using(var wc=new LocalClient())wc.DownloadString("http://localhost:"+port+"/status");}
 catch(WebException){continue;}
 var a=Fetch(port);var b=Fetch(port);
 if(a.Count!=b.Count||a.Any(x=>!b.ContainsKey(x.Key)||b[x.Key]!=x.Value))throw new InvalidDataException("Collection changed mid-sync. Retrying in one minute.");
 return a;
 }
 throw new InvalidOperationException("Reader unavailable. Check that Arena is running.");
 }finally{if(!p.HasExited)p.Kill();}
 }}
 async void RefreshCards(){
 if(busy)return;busy=true;sync.Enabled=false;status.Text="Checking local inventory…";
 try{
 var next=await Task.Run(()=>Poll());
 if(IsDisposed)return;
 string tmp=file+".tmp";File.WriteAllText(tmp,Json().Serialize(next));
 if(File.Exists(file)){
 if(owned.Keys.Any(k=>!next.ContainsKey(k)||next[k]<owned[k])){
 File.Delete(tmp);status.Text="Lower counts detected. Previous collection retained. Check account or reopen Collection.";return;}
 File.Replace(tmp,file,null);
 }else File.Move(tmp,file);
 bool changed=next.Count!=owned.Count||next.Any(x=>!owned.ContainsKey(x.Key)||owned[x.Key]!=x.Value);
 owned=next;saved=DateTime.Now.ToString("g");
 if(changed){RefreshSets();Filter();}else total.Text=total.Text.Split(new[]{"Last sync"},StringSplitOptions.None)[0]+"Last sync "+saved;
 status.Text="Synced locally   •   Checking every minute";
 }catch(Exception ex){status.Text=ex.Message+"   •   Saved data retained.";}
 finally{busy=false;sync.Enabled=true;}
 }
 [STAThread]static void Main(){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 Application.EnableVisualStyles();
 using(var mutex=new Mutex(true,"Local\\ArenaLibraryDesktop4",out bool first)){
 if(!first){MessageBox.Show("SaveMeMTGA is already open.");return;}
 try{
 Directory.CreateDirectory(dir);
 foreach(string key in new[]{"license","source"}){
 string name=Path.Combine(dir,key=="license"?"Tracker-LICENSE.txt":"Tracker-source.zip");
 if(!File.Exists(name))using(var input=resource(key))using(var output=File.Create(name))input.CopyTo(output);
 }
 using(var r=new StreamReader(resource("catalog")))cards=Json().Deserialize<Dictionary<string,string[]>>(r.ReadToEnd());
 Application.Run(new Library());
 }catch(Exception ex){MessageBox.Show(ex.Message,"SaveMeMTGA");}
 }}
}
