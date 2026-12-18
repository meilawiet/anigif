using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed partial class Studio
{
    readonly Preview film=new Preview();
    readonly Label timeNow=Style.Label("0.00 秒",9,false),timeEnd=Style.Label("0.00 秒",9,false);
    readonly Label frameCount=Style.Label("",9,false);
    readonly Button previous=Style.Action("上一帧",false),nextFrame=Style.Action("下一帧",false);
    readonly Button reset=Style.Action("重置剪辑",false);
    readonly Bitmap cover=new Bitmap(typeof(Studio).Assembly.GetManifestResourceStream("Holo.png"));
    Bitmap strip;
    int dragEnd;

    static TableLayoutPanel InspectorFields(string[] labels,params Control[] inputs)
    {
        var group=Style.Grid();
        Style.Rows(group,25,38,0);
        group.ColumnCount=inputs.Length;
        for(int i=0;i<inputs.Length;i++){
            group.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/inputs.Length));
            var label=Style.Label(labels[i],10,false);
            label.ForeColor=Style.Ink;
            group.Controls.Add(label,i,0);
            var field=new EditorField(inputs[i],labels[i]){
                Dock=DockStyle.Fill,
                Margin=new Padding(i==0?0:5,0,i==inputs.Length-1?0:5,0)
            };
            group.Controls.Add(field,i,1);
        }
        return group;
    }

    void BuildBerryLayout()
    {
        Text="AniGif · 莓果手帐";
        Font=new Font("Microsoft YaHei UI",10);
        BackColor=Style.Paper;
        ForeColor=Style.Ink;
        StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(1024,662);
        MinimumSize=new Size(750,562);
        var page=Style.Grid();
        page.Padding=new Padding(18,13,18,6);
        Style.Rows(page,0,32,63,58,28);
        Controls.Add(page);
        var content=Style.Grid();
        Style.Columns(content,0,278);
        Style.Rows(content,0);
        page.Controls.Add(content,0,0);
        var viewer=Style.Grid();
        Style.Rows(viewer,0,52);
        content.Controls.Add(viewer,0,0);
        canvas.Dock=DockStyle.Fill;
        canvas.Margin=Padding.Empty;
        canvas.BackColor=Style.Stage;
        canvas.Paint+=PaintPreview;
        canvas.Resize+=delegate{Style.Clip(canvas,10);};
        viewer.Controls.Add(canvas,0,0);
        var transport=Style.Grid();
        Style.Columns(transport,72,40,48,40,0,73);
        Style.Rows(transport,0);
        transport.Padding=new Padding(0,5,0,3);
        timeNow.TextAlign=timeEnd.TextAlign=ContentAlignment.MiddleCenter;
        transport.Controls.Add(timeNow,0,0);
        previous.Dock=play.Dock=nextFrame.Dock=DockStyle.Fill;
        transport.Controls.Add(previous,1,0);
        transport.Controls.Add(play,2,0);
        transport.Controls.Add(nextFrame,3,0);
        previous.Click+=delegate{Step(-1);};
        nextFrame.Click+=delegate{Step(1);};
        scrub.BackColor=Style.Paper;
        scrub.Dock=DockStyle.Fill;
        scrub.AccessibleName="逐帧预览";
        scrub.Scroll+=delegate{Seek(scrub.Value);};
        transport.Controls.Add(scrub,4,0);
        transport.Controls.Add(timeEnd,5,0);
        viewer.Controls.Add(transport,0,1);

        content.Controls.Add(Inspector(),1,0);
        page.Controls.Add(TimelineCommands(),0,1);
        film.Dock=DockStyle.Fill;
        film.Margin=new Padding(0,1,0,5);
        film.BackColor=Style.Surface;
        film.Resize+=delegate{ResetStrip();Style.Clip(film,9);};
        film.Paint+=PaintStrip;
        film.MouseDown+=BeginTrim;
        film.MouseMove+=MoveTrim;
        film.MouseUp+=delegate{film.Capture=false;dragEnd=0;merge=null;};
        film.MouseCaptureChanged+=delegate{if(!film.Capture)dragEnd=0;};
        page.Controls.Add(film,0,2);

        var commands=Style.Grid();
        commands.Padding=new Padding(0,6,0,6);
        Style.Columns(commands,117,102,0,105,128);
        Style.Rows(commands,0);
        record.Dock=save.Dock=DockStyle.Fill;
        commands.Controls.Add(record,0,0);
        var setup=Style.Action("录制设置",false);
        setup.Dock=DockStyle.Fill;
        commands.Controls.Add(setup,1,0);
        var hint=Style.Label("",9,false);
        hint.Margin=new Padding(11,0,2,0);
        commands.Controls.Add(hint,2,0);
        import.Dock=DockStyle.Fill;commands.Controls.Add(import,3,0);
        commands.Controls.Add(save,4,0);
        RecordingPopup(setup,hint);
        page.Controls.Add(commands,0,3);
        status.Dock=DockStyle.Fill;
        status.TextAlign=ContentAlignment.MiddleLeft;
        status.ForeColor=Style.Muted;
        status.AutoEllipsis=true;
        page.Controls.Add(status,0,4);
    }

    void Step(int direction)
    {
        Seek(cut.Current+direction);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key)
    {
        if(!Busy && key==(Keys.Control|Keys.Z)){History(back,forward);return true;}
        if(!Busy && key==(Keys.Control|Keys.Y)){History(forward,back);return true;}
        if(import.Enabled && !recording && key==(Keys.Control|Keys.O)){import.PerformClick();return true;}
        if(!Busy && !caption.Focused &&
            !speed.Focused && !mode.Focused && !filter.Focused && !ratio.Focused && !titleList.Focused && !theme.Focused &&
            !lineColor.Focused && !layers.Focused && !scale.ContainsFocus && !opacity.ContainsFocus &&
            !stickerStart.ContainsFocus && !stickerEnd.ContainsFocus && !zoom.ContainsFocus && !shake.ContainsFocus && !lines.ContainsFocus &&
            !first.ContainsFocus && !last.ContainsFocus && !titleFrom.ContainsFocus && !titleTo.ContainsFocus && !hold.ContainsFocus && !fontSize.ContainsFocus){
            if(key==(Keys.Control|Keys.T)){ApplySelection(true);return true;}
            if(key==Keys.Delete){if(cut.Partial)ApplySelection(false);else Splice(false);return true;}
            if(key==Keys.Space){play.PerformClick();return true;}
            if(key==Keys.Left || key==Keys.Right){Step(key==Keys.Left?-1:1);return true;}
        }
        return base.ProcessCmdKey(ref msg,key);
    }
    int HitEnd(int x)
    {
        double scale=(double)film.Width/cut.Cells.Length;
        double left=Math.Abs(x-((int)first.Value-1)*scale);
        double right=Math.Abs(x-(int)last.Value*scale);
        if(Math.Min(left,right)>Math.Max(14,film.Height/4))return 0;
        return left<right?-1:1;
    }
    void BeginTrim(object sender,MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left || !play.Enabled)return;
        scrub.Focus();Stop();merge=null;
        dragEnd=HitEnd(e.X);
        film.Capture=true;
        if(dragEnd==0)MoveTrim(sender,e);
    }
    void MoveTrim(object sender,MouseEventArgs e)
    {
        if(!play.Enabled)return;
        film.Cursor=HitEnd(e.X)==0?Cursors.Hand:Cursors.SizeWE;
        if(!film.Capture)return;
        double at=(double)e.X*cut.Cells.Length/Math.Max(1,film.Width);
        int index=dragEnd==0?(int)Math.Floor(at):(int)Math.Round(at);
        if(dragEnd<0)first.Value=Math.Max(1,Math.Min((int)last.Value,index+1));
        else if(dragEnd>0)last.Value=Math.Max((int)first.Value,Math.Min(cut.Cells.Length,index));
        else Seek(index+1);
    }
    void ResetStrip(){if(strip!=null){strip.Dispose();strip=null;}film.Invalidate();}
    void PaintStrip(object sender,PaintEventArgs e)
    {
        if(film.Width<4||film.Height<4)return;
        if(cut==null){
            using(var pen=new Pen(Style.Edge)){for(int x=16;x<film.Width;x+=12){int h=x%48==16?8:4;e.Graphics.DrawLine(pen,x,film.Height/2-h/2,x,film.Height/2+h/2);}}
            return;
        }
        if(strip==null){
            strip=new Bitmap(film.Width,film.Height);
            using(var g=Graphics.FromImage(strip)){
                int cols=Math.Max(1,Math.Min(cut.Cells.Length,film.Width/75));
                for(int j=0;j<cols;j++){
                    int x=j*film.Width/cols,w=(j+1)*film.Width/cols-x;
                    using(var img=frames.Read(cut.Cells[(int)((long)j*(cut.Cells.Length-1)/Math.Max(1,cols-1))].Source)){
                        float z=Math.Max((float)w/img.Width,(float)film.Height/img.Height);
                        float sw=w/z,sh=film.Height/z;
                        g.DrawImage(img,new Rectangle(x,0,w,film.Height),(img.Width-sw)/2,(img.Height-sh)/2,sw,sh,GraphicsUnit.Pixel);
                    }
                }
            }
        }
        e.Graphics.DrawImageUnscaled(strip,0,0);
        int a=(int)((long)(first.Value-1)*film.Width/cut.Cells.Length),b=(int)((long)last.Value*film.Width/cut.Cells.Length);
        using(var dim=new SolidBrush(Color.FromArgb(176,Style.Stage))){e.Graphics.FillRectangle(dim,0,0,a,film.Height);e.Graphics.FillRectangle(dim,b,0,film.Width-b,film.Height);}
        using(var p=new Pen(Style.Accent,3))
        using(var brush=new SolidBrush(Style.Accent)){
            e.Graphics.DrawRectangle(p,a,1,Math.Max(1,b-a-1),film.Height-3);
            int width=Math.Min(Math.Max(10,film.Height/5),Math.Max(2,(b-a)/3));
            foreach(int x in new[]{Math.Min(film.Width-width,a),Math.Max(0,b-width)}){
                e.Graphics.FillRectangle(brush,x,0,width,film.Height);
                e.Graphics.DrawLine(Pens.White,x+width/2,film.Height/3,x+width/2,film.Height*2/3);
            }
        }
        SpanLayer range=tabIndex==2?(SpanLayer)cut.Active:OnStickers?cut.Sticker:null;
        if(range!=null){
            using(var bar=new SolidBrush(Style.Accent))
                e.Graphics.FillRectangle(bar,(float)(range.From-1)*film.Width/cut.Cells.Length,film.Height-7,
                    Math.Max(1,(float)(range.To-range.From+1)*film.Width/cut.Cells.Length),5);
        }
        int head=(int)((2L*scrub.Value-1)*film.Width/(2L*cut.Cells.Length));
        e.Graphics.DrawLine(Pens.White,head,0,head,film.Height);
    }
}