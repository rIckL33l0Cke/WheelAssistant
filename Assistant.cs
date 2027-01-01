using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using Microsoft.Win32;

class Filter {
 public int limit=24, wait=38, max=2, total, dropped, restored;
 int dir,run,n,pending;
 uint last,first;
 public Action<int> send;
 public void Flush(){
   if(n==0)return;
   int count=n,value=pending;
   dir=Math.Sign(value);run=count;last=pendingTime;n=0;
   restored+=count;
   for(int i=0;i<count;i++)send(value);
 }
 uint pendingTime;
 public void Reset(){Flush();dir=run=0;}
 public void Tick(uint t){if(n>0 && unchecked((int)(t-first))>=wait)Flush();}
 public bool Block(int d,uint t){
   total++;
   if(Math.Abs(d)!=120 && Math.Abs(d)!=240){Reset();return false;}
   Tick(t);
   int sign=Math.Sign(d);
   if(n>0){
     if(sign==dir){dropped+=n;n=0;}
     else if(n<max && d==pending){n++;pendingTime=t;return true;}
     else Flush();
   }
   uint gap=unchecked(t-last);
   if(sign!=dir && run>=2 && gap<=limit && Math.Abs(d)==120){
     first=pendingTime=t;pending=d;n=1;return true;
   }
   run=(sign==dir && gap<=100)?run+1:1;
   dir=sign;last=t;return false;
 }
}
class AssistantForm:Form {
 delegate IntPtr Proc(int code,IntPtr msg,IntPtr ptr);
 [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int type,Proc cb,IntPtr mod,uint id);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr msg,IntPtr ptr);
 [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern uint SendInput(uint count,ref Input data,int size);
 [StructLayout(LayoutKind.Sequential)] struct Input {public uint type;public Mouse mi;}
 [StructLayout(LayoutKind.Sequential)] struct Mouse {public int x,y,delta,flags,time;public UIntPtr extra;}
 Proc callback; IntPtr hook,focus;
 Filter f=new Filter();
 bool failed;
 void Replay(int d){
   Input x=new Input();x.mi.delta=d;x.mi.flags=0x800;
   if(SendInput(1,ref x,Marshal.SizeOf(typeof(Input)))!=1)failed=true;
 }
 IntPtr Hook(int code,IntPtr msg,IntPtr p){
   if(code>=0 && msg.ToInt64()==0x20a && (Marshal.ReadInt32(p,12)&1)==0 && !failed){
     IntPtr active=GetForegroundWindow();
     if(active!=focus){f.Reset();focus=active;}
     if(GetAsyncKeyState(17)<0 || GetAsyncKeyState(16)<0 || GetAsyncKeyState(18)<0)f.Reset();
     else if(f.Block(Marshal.ReadInt16(p,10),unchecked((uint)Marshal.ReadInt32(p,16))))return new IntPtr(1);
   }
   return CallNextHookEx(IntPtr.Zero,code,msg,p);
 }
 NotifyIcon tray=new NotifyIcon();
 ToolStripMenuItem switchItem=new ToolStripMenuItem();
 Timer timer=new Timer();

 Icon live,paused,smallLive,smallPaused;
 Color ink=Color.FromArgb(19,40,58),mint=Color.FromArgb(35,227,186),teal=Color.FromArgb(0,116,94),paper=Color.FromArgb(240,245,248),muted=Color.FromArgb(79,100,118),white=Color.White;
 Label state;Label[] counts=new Label[3];Button toggle;Button[] modes=new Button[3];PictureBox logo;
 Label Line(int x,int y,int w,int h,string t,int size,Color fg,Color bg,bool bold=false){
  Label l=new Label{Bounds=new Rectangle(x,y,w,h),Text=t,ForeColor=fg,BackColor=bg,Font=new Font(size>28?"Segoe UI":"Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft};
  Controls.Add(l);return l;
 }
 Button Btn(int x,int y,int w,int h,string s,Color bg,Color fg,Action click){
  Button b=new Button{Bounds=new Rectangle(x,y,w,h),Text=s,FlatStyle=FlatStyle.Flat,BackColor=bg,ForeColor=fg,Cursor=Cursors.Hand,Font=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel)};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{click();};Controls.Add(b);return b;
 }
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;g.ScaleTransform(ClientSize.Width/540f,ClientSize.Height/510f);
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(Brush b=new SolidBrush(ink))g.FillRectangle(b,0,0,540,119);
  var save=g.Save();g.SetClip(new Rectangle(0,0,540,119));using(Pen p=new Pen(Color.FromArgb(52,mint),1.6f))
    for(int j=0;j<7;j++)g.DrawBezier(p,274,119+j*6,335,113+j*4,281,-12+j*5,381,-42+j*7);
  g.Restore(save);foreach(int y in new[]{135,294}){
   using(var p=new System.Drawing.Drawing2D.GraphicsPath()){
    p.AddArc(18,y,28,28,180,90);p.AddArc(494,y,28,28,270,90);p.AddArc(494,y+116,28,28,0,90);p.AddArc(18,y+116,28,28,90,90);p.CloseFigure();g.FillPath(Brushes.White,p);
   }
  }
  using(Pen p=new Pen(paper,2)){g.DrawLine(p,40,182,500,182);g.DrawLine(p,192,201,192,260);g.DrawLine(p,356,201,356,260);}
 }
 void Display(bool on,string t){
   state.Text=t;Icon=on?live:paused;tray.Icon=on?smallLive:smallPaused;
   Image old=logo.Image;logo.Image=Icon.ToBitmap();if(old!=null)old.Dispose();
   toggle.BackColor=on?mint:Color.FromArgb(255,187,80);
   toggle.Text=switchItem.Text=on?"暂停过滤":"启用过滤";
   Text=tray.Text="滚轮助手 · "+t;
 }
 void Switch(){
   if(hook!=IntPtr.Zero){
     UnhookWindowsHookEx(hook);hook=IntPtr.Zero;f.Reset();
   }else{
     failed=false;hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
   }
   bool on=hook!=IntPtr.Zero;
   Display(on,on?"正在过滤反跳":failed?"补发失败":"过滤已暂停");
 }
 void OpenWindow(){Show();WindowState=FormWindowState.Normal;Activate();}
 const string key=@"Software\Microsoft\Windows\CurrentVersion\Run",name="RickWheelAssistant";
 AssistantForm(bool hidden){
   callback=Hook;f.send=Replay;
   AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;BackColor=paper;ForeColor=ink;
   Font=new Font("Microsoft YaHei UI",13,GraphicsUnit.Pixel);ClientSize=new Size(540,510);
   FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   live=new Icon(typeof(AssistantForm).Assembly.GetManifestResourceStream("wheel.ico"),64,64);
   paused=new Icon(typeof(AssistantForm).Assembly.GetManifestResourceStream("pause.ico"),64,64);
   smallLive=new Icon(typeof(AssistantForm).Assembly.GetManifestResourceStream("wheel.ico"),SystemInformation.SmallIconSize);smallPaused=new Icon(typeof(AssistantForm).Assembly.GetManifestResourceStream("pause.ico"),SystemInformation.SmallIconSize);logo=new PictureBox{Bounds=new Rectangle(24,28,62,62),BackColor=ink,SizeMode=PictureBoxSizeMode.Zoom};Controls.Add(logo);
   Line(96,23,110,26,"滚轮助手",15,mint,ink,true);
   state=Line(93,48,182,45,"",24,white,ink,true);
   toggle=Btn(380,39,130,41,"暂停过滤",mint,ink,Switch);
   Line(38,146,180,26,"本次统计",15,ink,white,true);
   Btn(427,144,74,30,"清零",paper,muted,delegate{f.Reset();f.total=f.dropped=f.restored=0;});
   for(int i=0;i<3;i++){
    int x=39+i*164;
    Line(x,195,126,22,new[]{"收到信号","已过滤","已补发"}[i],14,muted,white);
    counts[i]=Line(x-3,216,148,48,"0",31,i==1?teal:ink,white,true);
   }
   Line(38,305,140,26,"过滤强度",15,ink,white,true);
   Label hint=Line(340,305,163,26,"",13,muted,white);hint.TextAlign=ContentAlignment.MiddleRight;
   Label info=Line(38,391,468,32,"",14,muted,white);
   Action<int> level=delegate(int i){
    f.Reset();
    for(int j=0;j<3;j++){modes[j].BackColor=j==i?teal:paper;modes[j].ForeColor=j==i?white:muted;}
    hint.Text=new[]{"优先响应快速换向","适合日常滚动","适合频繁反跳"}[i];
    f.limit=new[]{16,24,34}[i];f.wait=new[]{25,38,52}[i];f.max=i==0?1:2;
    info.Text="反向间隔 ≤ "+f.limit+" ms      ·      等待约 "+f.wait+" ms      ·      最多暂存 "+f.max+" 条";
   };
   for(int j=0;j<3;j++){int i=j;modes[i]=Btn(39+156*i,341,150,41,new[]{"轻度","标准","加强"}[i],paper,ink,delegate{level(i);});}
   level(1);
   CheckBox boot=new CheckBox{Bounds=new Rectangle(27,456,242,36),Text=" 登录时启动并隐藏到托盘",ForeColor=muted};
   Controls.Add(boot);
   string startup="\""+Application.ExecutablePath+"\" tray";
   try{boot.Checked=Object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\"+key,name,null),startup);}catch{boot.Enabled=false;}
   boot.Click+=delegate{
     try{using(RegistryKey k=Registry.CurrentUser.CreateSubKey(key)){
       if(boot.Checked)k.SetValue(name,startup);else k.DeleteValue(name,false);
     }}catch{boot.Checked=!boot.Checked;MessageBox.Show("启动设置保存失败");}
   };
   Btn(321,456,114,36,"隐藏到托盘",white,ink,Hide);Btn(443,456,70,36,"退出",paper,muted,Close);
   ContextMenuStrip menu=new ContextMenuStrip();
   menu.Items.Add("打开助手",null,delegate{OpenWindow();});menu.Items.Add(switchItem);
   switchItem.Click+=delegate{Switch();};menu.Items.Add("退出",null,delegate{Close();});
   tray.ContextMenuStrip=menu;tray.MouseClick+=delegate(object sender,MouseEventArgs ev){if(ev.Button==MouseButtons.Left)OpenWindow();};
   Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
   int ticks=0;
   timer.Interval=12;timer.Tick+=delegate{
     f.Tick(unchecked((uint)Environment.TickCount));
     if(failed && hook!=IntPtr.Zero)Switch();
     if(ticks++%9==0 && Visible){
       counts[0].Text=f.total.ToString();counts[1].Text=f.dropped.ToString();counts[2].Text=f.restored.ToString();
     }
   };
   Shown+=delegate{Switch();tray.Visible=true;timer.Start();if(hook==IntPtr.Zero)Display(false,"启动失败");else if(hidden)Hide();};
   FormClosed+=delegate{timer.Stop();if(hook!=IntPtr.Zero)Switch();tray.Visible=false;tray.Dispose();};
 }
 static int Test(string path){
   Filter a=new Filter();int sum=0;a.send=delegate(int d){sum+=d;};
   foreach(string s in File.ReadAllLines(path)){
     string[] v=s.Split(',');uint t;if(!uint.TryParse(v[1],out t))continue;
     int d=int.Parse(v[3]);if(!a.Block(d,t))sum+=d;
   }
   a.Reset();if(a.total!=101||a.dropped!=6||sum!=-104*120)return 1;
   foreach(int sign in new[]{1,-1}){
    for(int count=1;count<=4;count++){
     sum=0;a.Reset();int d=sign*120;
     a.Block(d,0);a.Block(d,10);
     for(int i=0;i<count;i++)if(!a.Block(-d,(uint)(20+i*9)))sum-=d;
     a.Tick(100);if(sum!=-d*count)return 2;
    }
   }
   if(Marshal.SizeOf(typeof(Input))!=40)return 3;
   return 0;
 }
 [STAThread] static int Main(string[] args){
   if(args.Length==2&&args[0]=="test")return Test(args[1]);
   if(args.Length==1 && args[0]=="preview"){
    Application.EnableVisualStyles();
    using(var a=new AssistantForm(false)){
      var h=a.Handle;foreach(Control c in a.Controls){var handle=c.Handle;} foreach(bool active in new[]{true,false}){
       a.Display(active,active?"正在过滤反跳":"过滤已暂停");
       using(Bitmap b=new Bitmap(a.Width,a.Height)){a.DrawToBitmap(b,new Rectangle(0,0,a.Width,a.Height));b.Save(active?"build/live.png":"build/pause.png");}
      }
    }return 0;
   }
   bool first;
   using(var mutex=new System.Threading.Mutex(true,@"Local\RickWheelAssistantTrial",out first)){
     if(!first){MessageBox.Show("助手已运行，请双击系统托盘中的滚轮助手。");return 0;}
     Application.EnableVisualStyles();Application.Run(new AssistantForm(args.Length>0));return 0;
   }
 }
}

