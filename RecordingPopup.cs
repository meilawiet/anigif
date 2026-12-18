using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class ModeSwitch : CheckBox
{
    public ModeSwitch()
    {
        Text="手动结束";Dock=DockStyle.Fill;Margin=Padding.Empty;
        Cursor=Cursors.Hand;DoubleBuffered=true;FlatStyle=FlatStyle.Flat;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.Clear(Style.Paper);g.SmoothingMode=SmoothingMode.AntiAlias;
        int h=Math.Max(8,Math.Min(Height-4,Font.Height)),w=h*2;
        var track=new Rectangle(1,(Height-h)/2,w,h);
        using(var path=Style.Round(track,h/2))
        using(var brush=new SolidBrush(Checked?Style.Accent:Style.Edge))g.FillPath(brush,path);
        g.FillEllipse(Brushes.White,track.X+(Checked?w-h:0)+2,track.Y+2,h-4,h-4);
        TextRenderer.DrawText(g,Text,Font,new Rectangle(w+8,0,Math.Max(1,Width-w-8),Height),
            Enabled?Style.Ink:Style.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Style.Ink,Style.Paper);
    }
}
internal sealed class SettingsMenu : ToolStripDropDown
{
    public SettingsMenu()
    {
        Padding=new Padding(2);BackColor=Style.Paper;
        Renderer=new ToolStripProfessionalRenderer{RoundedEdges=false};
    }
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Style.Clip(this,Math.Max(12,Font.Height*3/4));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.Clear(Style.Paper);g.SmoothingMode=SmoothingMode.AntiAlias;
        var r=ClientRectangle;r.Inflate(-1,-1);
        if(r.Width<=1 || r.Height<=1)return;
        using(var outline=Style.Round(r,Math.Max(12,Font.Height*3/4)))
        using(var pen=new Pen(Color.FromArgb(230,203,183)))g.DrawPath(pen,outline);
    }
}
internal sealed partial class Studio
{
    static RailSlider SettingRail(NumericUpDown value,string name)
    {
        var rail=new RailSlider{Minimum=(int)value.Minimum,Maximum=(int)value.Maximum,
            Value=(int)value.Value,AccessibleName=name,BackColor=Style.Paper,Dock=DockStyle.Fill};
        rail.Scroll+=delegate{value.Value=rail.Value;};
        value.ValueChanged+=delegate{rail.Value=(int)value.Value;};
        return rail;
    }
    void RecordingPopup(Button setup,Label hint)
    {
        var panel=Style.Grid();panel.Dock=DockStyle.None;panel.Font=Font;panel.BackColor=Style.Paper;
        var timed=(MoonButton)Style.Action("定时录制",true);
        var manual=(MoonButton)Style.Action("手动结束",false);
        var modes=Row(timed,manual);
        var duration=SettingRail(seconds,"录制时长");
        var rate=SettingRail(fps,"帧率");
        var secLabel=Style.Label("时长",10,false);var fpsLabel=Style.Label("帧率",10,false);
        var secBox=new EditorField(seconds,"时长（秒）"){Dock=DockStyle.Fill};
        var fpsBox=new EditorField(fps,"帧率（FPS）"){Dock=DockStyle.Fill};
        var secUnit=Style.Label("秒",9,false);var fpsUnit=Style.Label("FPS",9,false);
        Style.Columns(panel,50,0,80,34);Style.Rows(panel,44,48,48);
        panel.Controls.Add(modes,0,0);panel.SetColumnSpan(modes,4);
        panel.Controls.Add(secLabel,0,1);panel.Controls.Add(duration,1,1);panel.Controls.Add(secBox,2,1);panel.Controls.Add(secUnit,3,1);
        panel.Controls.Add(fpsLabel,0,2);panel.Controls.Add(rate,1,2);panel.Controls.Add(fpsBox,2,2);panel.Controls.Add(fpsUnit,3,2);
        var popup=new SettingsMenu{Font=Font};
        var host=new ToolStripControlHost(panel){AutoSize=false,Margin=Padding.Empty,Padding=Padding.Empty};
        popup.Items.Add(host);
        FormClosed+=delegate{popup.Dispose();};
        setup.Click+=delegate{
            int u=Font.Height;
            panel.SuspendLayout();
            panel.Padding=new Padding(u*3/4,u/2,u/2,u/2);
            panel.ColumnStyles[0].Width=u*5/2;panel.ColumnStyles[2].Width=u*4;panel.ColumnStyles[3].Width=u*2;
            panel.RowStyles[0].Height=u*2+3;
            panel.RowStyles[1].Height=panel.RowStyles[2].Height=u*2+6;
            host.Size=new Size(u*18,u*7+16);
            panel.ResumeLayout();
            popup.Show(setup,new Point(0,-4),ToolStripDropDownDirection.AboveRight);
        };
        var toggle=floating.Manual;
        manual.Click+=delegate{toggle.Checked=true;};
        timed.Click+=delegate{toggle.Checked=false;};
        Action update=delegate{
            bool hand=toggle.Checked;
            manual.Marked=hand;timed.Marked=!hand;
            seconds.Enabled=duration.Enabled=floating.Seconds.Enabled=!hand;
            secLabel.ForeColor=secUnit.ForeColor=hand?Style.Edge:Style.Muted;
            floating.UpdateLabels();
            hint.Text=(hand?"手动结束":seconds.Value+" 秒")+"   /   "+fps.Value+" FPS";
        };
        toggle.CheckedChanged+=delegate{update();};
        floating.Seconds.Scroll+=delegate{seconds.Value=floating.Seconds.Value;};
        floating.Fps.Scroll+=delegate{fps.Value=floating.Fps.Value;};
        seconds.ValueChanged+=delegate{floating.Seconds.Value=(int)seconds.Value;update();};
        fps.ValueChanged+=delegate{floating.Fps.Value=(int)fps.Value;update();};
        popup.Closing+=delegate{update();};
        update();
    }
}