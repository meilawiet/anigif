using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

internal sealed class TextAction : Button
{
    public bool Selected;
    public TextAction(string name)
    {
        Text=name;Dock=DockStyle.Fill;Cursor=Cursors.Hand;Margin=Padding.Empty;
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint,true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.Clear(Style.Paper);
        Color ink=!Enabled?Style.Edge:Selected || ClientRectangle.Contains(PointToClient(MousePosition))?Style.Accent:Style.Muted;
        using(var f=new Font(Font,Selected?FontStyle.Bold:FontStyle.Regular))
            TextRenderer.DrawText(g,Text,f,ClientRectangle,ink,TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        if(Selected)using(var p=new Pen(Style.Accent,2))g.DrawLine(p,Width/4,Height-3,Width*3/4,Height-3);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
internal sealed partial class Studio
{
    static ComboBox Options(params string[] values)
    {
        var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat};
        c.Items.AddRange(values);c.SelectedIndex=0;return c;
    }
    readonly ComboBox filter=Options("原色","黑白","暖阳","冷调","鲜明");
    readonly ComboBox mode=Options("顺序循环","倒放","往返循环","倒放再正放"),
        ratio=Options("自由裁剪","正方形   1 : 1","横向   4 : 3","宽屏   16 : 9","竖屏   9 : 16"),
        titleList=Options("字幕 1"),theme=Options("电影黑底","白字黑边","明黄黑边","樱粉白边","绯红白边");
    readonly NumericUpDown hold=Number(0,60000,0),titleFrom=Number(1,1,1),titleTo=Number(1,1,1),fontSize=Number(3,40,10);
    readonly TextAction undo=new TextAction("撤销"),redo=new TextAction("重做"),remove=new TextAction("删帧"),
        duplicate=new TextAction("复制帧"),freeze=new TextAction("定格"),dropTitle=new TextAction("删除"),addTitle=new TextAction("新增");
    readonly Button import=Style.Action("导入素材",false),crop=Style.Action("调整裁剪",false),mirror=Style.Action("水平镜像",false);
    readonly Panel stack=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
    readonly List<TextAction> tabs=new List<TextAction>();
    readonly List<Control> pages=new List<Control>();
    readonly List<Button> effects=new List<Button>();
    readonly Label cropHint=Style.Label("",9,false),fxHint=Style.Label("",10,false);
    readonly string[] effectNames={"原片","震惊","无语","疯狂点头","再说一遍","盯"};
    readonly string[] fxInfo={"保留当前剪辑与字幕","突然拉近并抖动，末帧停留 0.65 秒","缓慢推进并褪色，浮现省略号后停顿","加速往返，适合点头或摇头动作","先倒放再正放，结尾停留 0.45 秒","镜头向中心缓慢推进至 1.6 倍"};
    int tabIndex;
    static TableLayoutPanel Row(params Control[] controls)
    {
        var group=Style.Grid();Style.Rows(group,0);Style.Columns(group,new int[controls.Length]);
        for(int i=0;i<controls.Length;i++){controls[i].Dock=DockStyle.Fill;group.Controls.Add(controls[i],i,0);}
        return group;
    }
    void AddPage(string name,int[] heights,params Control[] controls)
    {
        int id=tabs.Count;
        var tab=new TextAction(name);
        tab.Click+=delegate{ShowTab(id);};
        tabs.Add(tab);
        var grid=Style.Grid();Style.Rows(grid,heights);
        for(int i=0;i<controls.Length;i++)grid.Controls.Add(controls[i],0,i);
        stack.Controls.Add(grid);pages.Add(grid);
    }
    void ShowTab(int n)
    {
        tabIndex=n;
        for(int i=0;i<pages.Count;i++){
            tabs[i].Selected=i==n;tabs[i].Invalidate();pages[i].Visible=i==n;
        }
        if(n!=1)Cropping(false);
        if(n==3)SelectSection(0);
        film.Invalidate();
        if(n==2 && !Busy)ShowTitle();
        canvas.Invalidate();
    }
    Control Inspector()
    {
        var panel=Style.Grid();panel.Padding=new Padding(18,0,0,0);
        Style.Rows(panel,39,0);
        speed.DropDownStyle=ComboBoxStyle.DropDownList;speed.FlatStyle=FlatStyle.Flat;
        speed.Items.AddRange(new object[]{"0.5×","0.75×","1×","1.25×","1.5×","2×"});speed.SelectedIndex=2;
        hold.Increment=100;
        reset.Anchor=AnchorStyles.Left;reset.Size=new Size(100,36);
        AddPage("剪辑",new[]{72,72,72,44,0},
            InspectorFields(new[]{"起始帧","结束帧"},first,last),
            InspectorFields(new[]{"播放方式","速度"},mode,speed),
            InspectorFields(new[]{"当前帧额外停留  ·  毫秒"},hold),reset,
            Style.Label("在时间线上选帧，定格可延长停留",9,false));
        var restore=Style.Action("恢复画面",false);
        var rotate=Style.Action("右转 90°",false);
        AddPage("画面",new[]{69,43,43,43,33,0},InspectorFields(new[]{"裁剪比例","滤镜"},ratio,filter),
            Row(crop,mirror),Row(rotate,restore),Row(loop,clearLoop),cropHint,pictureHint);
        rotate.Click+=delegate{SaveStep(null);cut.Turns=(cut.Turns+1)%4;Cropping(false);Sync();};
        filter.SelectedIndexChanged+=delegate{
            if(Busy)return;
            SaveStep(null);cut.Filter=filter.SelectedIndex;Cropping(false);RefreshView();
        };
        caption.MaxLength=160;
        var select=Style.Grid();Style.Columns(select,0,52,52);Style.Rows(select,0);
        select.Controls.Add(new EditorField(titleList,"切换字幕"){Dock=DockStyle.Fill,Margin=Padding.Empty},0,0);
        select.Controls.Add(addTitle,1,0);select.Controls.Add(dropTitle,2,0);
        AddPage("文字",new[]{43,68,68,68,0},select,InspectorFields(new[]{"字幕内容"},caption),
            InspectorFields(new[]{"样式","字号 (%)"},theme,fontSize),
            InspectorFields(new[]{"出现帧","结束帧"},titleFrom,titleTo),Style.Label("拖动画面中的文字调整位置",9,false));
        for(int i=0;i<effectNames.Length;i++){
            int id=i;var b=Style.Action(effectNames[i],false);
            b.Click+=delegate{if(!Busy && cut.Effect!=id){
                SaveStep(null);cut.Effect=id;Sync();PlayFromStart();
            }};
            effects.Add(b);
        }
        AddPage("特效",new[]{0},EffectsPanel());
        panel.Controls.Add(Row(tabs.ToArray()),0,0);panel.Controls.Add(stack,0,1);
        ShowTab(0);
        reset.Click+=delegate{SaveStep(null);cut=new Cut(frames.Count,frames.Size);Sync();};
        restore.Click+=delegate{SaveStep(null);cut.Filter=cut.Turns=cut.Ratio=0;cut.Crop=new Rectangle(Point.Empty,frames.Size);cut.Mirror=false;cut.Motion=Rectangle.Empty;Cropping(false);Sync();};
        mirror.Click+=delegate{SaveStep(null);cut.Mirror=!cut.Mirror;Cropping(false);Sync();};
        crop.Click+=delegate{Cropping(!cropping);};
        ratio.SelectedIndexChanged+=delegate{
            if(Busy)return;
            SaveStep(null);cut.Ratio=ratio.SelectedIndex;
            cut.Crop=FitCrop(new Rectangle(Point.Empty,frames.Size));Cropping(true);Sync();
        };
        first.ValueChanged+=delegate{Trim(true);};last.ValueChanged+=delegate{Trim(false);};
        speed.SelectedIndexChanged+=delegate{if(!Busy){SaveStep(null);cut.Speed=speed.SelectedIndex;Rebuild();}};
        mode.SelectedIndexChanged+=delegate{
            if(!Busy){SaveStep(null);cut.Mode=mode.SelectedIndex;
                cut.Current=cut.Mode==1||cut.Mode==3?cut.End:cut.Start;Sync();}
        };
        hold.ValueChanged+=delegate{if(!Busy){SaveStep("hold"+cut.Current);cut.Hold((int)hold.Value);Rebuild();}};
        undo.Click+=delegate{History(back,forward);};redo.Click+=delegate{History(forward,back);};
        remove.Click+=delegate{Splice(false);};duplicate.Click+=delegate{Splice(true);};
        freeze.Click+=delegate{
            SaveStep(null);cut.Hold(Math.Min(60000,cut.Cells[cut.Current-1].Hold+500));ShowTab(0);Sync();
        };
        addTitle.Click+=delegate{
            SaveStep(null);cut.Selected=cut.Titles.Count;
            cut.Titles.Add(new Title{From=cut.Current,To=cut.End,Style=1,Y=.22f+.14f*((cut.Selected-1)%4)});Sync();caption.Focus();
        };
        dropTitle.Click+=delegate{
            SaveStep(null);cut.Titles.RemoveAt(cut.Selected);
            if(cut.Titles.Count==0)cut.Titles.Add(new Title{From=cut.Start,To=cut.End});
            cut.Selected=Math.Max(0,cut.Selected-1);Sync();
        };
        titleList.SelectedIndexChanged+=delegate{
            if(Busy || titleList.SelectedIndex<0)return;
            Stop();cut.Selected=titleList.SelectedIndex;SyncTitles();ShowTitle();
        };
        caption.TextChanged+=delegate{if(!Busy){SaveStep("text"+cut.Selected);cut.Active.Text=caption.Text;ShowTitle();}};
        theme.SelectedIndexChanged+=delegate{if(!Busy){SaveStep(null);cut.Active.Style=theme.SelectedIndex;ShowTitle();}};
        fontSize.ValueChanged+=delegate{if(!Busy){SaveStep("font"+cut.Selected);cut.Active.Size=(int)fontSize.Value;ShowTitle();}};
        titleFrom.ValueChanged+=delegate{TitleRange(true);};titleTo.ValueChanged+=delegate{TitleRange(false);};
        canvas.MouseDown+=CanvasDown;canvas.MouseMove+=CanvasMove;
        canvas.MouseUp+=delegate{canvas.Capture=false;};
        canvas.MouseCaptureChanged+=delegate{if(!canvas.Capture){gesture=0;merge=null;}};
        return panel;
    }
    readonly TableLayoutPanel rangeTools=Style.Grid();
    Control TimelineCommands()
    {
        var row=Style.Grid();
        Style.Columns(row,96,0,50,64,50,16,50,50,104);Style.Rows(row,0);
        row.Controls.Add(Style.Label("片段时间线",9,true),0,0);
        var keep=Style.Action("仅保留选段",true);
        var drop=new TextAction("删除选段");
        keep.Dock=DockStyle.Fill;keep.Margin=new Padding(0,1,0,1);
        keep.Font=drop.Font=new Font(Font.FontFamily,9);
        Style.Columns(rangeTools,106,85);Style.Rows(rangeTools,0);
        rangeTools.Dock=DockStyle.Left;rangeTools.Width=191;
        rangeTools.Controls.Add(keep,0,0);rangeTools.Controls.Add(drop,1,0);
        rangeTools.Visible=false;row.Controls.Add(rangeTools,1,0);
        keep.Click+=delegate{ApplySelection(true);};
        drop.Click+=delegate{ApplySelection(false);};
        var tips=new ToolTip();
        tips.SetToolTip(keep,"将红框内的片段铺满时间线  (Ctrl+T)");
        tips.SetToolTip(drop,"删除红框内的片段，拼接剩余画面  (Delete)");
        tips.SetToolTip(remove,"只删除当前一帧");
        FormClosed+=delegate{tips.Dispose();};
        row.Controls.Add(remove,2,0);row.Controls.Add(duplicate,3,0);row.Controls.Add(freeze,4,0);
        row.Controls.Add(undo,6,0);row.Controls.Add(redo,7,0);row.Controls.Add(frameCount,8,0);
        frameCount.TextAlign=ContentAlignment.MiddleRight;
        return row;
    }
}