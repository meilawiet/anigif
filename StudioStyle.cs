using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Style
{
    public static readonly Color Paper=Color.FromArgb(255,250,242), Stage=Color.FromArgb(248,234,218),
        Surface=Color.FromArgb(248,234,218), Ink=Color.FromArgb(83,51,57), Muted=Color.FromArgb(121,81,78),
        Accent=Color.FromArgb(172,55,65), Edge=Color.FromArgb(204,170,153);
    public static GraphicsPath Round(Rectangle r,int radius)
    {
        var path=new GraphicsPath();
        int d=Math.Max(1,Math.Min(Math.Min(r.Width,r.Height),radius*2));
        path.AddArc(r.Left,r.Top,d,d,180,90); path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure(); return path;
    }
    public static void Clip(Control c,int radius)
    {
        if(c.Width<2 || c.Height<2) return;
        using(var p=Round(c.ClientRectangle,radius)) c.Region=new Region(p);
    }
    public static Button Action(string title,bool primary) { return new MoonButton(title,primary); }
    public static Label Label(string text,float pt,bool bold)
    {
        return new Label { Text=text, Dock=DockStyle.Fill, AutoEllipsis=true, Margin=Padding.Empty,
            TextAlign=ContentAlignment.MiddleLeft,ForeColor=bold?Ink:Muted,
            Font=new Font("Microsoft YaHei UI",pt,bold?FontStyle.Bold:FontStyle.Regular) };
    }
    public static TableLayoutPanel Grid(){return new TableLayoutPanel{Dock=DockStyle.Fill,Margin=Padding.Empty,Padding=Padding.Empty};}
    public static void Rows(TableLayoutPanel t,params int[] values)
    {
        t.RowCount=values.Length;
        foreach(int v in values)t.RowStyles.Add(v==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,v));
    }
    public static void Columns(TableLayoutPanel t,params int[] values)
    {
        t.ColumnCount=values.Length;
        foreach(int v in values)t.ColumnStyles.Add(v==0?new ColumnStyle(SizeType.Percent,100):new ColumnStyle(SizeType.Absolute,v));
    }
}
internal sealed class MoonButton : Button
{
    bool primary,hover;
    public bool Marked {set{primary=value;Invalidate();}}
    public MoonButton(string text,bool accent)
    {
        primary=accent; Text=text; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        Size=new Size(96,35); Margin=new Padding(2); Cursor=Cursors.Hand;
        SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var r=ClientRectangle;r.Inflate(-1,-1);if(r.Width<3||r.Height<3)return;
        var g=e.Graphics;g.Clear(Parent==null?Style.Paper:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
        var bg=!Enabled?Style.Surface:primary?(hover?Color.FromArgb(145,39,49):Style.Accent):(hover?Color.FromArgb(241,209,192):Style.Surface);
        using(var shape=Style.Round(r,Text=="重置剪辑"?10:r.Height/2))
        using(var brush=new SolidBrush(bg)){g.FillPath(brush,shape);if(Focused && ShowFocusCues)using(var p=new Pen(Style.Ink,2))g.DrawPath(p,shape);}
        var fg=!Enabled?Color.FromArgb(148,112,104):primary?Style.Paper:Style.Ink;
        if(Text=="重置剪辑")fg=Style.Accent;
        string display=Text=="播放"?"▶":Text=="暂停"?"Ⅱ":Text=="上一帧"?"◀":Text=="下一帧"?"▶":Text;
        TextRenderer.DrawText(g,display,Font,r,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }
}
internal sealed class RailSlider : Control
{
    int min=1,max=1,current=1;
    public int Minimum {get{return min;}set{min=value;max=Math.Max(max,min);Value=current;Invalidate();}}
    public int Maximum {get{return max;}set{max=Math.Max(min,value);Value=current;Invalidate();}}
    public int Value {get{return current;}set{current=Math.Max(min,Math.Min(max,value));AccessibleDescription=current.ToString();Invalidate();}}
    public event EventHandler Scroll;
    public RailSlider(){DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;ResizeRedraw=true;}
    void UserValue(int v){Value=v;if(Scroll!=null)Scroll(this,EventArgs.Empty);}
    void Seek(int x){UserValue(min+(int)Math.Round((double)(max-min)*(x-8)/Math.Max(1,Width-16)));}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Seek(e.X);}}
    protected override void OnMouseMove(MouseEventArgs e){if(Capture)Seek(e.X);}
    protected override void OnMouseUp(MouseEventArgs e){Capture=false;base.OnMouseUp(e);}
    protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Home||k==Keys.End||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left)UserValue(Value-1);else if(e.KeyCode==Keys.Right)UserValue(Value+1);else if(e.KeyCode==Keys.Home)UserValue(min);else if(e.KeyCode==Keys.End)UserValue(max);base.OnKeyDown(e);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.Clear(Parent==null?Style.Paper:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;int y=Height/2;
        int x=8+(int)((long)(Width-16)*(current-min)/Math.Max(1,max-min));
        using(var p=new Pen(Style.Edge,3))g.DrawLine(p,8,y,Math.Max(8,Width-8),y);
        using(var b=new SolidBrush(Enabled?Style.Accent:Style.Edge))using(var p=new Pen(b,3)){g.DrawLine(p,8,y,x,y);g.FillEllipse(b,x-5,y-5,10,10);}
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Style.Ink,BackColor);
    }
}
// Keep native editing, keyboard navigation, IME and the speed menu inside
// a single rounded surface. Only the focused frame field needs steppers.
internal sealed class EditorField : Panel
{
    readonly Control input;
    readonly ComboBox combo;
    readonly NumericUpDown number;
    readonly TextBox textInput;
    int Inset { get { return Math.Max(8,Font.Height/2); } }

    public EditorField(Control editor,string label)
    {
        DoubleBuffered=true;
        ResizeRedraw=true;
        BackColor=Style.Paper;
        input=editor;
        input.AccessibleName=label;
        input.BackColor=Style.Surface;
        input.ForeColor=Style.Ink;
        input.Margin=Padding.Empty;
        combo=editor as ComboBox;
        number=editor as NumericUpDown;
        textInput=editor as TextBox;
        if(number!=null){
            number.BorderStyle=BorderStyle.None;
            number.TextAlign=HorizontalAlignment.Left;
        }
        if(textInput!=null){
            textInput.BorderStyle=BorderStyle.None;
            textInput.TextChanged+=delegate{UpdateSurface();};
        }
        if(combo!=null){
            combo.DrawMode=DrawMode.OwnerDrawFixed;
            combo.DrawItem+=DrawOption;
            combo.SelectedIndexChanged+=delegate{Invalidate();};
        }
        input.EnabledChanged+=delegate{UpdateSurface();};
        input.Enter+=delegate{UpdateSurface();};
        input.Leave+=delegate{UpdateSurface();};
        input.GotFocus+=delegate{UpdateSurface();};
        input.LostFocus+=delegate{UpdateSurface();};
        Controls.Add(input);
        Cursor=combo!=null?Cursors.Hand:Cursors.IBeam;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateSurface();
    }
    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateSurface();
    }
    void UpdateSurface()
    {
        if(input==null || input.IsDisposed || Width<4 || Height<4)return;
        int pad=Inset;
        if(combo!=null)combo.ItemHeight=Font.Height+3;
        input.Width=Math.Max(1,Width-2*pad);
        input.Location=new Point(pad,(Height-input.Height)/2);
        var clip=new Rectangle(0,0,input.Width,input.Height);
        if(!input.Enabled || (textInput!=null && textInput.TextLength==0 && !textInput.Focused))
            clip=Rectangle.Empty;
        else if(combo!=null)
            clip=Rectangle.FromLTRB(3,3,Math.Max(4,combo.Width-SystemInformation.VerticalScrollBarWidth-4),combo.Height-3);
        else if(number!=null && !number.ContainsFocus)
            clip.Width=Math.Max(1,number.Width-SystemInformation.VerticalScrollBarWidth-3);
        input.Region=new Region(clip);
        Invalidate();
    }
    void DrawOption(object sender,DrawItemEventArgs e)
    {
        if(e.Index<0)return;
        bool selected=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
        using(var brush=new SolidBrush(selected?Style.Accent:Style.Surface))
            e.Graphics.FillRectangle(brush,e.Bounds);
        TextRenderer.DrawText(e.Graphics,combo.Items[e.Index].ToString(),Font,e.Bounds,
            selected?Style.Paper:Style.Ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(!input.Enabled || e.Button!=MouseButtons.Left)return;
        input.Focus();
        if(combo!=null)combo.DroppedDown=true;
        if(number!=null)number.Select(0,number.Text.Length);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var bounds=ClientRectangle;
        bounds.Inflate(-1,-1);
        if(bounds.Width<2||bounds.Height<2)return;
        using(var path=Style.Round(bounds,Inset))
        using(var fill=new SolidBrush(Style.Surface)){
            g.FillPath(fill,path);
            if(input.ContainsFocus)using(var pen=new Pen(Style.Accent,1.4f))g.DrawPath(pen,path);
        }
        bool placeholder=textInput!=null && textInput.TextLength==0 && !textInput.Focused;
        if(!input.Enabled || placeholder){
            string value=placeholder?"在这里输入字幕":input.Text;
            var content=Rectangle.Inflate(ClientRectangle,-Inset,0);
            TextRenderer.DrawText(g,value,Font,content,placeholder?Style.Muted:Style.Ink,
                TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
        }
        if(combo!=null){
            int x=Width-Inset-5,y=Height/2;
            using(var pen=new Pen(Style.Ink,2)){
                pen.LineJoin=LineJoin.Round;
                g.DrawLines(pen,new Point[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
            }
        }
    }
}