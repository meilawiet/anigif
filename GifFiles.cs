using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

internal sealed partial class Studio
{
    void ConfigureImport()
    {
        AllowDrop=true;
        DragEnter+=delegate(object s,DragEventArgs e){
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(!recording && !exporting && Supported(files))e.Effect=DragDropEffects.Copy;
        };
        DragDrop+=async delegate(object s,DragEventArgs e){
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            await OpenMedia(files,true);
        };
        import.Click+=async delegate{
            using(var dialog=new OpenFileDialog{Title="导入 GIF、视频或图片序列",Multiselect=true,Filter="支持的素材|*.gif;*.mp4;*.mov;*.m4v;*.mkv;*.webm;*.avi;*.flv;*.png;*.jpg;*.jpeg;*.bmp|GIF 动图|*.gif|视频|*.mp4;*.m4v;*.mov;*.mkv;*.webm;*.avi;*.flv|图片序列|*.png;*.jpg;*.jpeg;*.bmp",InitialDirectory=Root,RestoreDirectory=true}){
                if(dialog.ShowDialog(this)==DialogResult.OK)await OpenMedia(dialog.FileNames,false);
            }
        };
    }
    static CapturedFrames Decode(string file,List<int> timing)
    {
        using(var data=File.OpenRead(file))
        using(var gif=Image.FromStream(data,false,true)){
            if(gif.RawFormat.Guid!=ImageFormat.Gif.Guid)throw new InvalidDataException("请选择 GIF 文件");
            int n=gif.GetFrameCount(FrameDimension.Time);
            if(n<1 || (long)gif.Width*gif.Height>16000000)throw new InvalidDataException("GIF 为空或画面过大");
            byte[] times=null;
            if(Array.IndexOf(gif.PropertyIdList,0x5100)>=0)times=gif.GetPropertyItem(0x5100).Value;
            var result=new CapturedFrames(gif.Size,(long)n*gif.Width*gif.Height>24000000);
            try{
                for(int i=0;i<n;i++){
                    gif.SelectActiveFrame(FrameDimension.Time,i);
                    int ticks=times!=null && times.Length>=4*(i+1)?BitConverter.ToInt32(times,i*4):10;
                    timing.Add(ticks<=0?100:Math.Max(2,Math.Min(65535,ticks))*10);
                    var b=new Bitmap(gif.Width,gif.Height,PixelFormat.Format24bppRgb);
                    try{
                        using(var g=Graphics.FromImage(b)){
                            g.Clear(Color.White);
                            g.DrawImage(gif,new Rectangle(Point.Empty,gif.Size));
                        }
                        result.Add(b);
                    }catch{b.Dispose();throw;}
                }
                return result;
            }catch{result.Dispose();throw;}
        }
    }
    public async Task ImportGif(string file)
    {
        if(recording || exporting)return;
        Stop();exporting=true;Ready(false);status.Text="正在读取 GIF…";
        try{
            var timing=new List<int>();
            var loaded=await Task.Run(()=>Decode(file,timing));
            exporting=false;LoadClip(loaded,timing);
        }catch(Exception ex){
            MessageBox.Show(this,"无法导入 GIF。"+ex.Message,Text);RefreshView();
        }finally{exporting=false;Ready(cut!=null);}
    }
    static Size ScaleTo(Size source,int edge)
    {
        double z=(double)edge/Math.Max(source.Width,source.Height);
        return new Size(Math.Max(1,(int)Math.Round(source.Width*z)),Math.Max(1,(int)Math.Round(source.Height*z)));
    }
    long EncodeFile(string tmp,Size size,int colors,bool optimize,out int count,CancellationToken cancel,Action<int> update)
    {
        using(var file=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){
            using(var writer=new GifWriter(file,size.Width,size.Height)){
                var pack=new GifPacking(writer,colors,optimize);
                int i=0;
                foreach(var step in seq.Steps){
                    cancel.ThrowIfCancellationRequested();
                    using(var bitmap=Renderer.Draw(frames,cut,step,size,null))
                        pack.Push(bitmap,step.Ms/10,cancel);
                    i++;if(i==seq.Steps.Count || i%8==0)update(i);
                }
                pack.Flush();count=pack.Count;
            }
            return file.Length;
        }
    }
    void Export()
    {
        if(Busy)return;
        Stop();Cropping(false);
        Size source=cut.OutputSize;
        int max=Math.Max(source.Width,source.Height);
        using(var dialog=new Form{Text="导出 GIF",Font=Font,StartPosition=FormStartPosition.CenterParent,
            BackColor=Style.Paper,ForeColor=Style.Ink,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,ClientSize=new Size(428,410),
            AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi}){
            var panel=Style.Grid();panel.Padding=new Padding(18,9,18,14);
            Style.Rows(panel,42,42,72,72,36,0,46);dialog.Controls.Add(panel);
            var size=Style.Label("",12,true);panel.Controls.Add(size,0,1);
            string type="GIF";
            var names=new[]{"GIF","WebP","APNG","MP4","PNG"};
            var tabs=Array.ConvertAll(names,n=>new TextAction(n));
            panel.Controls.Add(Row(tabs),0,0);
            var edge=Number(1,max,max);var limit=Number(0,1048576,0);limit.Increment=100;
            var quality=Options("高清 · 256 色","均衡 · 128 色","轻量 · 64 色","精简 · 32 色","全局调色 · FFmpeg");
            var unit=Options("KB","MB");
            var dims=InspectorFields(new[]{"最长边 · 像素","画质"},edge,quality);
            var cap=InspectorFields(new[]{"大小上限 · 0 不限","单位"},limit,unit);
            panel.Controls.Add(dims,0,2);
            var other=Style.Label("",10,false);other.Visible=false;
            var optimize=new ModeSwitch{Checked=true,Text="自动去重与局部压缩",Dock=DockStyle.Fill,ForeColor=Style.Ink};
            panel.Controls.Add(optimize,0,4);
            var info=Style.Label("",9,false);panel.Controls.Add(info,0,5);
            var cancel=Style.Action("取消",false);var estimate=Style.Action("试算大小",false);var submit=Style.Action("保存 GIF",true);
            panel.Controls.Add(Row(cancel,estimate,submit),0,6);
            bool working=false;
            string tmp=Path.Combine(Root,"build-temp",Guid.NewGuid().ToString("N")+".part");
            string saved=null,details="";
            CancellationTokenSource stop=null;
            EventHandler show=delegate{
                var target=ScaleTo(source,(int)edge.Value);
                if(type!="GIF"){
                    int w=target.Width,h=target.Height;
                    if(type=="MP4"){w+=w%2;h+=h%2;}
                    size.Text=w+" × "+h+(type=="PNG"?"   ·   当前帧 "+cut.Current:"   ·   "+(seq.Duration/1000.0).ToString("0.00")+" 秒");
                    info.Text="试算可查看文件大小。";return;
                }
                size.Text=string.Format("{0} × {1}    ·    {2} 帧    ·    {3:0.00} 秒",target.Width,target.Height,seq.Steps.Count,seq.Duration/1000.0);
                optimize.Enabled=quality.SelectedIndex!=4;
                optimize.Text=optimize.Enabled?"自动去重与局部压缩":"全局调色使用 FFmpeg 内置压缩";
                info.Text=quality.SelectedIndex==4?"整段共用调色板，适合色调稳定的动画。":limit.Value==0?"试算可查看导出帧数和文件大小。":"超出上限时自动降低尺寸，保留播放时长。";
            };
            // Switch formats without adding a second export workflow.
            var optionsHost=Style.Grid();Style.Rows(optionsHost,0);
            optionsHost.Controls.Add(cap,0,0);
            panel.Controls.Add(optionsHost,0,3);
            tabs[0].Selected=true;
            int normalHeight=0;
            var qualityLabel=dims.GetControlFromPosition(1,0);
            var qualityField=dims.GetControlFromPosition(1,1);
            foreach(var tab in tabs)tab.Click+=delegate{
                if(working)return;
                type=tab.Text;
                foreach(var item in tabs){item.Selected=item==tab;item.Invalidate();}
                bool gif=type=="GIF";
                optionsHost.Controls.Clear();optionsHost.Controls.Add(gif?(Control)cap:other,0,0);
                other.Visible=!gif;
                other.Text=type=="PNG"?"仅保存当前预览帧，包含字幕、贴纸和画面特效。":
                    type=="WebP"?"无损动态 WebP，保留完整颜色和逐帧时长。":
                    type=="APNG"?"无损动态 PNG，适合保留渐变和细线。":
                    "无声 H.264 视频，奇数宽高会补到偶数。";
                if(normalHeight==0)normalHeight=dialog.ClientSize.Height;
                dialog.ClientSize=new Size(dialog.ClientSize.Width,gif?normalHeight:(int)(normalHeight*.80));
                panel.RowStyles[4].Height=gif?panel.RowStyles[2].Height/2:0;
                dims.ColumnStyles[0].Width=gif?50:100;
                dims.ColumnStyles[1].Width=gif?50:0;
                optimize.Visible=gif;
                qualityLabel.Visible=gif;
                qualityField.Visible=gif;
                submit.Text="保存 "+type;dialog.Text="导出 "+type;
                show(null,null);
            };
            dialog.Disposed+=delegate{cap.Dispose();other.Dispose();};
            optimize.CheckedChanged+=show;edge.ValueChanged+=show;limit.ValueChanged+=show;quality.SelectedIndexChanged+=show;unit.SelectedIndexChanged+=show;show(null,null);
            dialog.FormClosing+=delegate(object s,FormClosingEventArgs a){if(working){a.Cancel=true;stop.Cancel();}};
            cancel.Click+=delegate{dialog.Close();};dialog.CancelButton=cancel;
            Func<bool,Task> run=async delegate(bool publish){
                if(working)return;
                working=true;tabs[0].Parent.Enabled=false;stop=new CancellationTokenSource();
                foreach(var c in new Control[]{edge,quality,limit,unit,submit,estimate,optimize})c.Enabled=false;
                bool pack=optimize.Checked;
                bool native=type=="GIF" && quality.SelectedIndex!=4;
                int width=(int)edge.Value,colors=256>>quality.SelectedIndex;
                // Keep the first trial at the requested size, then adapt by area.
                long bytes=(long)limit.Value*1024*(unit.SelectedIndex==1?1024:1);
                info.Text="正在编码…";
                try{
                    Directory.CreateDirectory(Path.GetDirectoryName(tmp));
                    while(true){
                        var target=ScaleTo(source,width);
                        var progress=new Progress<int>(i=>{if(working && !dialog.IsDisposed)info.Text="正在编码   "+target.Width+" × "+target.Height+"   ·   "+i+" / "+seq.Steps.Count;});
                        var token=stop.Token;
                        int outputFrames=0;
                        long len=await Task.Run(()=>native?
                            EncodeFile(tmp,target,colors,pack,out outputFrames,token,((IProgress<int>)progress).Report):
                            EncodeMedia(tmp,target,type,token,((IProgress<int>)progress).Report));
                        token.ThrowIfCancellationRequested();
                        if(type!="GIF" || bytes==0 || len<=bytes){
                            if(type=="MP4")target=new Size(target.Width+target.Width%2,target.Height+target.Height%2);
                            if(!native)outputFrames=type=="PNG"?1:seq.Steps.Count;
                            details=target.Width+" × "+target.Height+"   ·   "+outputFrames+" 帧   ·   "+(len/1024.0).ToString("0.0")+" KB";
                            if(publish){
                                string dir=Directory.CreateDirectory(Path.Combine(Root,"exports")).FullName;
                                string path=Path.Combine(dir,"AniGif-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"."+type.ToLowerInvariant());
                                File.Move(tmp,path);saved=path;
                            }else info.Text="试算结果    "+details;
                            break;
                        }
                        int min=Math.Min(32,(int)edge.Value);
                        if(width<=min){info.Text="在当前画质下无法满足上限，请调整大小或画质。";break;}
                        width=Math.Max(min,Math.Min(width-1,(int)(width*Math.Min(.9,Math.Sqrt((double)bytes/len)*.94))));
                    }
                }catch(OperationCanceledException){info.Text="已取消。";}
                catch(Exception ex){info.Text="导出失败，"+ex.Message;}
                finally{
                    stop.Dispose();working=false;tabs[0].Parent.Enabled=true;
                    foreach(var c in new Control[]{edge,quality,limit,unit,submit,estimate,optimize})c.Enabled=true;
                    optimize.Enabled=quality.SelectedIndex!=4;
                    if(saved!=null)dialog.Close();
                }
            };
            submit.Click+=async delegate{await run(true);};estimate.Click+=async delegate{await run(false);};
            exporting=true;Ready(false);
            try{dialog.ShowDialog(this);}
            finally{
                exporting=false;Ready(true);
                if(saved!=null)status.Text="已保存   "+details+"   ·   "+saved;
                if(File.Exists(tmp))try{File.Delete(tmp);}catch(IOException){}
            }
        }
    }
}