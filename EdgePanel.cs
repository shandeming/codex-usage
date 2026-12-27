using System.Drawing.Drawing2D;
namespace CodexUsageTray;
internal sealed class EdgePanel:Form {
    readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexUsageTray","edge.txt");
    UsageSnapshot data=UsageSnapshot.Initial();
    Point? grab;
    bool expanded;
    protected override bool ShowWithoutActivation=>true;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    void Fit(){
        int w=(int)Math.Round((expanded?165:44)*DeviceDpi/96.0),h=(int)Math.Round(134*DeviceDpi/96.0);
        if(Width!=w||Height!=h){
            SetWindowPos(Handle,IntPtr.Zero,0,0,w,h,22);
            Shape();Snap(Location);Invalidate();
        }
    }
    internal event Action? ResetDue;
    DateTimeOffset? requested;
    internal static (string Text,bool Urgent) Countdown(TimeSpan? left,bool detail){
        if(left is not TimeSpan t)return ("--",false);
        if(t<=TimeSpan.Zero)return ("待更新",false);
        int seconds=(int)Math.Ceiling(t.TotalSeconds);
        if(seconds<=600)
            return (detail?$"{seconds/60} 分 {seconds%60:00} 秒后重置":$"{seconds/60:00}:{seconds%60:00}",true);
        int minutes=(seconds+59)/60;
        return (detail?$"{minutes/60} 小时 {minutes%60:00} 分后重置":$"{minutes/60}h{minutes%60:00}",false);
    }
    internal void TickCountdown(DateTimeOffset now){
        if(data.FiveHour.ResetsAt is not DateTimeOffset reset)return;
        Invalidate();
        if(reset<=now && requested!=reset){
            requested=reset;
            ResetDue?.Invoke();
        }
    }
    internal EdgePanel(){
        System.Windows.Forms.Timer clock=new(){Interval=1000};
        clock.Tick+=(_,_)=>TickCountdown(DateTimeOffset.UtcNow);
        clock.Start();
        Disposed+=(_,_)=>clock.Dispose();
        Text="Codex · 剩余额度";
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false; TopMost=true; DoubleBuffered=true;
        StartPosition=FormStartPosition.Manual;
        BackColor=Color.FromArgb(32,39,52);
        Opacity=.96;
        Cursor=Cursors.SizeAll;
        Resize+=(_,_)=>Shape();
        MinimumSize=new Size(1,1);
        Size=new Size(44,134);
        Shown+=(_,_)=>BeginInvoke(Fit);
        DpiChanged+=(_,_)=>BeginInvoke(Fit);
        var r=Screen.PrimaryScreen!.WorkingArea;
        var pos=new Point(r.Right-Width,r.Top+(r.Height-Height)/2);
        try{
            var a=File.ReadAllLines(file);
            pos=new Point(int.Parse(a[0]),int.Parse(a[1]));
        }catch{}
        Snap(pos);
        System.Windows.Forms.Timer check=new(){Interval=100};
        check.Tick+=(_,_)=>{if(grab!=null || ContextMenuStrip?.Visible==true)return; bool hover=Bounds.Contains(MousePosition); if(hover!=expanded){expanded=hover;Fit();} if(!Screen.FromControl(this).WorkingArea.Contains(Bounds)) Snap(Location);};
        check.Start();
        Disposed+=(_,_)=>{check.Dispose();};
    }
    void Shape(){
        using GraphicsPath path=new();
        int d=Math.Max(2,Math.Min(Width,22*DeviceDpi/96));
        path.AddArc(0,0,d,d,180,90);path.AddArc(Width-d,0,d,d,270,90);
        path.AddArc(Width-d,Height-d,d,d,0,90);path.AddArc(0,Height-d,d,d,90,90);
        path.CloseFigure();Region=new Region(path);
    }
    void Snap(Point p){
        var r=Screen.FromRectangle(new Rectangle(p,Size)).WorkingArea;
        Location=new Point(p.X+Width/2<r.Left+r.Width/2?r.Left:r.Right-Width,Math.Clamp(p.Y,r.Top,Math.Max(r.Top,r.Bottom-Height)));
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Left){grab=e.Location;Capture=true;}
        base.OnMouseDown(e);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(grab is Point p) Location=Point.Subtract(MousePosition,new Size(p));
        base.OnMouseMove(e);
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(grab!=null){
            grab=null;Capture=false;Snap(Location);
            try{Directory.CreateDirectory(Path.GetDirectoryName(file)!);File.WriteAllLines(file,[Left.ToString(),Top.ToString()]);}catch{}
        }
        base.OnMouseUp(e);
    }
    internal void SetData(UsageSnapshot s){data=s;Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.ScaleTransform(Width/(expanded?165f:44f),Height/134f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel);
        using var label=new Font("Segoe UI",11,FontStyle.Bold,GraphicsUnit.Pixel);
        using var muted=new SolidBrush(Color.FromArgb(171,179,196));
        using var end=new StringFormat{Alignment=StringAlignment.Far};
        var track=Color.FromArgb(66,73,89);
        void Line(Color color,float x,float y,float dx,float dy,float width){
            using var pen=new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawLine(pen,x,y,x+dx,y+dy);
        }
        void Draw(int i,LimitReading l,Color c){
            var n=l.RemainingPercent;
            float f=Math.Clamp(n??0,0,100)/100f;
            if(n<=20)c=Color.Salmon;
            if(!expanded){
                int x=15+i*14;
                Line(track,x,100,0,-88,4);
                if(f>0)Line(c,x,100,0,-88*f,4);
                if(n==null)Line(Color.Gray,x,55,0,2,4);
                return;
            }
            int y=13+i*66;
            g.DrawString(i==0?"5H":"7D",label,muted,12,y+3);
            g.DrawString(n.HasValue?$"{n}%":"--",font,Brushes.White,151,y,end);
            Line(track,15,y+28,135,0,3);
            if(f>0)Line(c,15,y+28,135*f,0,3);
        }
        Draw(0,data.FiveHour,Color.FromArgb(97,224,188));
        Draw(1,data.Weekly,Color.FromArgb(175,167,255));
        var (text,urgent)=Countdown(data.FiveHour.ResetsAt-DateTimeOffset.UtcNow,expanded);
        using var brush=new SolidBrush(urgent?Color.FromArgb(255,191,117):Color.FromArgb(97,224,188));
        using var timerFont=new Font("Microsoft YaHei UI",expanded?11:11.5f,FontStyle.Bold,GraphicsUnit.Pixel);
        using var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        g.DrawString(text,timerFont,brush,expanded?82:22,expanded?58:116,center);
    }
}
