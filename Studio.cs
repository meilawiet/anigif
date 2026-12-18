using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class App
{
    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.Length == 1 && args[0] == "--self-test") return Studio.Test();
        var form=new Studio();
        if(args.Length>0)form.Shown+=async delegate{await form.OpenMedia(args,false);};
        Application.Run(form);
        return 0;
    }
}

internal sealed class Selector : Form
{
    Point start, end;
    bool dragging;
    public Rectangle Area;
    public Selector()
    {
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        Bounds = SystemInformation.VirtualScreen; TopMost = true; ShowInTaskbar = false;
        BackColor = Color.Black; Opacity = .38; DoubleBuffered = true; Cursor = Cursors.Cross;
        KeyPreview = true;
        KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
    }
    Rectangle Selection()
    {
        return Rectangle.FromLTRB(Math.Min(start.X,end.X),Math.Min(start.Y,end.Y),
            Math.Max(start.X,end.X),Math.Max(start.Y,end.Y));
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { Close(); return; }
        if (e.Button != MouseButtons.Left) return;
        Capture = true; dragging = true; start = end = e.Location; Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging) { end = e.Location; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging || e.Button != MouseButtons.Left) return;
        end = e.Location; dragging = false; Capture = false;
        Rectangle r = Selection();
        if (r.Width < 8 || r.Height < 8) { Invalidate(); return; }
        Area = RectangleToScreen(r); Close();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        foreach (var monitor in Screen.AllScreens)
        {
            Point p = PointToClient(monitor.WorkingArea.Location);
            e.Graphics.DrawString("拖动选择录制区域   ·   Esc 取消",SystemFonts.MessageBoxFont,Brushes.White,p.X+24,p.Y+24);
        }
        if (dragging) using (var pen = new Pen(Color.White,4)) e.Graphics.DrawRectangle(pen, Selection());
    }
}

internal sealed class Preview : Panel
{
    public Preview() { DoubleBuffered = true; ResizeRedraw = true; }
}

internal sealed partial class Studio : Form
{
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    readonly NumericUpDown seconds = Number(1,15,4), fps = Number(2,24,12),
        first = Number(1,1,1), last = Number(1,1,1);
    readonly ComboBox speed = new ComboBox();
    readonly double[] speeds = { .5,.75,1,1.25,1.5,2 };
    readonly TextBox caption = new TextBox();
    readonly RailSlider scrub = new RailSlider();
    readonly Preview canvas = new Preview();
    readonly Label status = new Label();
    readonly Button record = Style.Action("选区录制",true), play = Style.Action("播放",true), save = Style.Action("导出作品",true);
    readonly Timer timer = new Timer();
    readonly Stopwatch clock = new Stopwatch();
    CapturedFrames frames=new CapturedFrames(Size.Empty,false);
    List<int> delays = new List<int>();
    bool playing, exporting, adjusting;
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    static NumericUpDown Number(int min,int max,int value)
    {
        return new NumericUpDown { Minimum=min, Maximum=max, Value=value, Width=57, TextAlign=HorizontalAlignment.Center };
    }
    readonly FloatingRecorder floating = new FloatingRecorder();
    bool recording;
    FormWindowState editorState = FormWindowState.Normal;

    public Studio()
    {
        BuildBerryLayout();
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        floating.Open.Click+=delegate { OpenEditor(); };
        floating.Record.Click+=async delegate { if(!floating.InvokeSessionAction())await Record(true); };
        floating.FormClosing+=delegate(object s,FormClosingEventArgs e) {
            if(e.CloseReason==CloseReason.UserClosing) { e.Cancel=true; if(!recording)OpenEditor(); }
        };
        Resize+=delegate {
            if(recording) return;
            if(WindowState==FormWindowState.Minimized) { Stop(); floating.Reveal(RestoreBounds); }
            else { editorState=WindowState; floating.Hide(); }
        };
        record.EnabledChanged+=delegate { floating.Record.Enabled=record.Enabled; };
        record.Click+=async delegate { await Record(false); }; save.Click+=delegate { Export(); };
        ConfigureImport();
        play.Click+=delegate{
            if(playing)Stop();
            else if(seq.Position==seq.Steps.Count-1 || ((cut.Effect==4 || cut.Mode==3) && cut.Current==cut.Start))PlayFromStart();
            else StartPlayback();
        };
        timer.Tick+=delegate{
            if(!playing)return;
            seq.Position=(seq.Position+1)%seq.Steps.Count;
            RefreshView();StepTimer();
        };
        FormClosing+=delegate(object s,FormClosingEventArgs e) { if(exporting || recording) e.Cancel=true; };
        FormClosed+=delegate { floating.Dispose(); cover.Dispose(); ResetStrip(); timer.Dispose(); frames.Dispose(); };
        Ready(false); RefreshView();
    }
    void Stop() { playing=false; timer.Stop(); play.Text="播放"; }
    void PaintPreview(object sender,PaintEventArgs e)
    {
        if(frames.Count==0) {
            float z=Math.Min(Math.Max((float)canvas.Width/cover.Width,(float)canvas.Height/cover.Height),
                Math.Min(1.18f*canvas.Width/cover.Width,1.035f*canvas.Height/cover.Height));
            e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(cover,(canvas.Width-cover.Width*z)/2,Math.Max(0,(canvas.Height-cover.Height*z)/2),cover.Width*z,cover.Height*z);return;
        }
        DrawPreview(e.Graphics);
    }
    static Size OutputSize(Size source,int count)
    {
        double scale=Math.Min(1,Math.Min(640.0/Math.Max(source.Width,source.Height),
            Math.Sqrt(120.0*1024*1024/(4.0*source.Width*source.Height*count))));
        return new Size(Math.Max(1,(int)Math.Round(source.Width*scale)),Math.Max(1,(int)Math.Round(source.Height*scale)));
    }
    void OpenEditor()
    {
        var target=editorState; floating.Hide(); Show(); WindowState=target; Activate();
    }
    async Task<Rectangle> ChooseArea()
    {
        using(var selector=new Selector()){
            var closed=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            selector.FormClosed+=delegate{closed.TrySetResult(true);};
            // Leave the floating panel visible and clickable through the selection overlay.
            EventHandler uncover=delegate{
                if(selector.IsDisposed)return;
                var region=new Region(selector.ClientRectangle);
                using(var hole=floating.Region.Clone()){
                    hole.Translate(floating.Left-selector.Left,floating.Top-selector.Top);
                    region.Exclude(hole);
                }
                selector.Region=region;
            };
            floating.RegionChanged+=uncover;
            try{
                floating.SetSessionAction("取消选区","拖动选择录制区域",selector.Close,selector.Close);
                uncover(null,EventArgs.Empty);
                selector.Show();
                selector.Activate();
                await closed.Task;
                return selector.Area;
            }finally{floating.RegionChanged-=uncover;}
        }
    }

    async Task Record(bool fromFloating)
    {
        if(recording || exporting) return;
        bool captured=false,handTimed=floating.Manual.Checked;
        var editorBounds=WindowState==FormWindowState.Minimized?RestoreBounds:Bounds;
        recording=true; Stop(); record.Enabled=false; Hide();
        CapturedFrames next=null;
        var finish=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        string storageIssue=null;
        try
        {
            floating.StartSession(editorBounds);
            Rectangle r=await ChooseArea();
            if(r.IsEmpty)return;
            int rate=(int)fps.Value;
            long duration=handTimed?long.MaxValue:(int)seconds.Value*1000;
            Size size=OutputSize(r.Size,handTimed?1:(int)seconds.Value*rate);
            Action stopCapture=()=>finish.TrySetResult(true);
            floating.SetSessionAction("结束录制","录制中     00:00",stopCapture,stopCapture);
            floating.PrepareCapture();
            floating.Update();
            // Wait for the selection overlay to leave the desktop compositor.
            await Task.WhenAny(Task.Delay(100),finish.Task);
            next=new CapturedFrames(size,handTimed);
            var starts=new List<long>();
            using(var full=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb))
            using(var screen=Graphics.FromImage(full))
            {
                clock.Restart(); long slot=0;
                while(clock.ElapsedMilliseconds<duration)
                {
                    if((finish.Task.IsCompleted && next.Count>0) || (GetAsyncKeyState(27)&0x8000)!=0)break;
                    long at=clock.ElapsedMilliseconds;
                    screen.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
                    var frame=new Bitmap(size.Width,size.Height,PixelFormat.Format24bppRgb);
                    try{
                        using(var g=Graphics.FromImage(frame)){g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(full,new Rectangle(Point.Empty,size));}
                        next.Add(frame);
                        frame=null;
                    }catch(IOException ex){
                        if(next.Count==0)throw;
                        storageIssue="缓存写入中断，已保留此前录制的片段。"+ex.Message;
                        break;
                    }finally{if(frame!=null)frame.Dispose();}
                    starts.Add(at);
                    slot=Math.Max(slot+1,clock.ElapsedMilliseconds*rate/1000+1);
                    var wait=Task.Delay((int)Math.Max(1,Math.Min(duration,slot*1000/rate)-clock.ElapsedMilliseconds));
                    floating.ShowElapsed(clock.Elapsed);
                    await Task.WhenAny(wait,finish.Task);
                }
                starts.Add(Math.Min(duration,clock.ElapsedMilliseconds));
                clock.Stop();
            }
            if(next.Count==0)return;
            var timing=new List<int>(next.Count);

            for(int i=0;i<next.Count;i++){
                int delay=(int)Math.Max(1,starts[i+1]-starts[i]);timing.Add(delay);
            }
            LoadClip(next,timing);next=null;captured=true;
        }
        catch(Exception ex) { MessageBox.Show("录制失败："+ex.Message,Text); }
        finally
        {
            floating.EndSession();
            if(next!=null)next.Dispose();
            record.Enabled=true;
            if(fromFloating && !captured) { Show(); floating.Reveal(RestoreBounds); }
            else OpenEditor();
            recording=false;
            if(storageIssue!=null)MessageBox.Show(this,storageIssue,Text);
        }
    }
    internal static int Test()
    {
        string dir=Directory.CreateDirectory(Path.Combine(Root,"build-temp")).FullName;
        string path=Path.Combine(dir,"codec-test.gif");
        try
        {
            using(var file=File.Create(path))
            using(var writer=new GifWriter(file,64,40))
            foreach(var color in new[]{Color.Red,Color.Blue,Color.Lime})
            using(var img=new Bitmap(64,40,PixelFormat.Format24bppRgb))
            {
                using(var g=Graphics.FromImage(img)) { g.Clear(color); Renderer.DrawText(g,img.Size,new Title{Text="测试"}); }
                writer.Add(WindowsQuantizer.Encode(img),color==Color.Blue?12:8);
            }
            using(var file=File.OpenRead(path))
            {
                var decoder=new System.Windows.Media.Imaging.GifBitmapDecoder(file,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                if(decoder.Frames.Count!=3) throw new Exception("帧数错误");
                int index=0;
                foreach(var frame in decoder.Frames)
                {
                    var meta=(System.Windows.Media.Imaging.BitmapMetadata)frame.Metadata;
                    if(Convert.ToInt32(meta.GetQuery("/grctlext/Delay"))!=(index==1?12:8)) throw new Exception("时序错误");
                    var color=new System.Windows.Media.Imaging.FormatConvertedBitmap(frame,System.Windows.Media.PixelFormats.Bgr24,null,0);
                    byte[] rgb=new byte[3]; color.CopyPixels(new System.Windows.Int32Rect(0,0,1,1),rgb,3,0);
                    if(rgb[new int[]{2,0,1}[index++]]<200) throw new Exception("颜色错误");
                }
            }
            using(var form=new Studio()) { form.CreateControl(); }
            return 0;
        }
        catch(Exception ex) { File.WriteAllText(Path.Combine(dir,"test-error.txt"),ex.ToString()); return 1; }
    }
}