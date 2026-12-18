using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed partial class Studio
{
    [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int StrCmpLogicalW(string a,string b);

    static bool IsPicture(string file)
    {
        string ext=Path.GetExtension(file).ToLowerInvariant();
        return ext==".png" || ext==".jpg" || ext==".jpeg" || ext==".bmp";
    }
    static bool Supported(string[] files)
    {
        if(files==null || files.Length==0)return false;
        if(Array.TrueForAll(files,IsPicture))return true;
        return files.Length==1 && Array.IndexOf(new[]{".gif",".mp4",".mov",".m4v",".mkv",".webm",".avi",".flv"},
            Path.GetExtension(files[0]).ToLowerInvariant())>=0;
    }
    public async Task OpenMedia(string[] files,bool drop)
    {
        if(recording || exporting)return;
        if(!Supported(files)){
            MessageBox.Show(this,"请选择一个 GIF、一段视频，或一组 PNG / JPG / BMP 图片。",Text);return;
        }
        if(files.Length==1 && Path.GetExtension(files[0]).ToLowerInvariant()==".gif"){await ImportGif(files[0]);return;}
        Stop();
        bool video=!IsPicture(files[0]);
        if(drop && !video && files.Length==1 && cut!=null){ImportSticker(files[0]);return;}
        if(!video)Array.Sort(files,(a,b)=>StrCmpLogicalW(Path.GetFileName(a),Path.GetFileName(b)));
        var timing=new List<int>();
        CapturedFrames loaded=null;
        using(var dialog=new Form{Text=video?"截取视频":"图片合成",Font=Font,StartPosition=FormStartPosition.CenterParent,
            BackColor=Style.Paper,ForeColor=Style.Ink,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,ClientSize=new Size(436,video?457:388),
            AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi}){
            var panel=Style.Grid();panel.Padding=new Padding(18,8,18,14);
            Style.Rows(panel,36,200,video?71:1,71,0,46);dialog.Controls.Add(panel);
            panel.Controls.Add(Style.Label((video?"":files.Length+" 张  ·  ")+Path.GetFileName(files[0]),11,true),0,0);
            var picture=new PictureBox{Dock=DockStyle.Fill,BackColor=Style.Surface,SizeMode=PictureBoxSizeMode.Zoom};
            picture.Resize+=delegate{Style.Clip(picture,10);};panel.Controls.Add(picture,0,1);
            var start=Number(0,86400,0);var length=Number(0,60,4);
            start.DecimalPlaces=length.DecimalPlaces=2;length.Minimum=.1m;
            var rate=Number(1,30,video?(int)fps.Value:5);var edge=Number(32,1920,video?640:960);edge.Increment=80;
            if(video)panel.Controls.Add(InspectorFields(new[]{"起点（秒）","截取时长（秒）"},start,length),0,2);
            panel.Controls.Add(InspectorFields(new[]{"帧率（FPS）","最长边（像素）"},rate,edge),0,3);
            var info=Style.Label("",9,false);panel.Controls.Add(info,0,4);
            var cancel=Style.Action("取消",false);var preview=Style.Action("预览起点",false);var apply=Style.Action("导入片段",true);
            panel.Controls.Add(video?Row(cancel,preview,apply):Row(cancel,apply),0,5);
            bool working=false;CancellationTokenSource stopping=null;
            dialog.CancelButton=cancel;cancel.Click+=delegate{dialog.Close();};
            dialog.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(working){e.Cancel=true;stopping.Cancel();}};
            start.ValueChanged+=delegate{info.Text="起点已更改，点击「预览起点」刷新。";};
            Func<bool,Task> run=async delegate(bool sample){
                if(working)return;
                int at=(int)(start.Value*1000),ms=(int)(length.Value*1000),hz=(int)rate.Value,limit=(int)edge.Value;
                working=true;stopping=new CancellationTokenSource();var token=stopping.Token;
                foreach(var c in new Control[]{start,length,rate,edge,preview,apply})c.Enabled=false;
                info.Text=sample?"正在载入预览…":"正在读取画面…";
                Bitmap thumb=null;
                CapturedFrames result=null;
                try{
                    timing.Clear();
                    var progress=new Progress<int>(n=>{if(working && !dialog.IsDisposed)info.Text="已读取 "+n+" 帧";});
                    await Task.Run(delegate{
                        Action<Bitmap> read=delegate(Bitmap frame){
                            token.ThrowIfCancellationRequested();
                            if(sample){
                                thumb=new Bitmap(frame,ScaleTo(frame.Size,Math.Min(480,Math.Max(frame.Width,frame.Height))));return;
                            }
                            if(result==null){
                                Size output=ScaleTo(frame.Size,Math.Min(limit,Math.Max(frame.Width,frame.Height)));
                                result=new CapturedFrames(output,true);
                            }
                            var size=result.Size;
                            var b=new Bitmap(size.Width,size.Height,PixelFormat.Format24bppRgb);
                            try{
                                using(var g=Graphics.FromImage(b)){
                                    g.Clear(Color.White);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                                    double k=Math.Min((double)size.Width/frame.Width,(double)size.Height/frame.Height);
                                    int w=Math.Max(1,(int)Math.Round(frame.Width*k)),h=Math.Max(1,(int)Math.Round(frame.Height*k));
                                    g.DrawImage(frame,new Rectangle((size.Width-w)/2,(size.Height-h)/2,w,h));
                                }
                                result.Add(b);
                            }catch{b.Dispose();throw;}
                            int n=result.Count;
                            timing.Add((int)(Math.Round(n*1000.0/hz)-Math.Round((n-1)*1000.0/hz)));
                            if(n%10==0)((IProgress<int>)progress).Report(n);
                        };
                        if(video)ReadVideo(files[0],at,ms,hz,sample?480:limit,sample,token,read);
                        else foreach(string path in files){
                            token.ThrowIfCancellationRequested();
                            using(var image=new Bitmap(path))read(image);
                            if(sample)break;
                        }
                    });
                    token.ThrowIfCancellationRequested();
                    if(sample){
                        if(picture.Image!=null)picture.Image.Dispose();
                        picture.Image=thumb;thumb=null;
                        info.Text=picture.Image==null?"此处没有画面，请调整起点。":video?"支持截取 0.1 至 60 秒，导入后可逐帧精剪。":"按文件名自然排序，按第一张图片的比例居中补白。";
                    }else{
                        if(result==null)throw new InvalidDataException("没有读到画面，请调整起点或截取时长。");
                        loaded=result;result=null;
                    }
                }catch(OperationCanceledException){info.Text="已取消。";}
                catch(Exception ex){info.Text="无法读取，请检查素材和所选时间。";MessageBox.Show(dialog,ex.Message,dialog.Text);}
                finally{
                    if(thumb!=null)thumb.Dispose();
                    if(result!=null)result.Dispose();
                    working=false;stopping.Dispose();
                    foreach(var c in new Control[]{start,length,rate,edge,preview,apply})c.Enabled=true;
                    if(loaded!=null)dialog.Close();
                }
            };
            dialog.Shown+=async delegate{await run(true);};
            preview.Click+=async delegate{await run(true);};
            apply.Click+=async delegate{await run(false);};
            exporting=true;Ready(false);
            try{dialog.ShowDialog(this);}
            finally{
                if(picture.Image!=null)picture.Image.Dispose();
                exporting=false;Ready(cut!=null);
            }
        }
        if(loaded!=null)LoadClip(loaded,timing);
    }
}