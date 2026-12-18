using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;

internal sealed partial class Studio
{
    readonly Button loop=Style.Action("局部循环",false),clearLoop=Style.Action("移除循环",false);
    readonly Label pictureHint=Style.Label("拖动框内平移，按住 Shift 重新框选",9,false);
    readonly NumericUpDown zoom=Number(100,300,100),shake=Number(0,10,0),lines=Number(0,10,0);
    readonly ComboBox lineColor=Options("雪白","墨黑","琥珀");
    readonly ComboBox layers=Options("暂无贴纸");
    readonly NumericUpDown scale=Number(5,100,28),opacity=Number(1,100,100),
        stickerStart=Number(1,1,1),stickerEnd=Number(1,1,1);
    readonly TextAction deleteLayer=new TextAction("移除");
    readonly List<Bitmap> resources=new List<Bitmap>();
    readonly List<Control> sections=new List<Control>();
    readonly List<TextAction> sectionLinks=new List<TextAction>();
    bool selectingLoop;
    bool OnStickers {get{return tabIndex==3 && section==2;}}
    int section;

    void LoopMode(bool value)
    {
        if(value){Cropping(false);Stop();}
        selectingLoop=value;
        loop.Text=value?"完成框选":"局部循环";
        ((MoonButton)loop).Marked=value;
        pictureHint.Text=value?"拖框选动态区，框外定格在当前帧":"拖动框内平移，按住 Shift 重新框选";
        canvas.Cursor=value?Cursors.Cross:Cursors.Default;canvas.Invalidate();
    }
    void SelectSection(int index)
    {
        section=index;
        for(int i=0;i<sections.Count;i++){
            sections[i].Visible=i==index;
            sectionLinks[i].Selected=i==index;
            sectionLinks[i].Invalidate();
        }
        film.Invalidate();canvas.Invalidate();
    }
    void AddSection(string name,int[] rows,params Control[] controls)
    {
        int id=sections.Count;
        var link=new TextAction(name);
        link.Click+=delegate{SelectSection(id);};
        link.Font=new Font(Font.FontFamily,9);
        sectionLinks.Add(link);
        var page=Style.Grid();Style.Rows(page,rows);
        for(int i=0;i<controls.Length;i++)page.Controls.Add(controls[i],0,i);
        sections.Add(page);
    }
    Control EffectsPanel()
    {
        var host=Style.Grid();Style.Rows(host,38,0);
        var content=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0,5,0,0)};
        AddSection("一键表情",new[]{51,51,51,0},Row(effects[0],effects[1]),Row(effects[2],effects[3]),Row(effects[4],effects[5]),fxHint);
        var clear=Style.Action("重置镜头",false);
        var run=Style.Action("预览效果",false);
        AddSection("镜头",new[]{69,69,43,0},InspectorFields(new[]{"放大 (%)","抖动 (0–10)"},zoom,shake),
            InspectorFields(new[]{"速度线 (0–10)","线条颜色"},lines,lineColor),Row(clear,run),Style.Label("设为 0 可关闭抖动或速度线",9,false));
        zoom.Increment=10;
        EventHandler adjust=delegate(object s,EventArgs e){
            if(Busy)return;
            SaveStep("camera"+((Control)s).AccessibleName);
            cut.Zoom=(int)zoom.Value;cut.Shake=(int)shake.Value;cut.Lines=(int)lines.Value;cut.LineColor=lineColor.SelectedIndex;
            RefreshView();
        };
        zoom.ValueChanged+=adjust;shake.ValueChanged+=adjust;lines.ValueChanged+=adjust;lineColor.SelectedIndexChanged+=adjust;
        clear.Click+=delegate{SaveStep(null);cut.Zoom=100;cut.Shake=cut.Lines=cut.LineColor=0;Sync();};
        run.Click+=delegate{Stop();PlayFromStart();};

        var add=Style.Action("添加贴纸",false);var image=Style.Action("导入图片",false);
        var strip=Style.Grid();Style.Rows(strip,0);Style.Columns(strip,0,54);
        strip.Controls.Add(new EditorField(layers,"当前贴纸"){Dock=DockStyle.Fill,Margin=Padding.Empty},0,0);
        strip.Controls.Add(deleteLayer,1,0);
        AddSection("贴纸",new[]{42,38,66,66,0},Row(add,image),strip,
            InspectorFields(new[]{"尺寸 (%)","不透明度 (%)"},scale,opacity),
            InspectorFields(new[]{"出现帧","结束帧"},stickerStart,stickerEnd),Style.Label("拖动贴纸定位，可叠加 PNG 或 JPG",9,false));
        var menu=new ContextMenuStrip{ShowImageMargin=true,BackColor=Style.Paper,ForeColor=Style.Ink,Font=Font,ImageScalingSize=new Size(26,26)};
        string[] names={"爱心","闪光","汗滴","生气","问号","感叹号"};
        for(int i=0;i<names.Length;i++){
            int id=i;
            var icon=Renderer.Symbol(i);
            var option=menu.Items.Add(names[i],icon,delegate{AddSticker(names[id],Renderer.Symbol(id));});
            option.Disposed+=delegate{icon.Dispose();};
        }
        add.Click+=delegate{Stop();menu.Show(add,new Point(0,add.Height));};
        image.Click+=delegate{
            Stop();
            using(var file=new OpenFileDialog{Title="添加图片贴纸",Filter="静态图片|*.png;*.jpg;*.jpeg",RestoreDirectory=true,InitialDirectory=Root}){
                if(file.ShowDialog(this)==DialogResult.OK)ImportSticker(file.FileName);
            }
        };
        FormClosed+=delegate{menu.Dispose();ReleaseImages();};
        layers.SelectedIndexChanged+=delegate{
            if(Busy || layers.SelectedIndex<0 || cut.Sticker==null)return;
            Stop();cut.StickerIndex=layers.SelectedIndex;SyncLayers();ShowSticker();
        };
        deleteLayer.Click+=delegate{
            SaveStep(null);cut.Stickers.RemoveAt(cut.StickerIndex);
            cut.StickerIndex=Math.Max(0,cut.StickerIndex-1);SyncLayers();RefreshView();
        };
        scale.Increment=opacity.Increment=5;
        scale.ValueChanged+=StickerChange;opacity.ValueChanged+=StickerChange;
        stickerStart.ValueChanged+=StickerChange;stickerEnd.ValueChanged+=StickerChange;
        loop.Click+=delegate{LoopMode(!selectingLoop);};
        clearLoop.Click+=delegate{SaveStep(null);cut.Motion=Rectangle.Empty;LoopMode(false);Sync();};
        host.Controls.Add(Row(sectionLinks.ToArray()),0,0);host.Controls.Add(content,0,1);
        foreach(var page in sections)content.Controls.Add(page);
        SelectSection(0);
        return host;
    }
    // The history shares image data. Keep an image until its last revision is discarded.
    void CollectImages()
    {
        if(resources.Count==0)return;
        var keep=new HashSet<Bitmap>();
        foreach(var d in cut.Stickers)keep.Add(d.Image);
        foreach(var history in new[]{back,forward})
            foreach(var revision in history)
                foreach(var d in revision.Stickers)keep.Add(d.Image);
        for(int i=resources.Count-1;i>=0;i--){
            if(keep.Contains(resources[i]))continue;
            resources[i].Dispose();resources.RemoveAt(i);
        }
    }
    void ReleaseImages()
    {
        foreach(var b in resources)b.Dispose();
        resources.Clear();
    }
    void ImportSticker(string path)
    {
        try{
            using(var src=Image.FromFile(path)){
                int edge=Math.Max(src.Width,src.Height);
                if((long)src.Width*src.Height>32000000)throw new InvalidDataException("图片过大，请缩小后再试。");
                var size=ScaleTo(src.Size,Math.Min(edge,1600));
                AddSticker(Path.GetFileName(path),new Bitmap(src,size));
            }
        }catch(Exception ex){MessageBox.Show(this,"无法添加图片。"+ex.Message,Text);}
    }
    void AddSticker(string name,Bitmap image)
    {
        if(Busy){image.Dispose();return;}
        SaveStep(null);
        resources.Add(image);
        cut.StickerIndex=cut.Stickers.Count;
        cut.Stickers.Add(new Decal{Name=name,Image=image,From=cut.Current,To=cut.End,X=.5f+.07f*(cut.StickerIndex%4)});
        ShowTab(3);SelectSection(2);SyncLayers();RefreshView();
    }
    void StickerChange(object sender,EventArgs e)
    {
        if(Busy || cut.Sticker==null)return;
        SaveStep("sticker"+cut.StickerIndex+((Control)sender).AccessibleName);
        var d=cut.Sticker;
        d.Scale=(int)scale.Value;d.Opacity=(int)opacity.Value;
        if(sender==stickerStart){d.From=(int)stickerStart.Value;d.To=Math.Max(d.To,d.From);}
        if(sender==stickerEnd){d.To=(int)stickerEnd.Value;d.From=Math.Min(d.From,d.To);}
        if(sender==stickerStart || sender==stickerEnd){SyncLayers();Seek(sender==stickerStart?d.From:d.To);}
        else ShowSticker();
    }
    void ShowSticker()
    {
        var d=cut.Sticker;
        if(d!=null && (cut.Current<d.From || cut.Current>d.To))Seek(d.From);
        canvas.Invalidate();film.Invalidate();
    }
    void SyncLayers()
    {
        bool was=adjusting;adjusting=true;
        var d=cut.Sticker;
        layers.Items.Clear();
        if(d==null)layers.Items.Add("暂无贴纸");
        else for(int i=0;i<cut.Stickers.Count;i++)layers.Items.Add((i+1)+" · "+cut.Stickers[i].Name);
        layers.SelectedIndex=cut.StickerIndex;
        layers.Enabled=deleteLayer.Enabled=scale.Enabled=opacity.Enabled=stickerStart.Enabled=stickerEnd.Enabled=d!=null;
        stickerStart.Maximum=stickerEnd.Maximum=cut.Cells.Length;
        scale.Value=d==null?28:d.Scale;opacity.Value=d==null?100:d.Opacity;
        stickerStart.Value=d==null?1:d.From;stickerEnd.Value=d==null?1:d.To;
        adjusting=was;
    }
    int HitSticker(Point point)
    {
        return cut.Stickers.FindLastIndex(d=>cut.Current>=d.From && cut.Current<=d.To && d.Box(cut.OutputSize).Contains(point));
    }
}