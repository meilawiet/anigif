using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;

internal sealed partial class Studio
{
    Cut cut;
    Sequence seq;
    readonly List<Cut> back=new List<Cut>(),forward=new List<Cut>();
    string merge;
    readonly Stopwatch lastChange=new Stopwatch();
    bool Busy {get{return adjusting || cut==null || exporting || recording;}}
    void LoadClip(CapturedFrames source,List<int> timing)
    {
        Stop();
        var old=frames;frames=source;delays=timing;
        cut=new Cut(frames.Count,frames.Size);
        back.Clear();forward.Clear();merge=null;ReleaseImages();
        Cropping(false);ShowTab(0);Ready(true);Sync();
        old.Dispose();
    }
    void SaveStep(string group)
    {
        Stop();
        if(group==null || group!=merge || lastChange.ElapsedMilliseconds>1200){
            back.Add(cut.Copy());
            if(back.Count>64){back.RemoveAt(0);CollectImages();}
        }
        merge=group;lastChange.Restart();
        if(forward.Count!=0){forward.Clear();CollectImages();}
        Actions();
    }
    void Actions()
    {
        bool active=cut!=null && !exporting;
        undo.Enabled=active && back.Count>0;redo.Enabled=active && forward.Count>0;
        rangeTools.Visible=cut!=null && cut.Partial;
        rangeTools.Enabled=active;
        duplicate.Enabled=freeze.Enabled=active;remove.Enabled=active && cut.End>cut.Start;
    }
    void History(List<Cut> from,List<Cut> to)
    {
        if(Busy || from.Count==0)return;
        Stop();merge=null;to.Add(cut.Copy());cut=from[from.Count-1];from.RemoveAt(from.Count-1);
        Cropping(false);Sync();
    }
    void ApplySelection(bool keep)
    {
        if(Busy || !cut.Partial)return;
        Cropping(false);SaveStep(null);
        cut.ApplyRange(keep);
        Sync();scrub.Focus();
    }
    void Splice(bool copy)
    {
        if(Busy || (!copy && cut.Start==cut.End))return;
        SaveStep(null);cut.Splice(copy);Sync();
    }
    void Sync()
    {
        adjusting=true;
        first.Maximum=last.Maximum=cut.Cells.Length;
        first.Value=cut.Start;last.Value=cut.End;speed.SelectedIndex=cut.Speed;
        filter.SelectedIndex=cut.Filter;
        mode.SelectedIndex=cut.Mode;ratio.SelectedIndex=cut.Ratio;
        ((MoonButton)mirror).Marked=cut.Mirror;
        for(int i=0;i<effects.Count;i++)((MoonButton)effects[i]).Marked=cut.Effect==i;
        fxHint.Text=fxInfo[cut.Effect];
        mode.Enabled=cut.Effect!=3 && cut.Effect!=4;
        if(!mode.Enabled)mode.SelectedIndex=cut.Effect==3?2:3;
        scrub.Minimum=1;scrub.Maximum=cut.End;scrub.Minimum=cut.Start;
        zoom.Value=cut.Zoom;shake.Value=cut.Shake;lines.Value=cut.Lines;lineColor.SelectedIndex=cut.LineColor;
        clearLoop.Enabled=!cut.Motion.IsEmpty;
        SyncLayers();SyncTitles();adjusting=false;
        ResetStrip();Rebuild();
    }
    void SyncTitles()
    {
        bool was=adjusting;adjusting=true;
        if(titleList.Items.Count!=cut.Titles.Count){
            titleList.Items.Clear();
            for(int i=0;i<cut.Titles.Count;i++)titleList.Items.Add("字幕 "+(i+1));
        }
        titleList.SelectedIndex=cut.Selected;
        var t=cut.Active;
        if(caption.Text!=t.Text)caption.Text=t.Text;
        fontSize.Value=t.Size;theme.SelectedIndex=t.Style;
        titleFrom.Maximum=titleTo.Maximum=cut.Cells.Length;
        titleFrom.Value=t.From;titleTo.Value=t.To;
        adjusting=was;
    }
    void ShowTitle()
    {
        var t=cut.Active;
        if(cut.Current<t.From || cut.Current>t.To)Seek(t.From);
        canvas.Invalidate();film.Invalidate();
    }
    void TitleRange(bool start)
    {
        if(Busy)return;
        SaveStep((start?"from":"to")+cut.Selected);
        var t=cut.Active;
        if(start){t.From=(int)titleFrom.Value;t.To=Math.Max(t.To,t.From);}
        else{t.To=(int)titleTo.Value;t.From=Math.Min(t.From,t.To);}
        SyncTitles();Seek(start?t.From:t.To);
    }
    void Trim(bool left)
    {
        if(Busy)return;
        SaveStep(left?"start":"end");
        if(left){cut.Start=(int)first.Value;cut.End=Math.Max(cut.Start,cut.End);}
        else{cut.End=(int)last.Value;cut.Start=Math.Min(cut.End,cut.Start);}
        cut.Current=left?cut.Start:cut.End;
        adjusting=true;first.Value=cut.Start;last.Value=cut.End;
        scrub.Minimum=1;scrub.Maximum=cut.End;scrub.Minimum=cut.Start;
        adjusting=false;Rebuild();
    }
    void Rebuild()
    {
        seq=new Sequence(cut,delays,speeds[cut.Speed]);Actions();RefreshView();
    }
    void Seek(int index)
    {
        Stop();cut.Current=Math.Max(cut.Start,Math.Min(cut.End,index));
        seq.Seek(cut.Current);RefreshView();
    }
    void PlayFromStart()
    {
        seq.Position=0;StartPlayback();
    }
    void StartPlayback()
    {
        Cropping(false);playing=true;play.Text="暂停";merge=null;RefreshView();StepTimer();
    }
    void StepTimer(){timer.Interval=seq.Now.Ms;timer.Start();}
    void Ready(bool yes)
    {
        foreach(Control ctrl in new Control[]{stack,scrub,play,save,previous,nextFrame})ctrl.Enabled=yes;
        import.Enabled=record.Enabled=!exporting;Actions();
    }
    void RefreshView()
    {
        canvas.Invalidate();film.Invalidate();
        if(cut==null){frameCount.Text="0 帧";status.Text="选区录制，或拖入 GIF、视频和图片序列";return;}
        var step=seq.Now;
        scrub.Value=cut.Current=step.Index;
        adjusting=true;hold.Value=cut.Cells[step.Index-1].Hold;adjusting=false;
        timeNow.Text=(step.At/1000.0).ToString("0.00")+" 秒";
        timeEnd.Text=(seq.Duration/1000.0).ToString("0.00")+" 秒";
        frameCount.Text=cut.Partial?"选中 "+(cut.End-cut.Start+1)+" 帧":seq.Steps.Count+" 帧";
        cropHint.Text=string.Format("{0} × {1} px",cut.OutputSize.Width,cut.OutputSize.Height)+(cut.Motion.IsEmpty?"":"    ·    局部循环中");
        status.Text=string.Format("第 {0} / {1} 帧     ·     {2} × {3}     ·     选段 {4:0.00} 秒",cut.Current,cut.Cells.Length,cut.OutputSize.Width,cut.OutputSize.Height,seq.Duration/1000.0)
            +(cut.Effect==0?"":"     ·     "+effectNames[cut.Effect]);
    }

    bool cropping;
    Point anchor;
    Rectangle initial;
    PointF oldTitle;
    int gesture;
    readonly List<RectangleF> boxes=new List<RectangleF>();
    void Cropping(bool value)
    {
        if(selectingLoop)LoopMode(false);
        if(value)Stop();
        cropping=value;crop.Text=value?"完成裁剪":"调整裁剪";
        ((MoonButton)crop).Marked=value;canvas.Cursor=value?Cursors.Cross:Cursors.Default;
        canvas.Invalidate();
    }
    Rectangle FitCrop(Rectangle r)
    {
        if(cut.Ratio==0)return r;
        double aspect=new[]{1,1,4.0/3,16.0/9,9.0/16}[cut.Ratio];
        int w=Math.Max(1,Math.Min(r.Width,(int)Math.Round(r.Height*aspect)));
        int h=Math.Max(1,Math.Min(r.Height,(int)Math.Round(r.Width/aspect)));
        return new Rectangle(r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
    }
    Rectangle Viewport(Size s)
    {
        double scale=Math.Min((double)canvas.Width/s.Width,(double)canvas.Height/s.Height);
        int w=Math.Max(1,(int)Math.Round(s.Width*scale)),h=Math.Max(1,(int)Math.Round(s.Height*scale));
        return new Rectangle((canvas.Width-w)/2,(canvas.Height-h)/2,w,h);
    }
    Point ImagePoint(Point p)
    {
        Size s=cropping||selectingLoop?frames.Size:cut.OutputSize;
        var view=Viewport(s);
        return new Point(Math.Max(0,Math.Min(s.Width,(int)((long)(p.X-view.X)*s.Width/view.Width))),
            Math.Max(0,Math.Min(s.Height,(int)((long)(p.Y-view.Y)*s.Height/view.Height))));
    }
    void CanvasDown(object sender,MouseEventArgs e)
    {
        if(Busy || e.Button!=MouseButtons.Left)return;
        scrub.Focus();Stop();merge=null;anchor=ImagePoint(e.Location);
        if(selectingLoop)gesture=4;
        else if(OnStickers){
            int i=HitSticker(anchor);
            if(i<0)return;
            cut.StickerIndex=i;SyncLayers();film.Invalidate();
            oldTitle=new PointF(cut.Sticker.X,cut.Sticker.Y);gesture=5;
        }else if(cropping){
            initial=cut.Crop;
            gesture=initial.Size!=frames.Size && initial.Contains(anchor) && (ModifierKeys&Keys.Shift)==0?1:2;
        }else if(tabIndex==2){
            int i=boxes.FindLastIndex(r=>r.Contains(anchor));
            if(i<0 || i>=cut.Titles.Count)return;
            cut.Selected=i;SyncTitles();
            oldTitle=new PointF(cut.Active.X,cut.Active.Y);gesture=3;
        }
        if(gesture>0)canvas.Capture=true;
    }
    void CanvasMove(object sender,MouseEventArgs e)
    {
        if(Busy)return;
        var p=ImagePoint(e.Location);
        if(gesture==0 || !canvas.Capture){
            canvas.Cursor=cropping||selectingLoop?Cursors.Cross:
                (OnStickers && HitSticker(p)>=0 || tabIndex==2 && boxes.Exists(r=>r.Contains(p)))?Cursors.SizeAll:Cursors.Default;return;
        }
        int dx=p.X-anchor.X,dy=p.Y-anchor.Y;
        if(gesture==4){
            if(Math.Abs(dx)<3 || Math.Abs(dy)<3)return;
            if(merge!="loop"){SaveStep("loop");cut.StillSource=cut.Cells[cut.Current-1].Source;}
            cut.Motion=new Rectangle(Math.Min(anchor.X,p.X),Math.Min(anchor.Y,p.Y),Math.Abs(dx),Math.Abs(dy));
            clearLoop.Enabled=true;
        }else if(gesture==5){
            if(merge!="moveSticker")SaveStep("moveSticker");
            cut.Sticker.X=Math.Min(1,Math.Max(0,oldTitle.X+(float)dx/cut.OutputSize.Width));
            cut.Sticker.Y=Math.Min(1,Math.Max(0,oldTitle.Y+(float)dy/cut.OutputSize.Height));
        }else if(gesture==3){
            if(merge!="moveText")SaveStep("moveText");
            cut.Active.X=Math.Min(1,Math.Max(0,oldTitle.X+(float)dx/cut.OutputSize.Width));
            cut.Active.Y=Math.Min(1,Math.Max(0,oldTitle.Y+(float)dy/cut.OutputSize.Height));
        }else{
            Rectangle next;
            if(gesture==1)next=new Rectangle(Math.Max(0,Math.Min(frames.Size.Width-initial.Width,initial.X+dx)),
                Math.Max(0,Math.Min(frames.Size.Height-initial.Height,initial.Y+dy)),initial.Width,initial.Height);
            else{
                next=FitCrop(new Rectangle(Math.Min(anchor.X,p.X),Math.Min(anchor.Y,p.Y),Math.Abs(dx),Math.Abs(dy)));
                if(next.Width<4 || next.Height<4)return;
            }
            if(merge!="crop")SaveStep("crop");
            cut.Crop=next;
        }
        RefreshView();
    }
    void DrawPreview(Graphics g)
    {
        boxes.Clear();
        var v=Viewport(cropping||selectingLoop?frames.Size:cut.OutputSize);
        using(var image=cropping||selectingLoop?frames.Read(cut.Cells[cut.Current-1].Source):Renderer.Draw(frames,cut,seq.Now,cut.OutputSize,boxes)){
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.DrawImage(image,v);
        }
        if(cropping || selectingLoop){
            var r=selectingLoop?cut.Motion:cut.Crop;
            if(r.IsEmpty)return;float x=(float)v.Width/frames.Size.Width,y=(float)v.Height/frames.Size.Height;
            var area=new RectangleF(v.X+r.X*x,v.Y+r.Y*y,r.Width*x,r.Height*y);
            using(var mask=new Region(v))using(var dim=new SolidBrush(Color.FromArgb(155,35,18,21))){
                mask.Exclude(area);g.FillRegion(dim,mask);
            }
            g.DrawRectangle(Pens.White,area.X,area.Y,Math.Max(0,area.Width-1),Math.Max(0,area.Height-1));
        }
    }
}