using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Text;
class Wheel : Form {
 [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage; public uint flags; public IntPtr target;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(Device[] d,uint n,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,IntPtr data,ref uint size,uint header);
 static int Parse(IntPtr p,uint size){
   int offset=8+2*IntPtr.Size;
   if(size<offset+24 || Marshal.ReadInt32(p)!=0 || (Marshal.ReadInt16(p,offset+4)&0x400)==0)return 0;
   return Marshal.ReadInt16(p,offset+6);
 }
 protected override void WndProc(ref Message m){
   if(m.Msg==0xff && ContainsFocus){
     uint size=256; IntPtr p=Marshal.AllocHGlobal(256);
     try {uint n=GetRawInputData(m.LParam,0x10000003,p,ref size,(uint)(8+2*IntPtr.Size));
       if(n>0 && n<=256){int delta=Parse(p,n); if(delta!=0){IntPtr id=Marshal.ReadIntPtr(p,8);if(values.Count==0)source=id;if(source==id)Add(delta);}}
     } finally {Marshal.FreeHGlobal(p);}
   }
   base.WndProc(ref m);
 }
 protected override void OnShown(EventArgs e){
   base.OnShown(e);
   Device d=new Device{page=1,usage=2,target=Handle};
   if(!RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(typeof(Device)))){
     MessageBox.Show("无法读取鼠标原始输入，错误码 "+Marshal.GetLastWin32Error());Close();
   }
 }
 List<int> values=new List<int>();
 List<long> times=new List<long>();
 Stopwatch watch=new Stopwatch();
 IntPtr source;
 int reverse;
 Color ink=Color.FromArgb(25,45,65),green=Color.FromArgb(0,131,105),red=Color.FromArgb(203,53,62);
 Label LabelAt(int x,int y,int w,int h,float s,bool bold,string t){
   Label a=new Label{Bounds=new Rectangle(x,y,w,h),Text=t,Font=new Font("Microsoft YaHei UI",s,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleLeft};
   Controls.Add(a);return a;
 }
 Label total,bad,ratio,status,last;
 Button ButtonAt(int x,int width,string name){
   Button b=new Button{Bounds=new Rectangle(x,318,width,40),Text=name,FlatStyle=FlatStyle.Flat,BackColor=ink,ForeColor=Color.White,TabStop=false};
   Controls.Add(b);return b;
 }
 Wheel(){
   Text="滚轮检测  ·  Windows Raw Input"; Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);
   ClientSize=new Size(604,382);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   DoubleBuffered=true;BackColor=Color.White;ForeColor=ink;
   LabelAt(24,12,560,38,23,true,"滚轮反跳检测");
   LabelAt(24,52,560,26,14,false,"保持窗口在前台，只朝一个方向滚动。第一条信号决定方向，换向前请清零。");
   LabelAt(24,94,160,24,14,false,"信号总数"); LabelAt(210,94,160,24,14,false,"反向次数"); LabelAt(398,94,160,24,14,false,"反向占比");
   total=LabelAt(22,118,180,44,30,true,"0");bad=LabelAt(208,118,180,44,30,true,"0");ratio=LabelAt(396,118,184,44,30,true,"—");
   status=LabelAt(24,173,550,26,14,true,"等待滚动");last=LabelAt(24,275,560,24,14,false,"绿色为同向，红色为反向。每根柱代表一条信号，最近 56 条从左到右排列。");
   ButtonAt(24,162,"清零重测").Click+=delegate{ResetTest();};
   ButtonAt(198,124,"导出 CSV").Click+=delegate{Export();};
   LabelAt(340,318,242,40,13,false,"只记录本轮首个滚动设备的信号");
 }
 void ResetTest(){
   values.Clear();times.Clear();watch.Reset();reverse=0;total.Text=bad.Text="0";ratio.Text="—";status.Text="等待滚动";last.Text="绿色为同向，红色为反向。";Invalidate();
 }
 void Add(int delta){
   if(values.Count==0) watch.Restart();
   long now=watch.ElapsedMilliseconds;
   long interval=times.Count==0?0:now-times[times.Count-1];
   times.Add(now);values.Add(delta);
   if(delta*values[0]<0)reverse++;
   total.Text=values.Count.ToString();bad.Text=reverse.ToString();bad.ForeColor=reverse>0?red:ink;
   ratio.Text=(100.0*reverse/values.Count).ToString("0.0")+"%";
   status.Text="基准方向  "+(values[0]>0?"↑ 向上":"↓ 向下")+"        最新值  "+delta.ToString("+0;-0")+"        间隔  "+(values.Count>1?interval+" ms":"—");
   last.Text="绿色为同向，红色为反向。显示最近 56 条信号，最新信号在右侧。";Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);e.Graphics.FillRectangle(Brushes.WhiteSmoke,24,207,556,62);
   using(Brush a=new SolidBrush(green))using(Brush b=new SolidBrush(red)){
    for(int i=values.Count-1,j=0;i>=0&&j<56;i--,j++){
     bool ok=values[i]*values[0]>0;e.Graphics.FillRectangle(ok?a:b,574-10*j,ok?212:238,6,26);
    }
   }
 }
 void Export(){
   if(values.Count==0){MessageBox.Show("请先滚动鼠标。");return;}
   using(SaveFileDialog d=new SaveFileDialog{Filter="CSV 文件|*.csv",FileName="滚轮检测_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".csv"}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    try{using(StreamWriter w=new StreamWriter(d.FileName,false,new UTF8Encoding(true))){
     w.WriteLine("序号,相对时间(ms),间隔(ms),原始值,方向,是否反向");
     for(int i=0;i<values.Count;i++) w.WriteLine("{0},{1},{2},{3},{4},{5}",i+1,times[i],i==0?"":(times[i]-times[i-1]).ToString(),values[i],values[i]>0?"上":"下",values[i]*values[0]<0?"是":"否");
    }}catch(Exception ex){MessageBox.Show(ex.Message);}
   }
 }
 [STAThread] static int Main(string[] args){
   Application.EnableVisualStyles();
   using(Wheel f=new Wheel()){
    if(args.Length>0 && args[0]=="test"){
     IntPtr p=Marshal.AllocHGlobal(48);
     try{Marshal.WriteInt32(p,0);Marshal.WriteInt16(p,28,1024);
      foreach(short v in new short[]{-120,-120,120,-120}){Marshal.WriteInt16(p,30,v);f.Add(Parse(p,48));}
      if(f.reverse!=1||f.ratio.Text!="25.0%")return 1;
      f.ResetTest();f.Add(120);f.Add(-120);if(f.reverse!=1||f.values.Count!=2)return 2;
      Marshal.WriteInt16(p,28,2048);if(Parse(p,48)!=0)return 3;
     }finally{Marshal.FreeHGlobal(p);}return 0;
    }
    Application.Run(f);
   }return 0;
 }
}
