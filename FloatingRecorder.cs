using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class BerryOrb : Button
{
    public bool Dragged;
    public BerryOrb()
    {
        Text="草莓悬浮球"; AccessibleName="草莓悬浮球，单击展开或收起，拖动可移动";
        Cursor=Cursors.Hand; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnClick(EventArgs e){if(!Dragged)base.OnClick(e);Dragged=false;}
    readonly Bitmap berry=new Bitmap(typeof(BerryOrb).Assembly.GetManifestResourceStream("Berry.png"));
    protected override void Dispose(bool disposing){if(disposing)berry.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.Clear(Style.Paper);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(berry,ClientRectangle);
        using(var edge=new Pen(Focused?Style.Accent:Style.Ink,2))g.DrawEllipse(edge,1,1,Width-3,Height-3);
    }
}

internal sealed partial class FloatingRecorder : Form
{
    public readonly Button Record=Style.Action("开始录制",true),Open=Style.Action("编辑器",false);
    public readonly RailSlider Seconds=new RailSlider{Minimum=1,Maximum=15,Value=4,AccessibleName="录制时长"},
        Fps=new RailSlider{Minimum=2,Maximum=24,Value=12,AccessibleName="帧率"};
    public readonly CheckBox Manual=new ModeSwitch();
    readonly BerryOrb orb=new BerryOrb();
    readonly TableLayoutPanel sheet=Style.Grid(),commands=Style.Grid();
    bool compact;
    readonly Label secondsLabel=Style.Label("",10,false),fpsLabel=Style.Label("",10,false);
    Point anchor,mouseStart,dragStart;
    bool positioned,expanded,tracking;
    public FloatingRecorder()
    {
        Text="AniGif 悬浮录制";Font=new Font("Microsoft YaHei UI",10);ForeColor=Style.Ink;
        BackColor=Style.Paper;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        TopMost=true;ShowInTaskbar=false;KeyPreview=true;
        sheet.Dock=DockStyle.None;sheet.Padding=new Padding(14,7,14,9);sheet.BackColor=Style.Paper;
        Style.Rows(sheet,26,23,24,23,24,0);Style.Columns(sheet,0);
        Seconds.BackColor=Fps.BackColor=sheet.BackColor;Seconds.Dock=Fps.Dock=DockStyle.Fill;
        sheet.Controls.Add(Manual,0,0);sheet.Controls.Add(secondsLabel,0,1);sheet.Controls.Add(Seconds,0,2);
        sheet.Controls.Add(fpsLabel,0,3);sheet.Controls.Add(Fps,0,4);
        Style.Columns(commands,0,71);Style.Rows(commands,0);
        Record.Dock=Open.Dock=DockStyle.Fill;commands.Controls.Add(Record,0,0);commands.Controls.Add(Open,1,0);
        sheet.Controls.Add(commands,0,5);Controls.Add(sheet);Controls.Add(orb);
        orb.Click+=delegate { if(!inSession){expanded=!expanded;Arrange();} };
        orb.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left){tracking=true;orb.Dragged=false;mouseStart=Cursor.Position;dragStart=anchor;}};
        orb.MouseMove+=delegate {
            if(!tracking||Control.MouseButtons!=MouseButtons.Left)return;
            var p=Cursor.Position;int dx=p.X-mouseStart.X,dy=p.Y-mouseStart.Y;
            if(!orb.Dragged && Math.Abs(dx)+Math.Abs(dy)<SystemInformation.DragSize.Width)return;
            orb.Dragged=true;anchor=new Point(dragStart.X+dx,dragStart.Y+dy);Arrange();
        };
        orb.MouseUp+=delegate{tracking=false;};
        orb.KeyDown+=delegate{orb.Dragged=false;};
        KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Escape && expanded){if(inSession){if(sessionEscape!=null)sessionEscape();}else{expanded=false;Arrange();orb.Focus();}e.Handled=true;}};
        Seconds.Scroll+=delegate{UpdateLabels();};Fps.Scroll+=delegate{UpdateLabels();};
    }
    public void UpdateLabels(){secondsLabel.Text=Manual.Checked?"点击结束录制时停止":"定时时长     "+Seconds.Value+" 秒";fpsLabel.Text="帧率           "+Fps.Value+" FPS";}
    protected override bool ShowWithoutActivation {get{return true;}}
    static int Clamp(int x,int lo,int hi){return Math.Max(lo,Math.Min(x,hi));}
    void Arrange()
    {
        float scale;using(var g=CreateGraphics())scale=g.DpiX/96f;
        int d=(int)(58*scale),w=(int)(222*scale),h=(int)((compact?66:185)*scale),gap=(int)(6*scale);
        var area=Screen.FromPoint(new Point(anchor.X+d/2,anchor.Y+d/2)).WorkingArea;
        anchor=new Point(Clamp(anchor.X,area.Left,area.Right-d),Clamp(anchor.Y,area.Top,area.Bottom-d));
        var circle=new Rectangle(anchor,new Size(d,d));
        int panelY=anchor.Y+d+gap+h<=area.Bottom?anchor.Y+d+gap:anchor.Y-h-gap;
        var panel=new Rectangle(Clamp(circle.Right-w,area.Left,area.Right-w),Clamp(panelY,area.Top,area.Bottom-h),w,h);
        var all=expanded?Rectangle.Union(circle,panel):circle;
        circle.Offset(-all.X,-all.Y);panel.Offset(-all.X,-all.Y);
        SuspendLayout();Bounds=all;orb.Bounds=circle;sheet.Visible=expanded;
        if(expanded){
            sheet.RowStyles[0].Height=compact?0:(int)(26*scale);
            commands.ColumnStyles[1].Width=compact?0:(int)(71*scale);
            for(int i=1;i<=4;i++)sheet.RowStyles[i].Height=compact?(i==1?(int)(22*scale):0):(int)((i%2==1?23:24)*scale);
            sheet.Padding=compact?new Padding(10,2,10,3):new Padding(14,7,14,9);
            sheet.Bounds=panel;Style.Clip(sheet,(int)(20*scale));}
        using(var path=new GraphicsPath()){
            path.AddEllipse(circle);var region=new Region(path);
            if(expanded)using(var rounded=Style.Round(panel,(int)(20*scale)))region.Union(rounded);
            Region=region;
        }
        ResumeLayout();Invalidate(true);
    }
    public void Reveal(Rectangle editor)
    {
        if(!positioned){var a=Screen.FromRectangle(editor).WorkingArea;anchor=new Point(a.Right-99,a.Bottom-99);positioned=true;}
        expanded=false;UpdateLabels();Arrange();Show();
    }
}