using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

internal sealed partial class Studio
{
    static readonly string Codec=Path.Combine(Root,"tools","ffmpeg","ffmpeg.exe");
    static string Seconds(int ms){return (ms/1000.0).ToString("0.000",CultureInfo.InvariantCulture);}
    static void RunCodec(string folder,string args,CancellationToken token,Action<Stream> consume)
    {
        if(!File.Exists(Codec))throw new FileNotFoundException("未找到 tools\\ffmpeg\\ffmpeg.exe，请保留程序旁的 tools 文件夹。");
        token.ThrowIfCancellationRequested();
        using(var process=new Process()){
            var config=new ProcessStartInfo(Codec,"-hide_banner -loglevel error -nostdin -y "+args){
                WorkingDirectory=folder,CreateNoWindow=true,UseShellExecute=false,
                RedirectStandardError=true,RedirectStandardOutput=true
            };
            config.EnvironmentVariables["TMP"]=config.EnvironmentVariables["TEMP"]=folder;
            process.StartInfo=config;
            var errors=new StringBuilder();
            process.ErrorDataReceived+=delegate(object o,DataReceivedEventArgs e){
                if(e.Data!=null && errors.Length<1200)errors.AppendLine(e.Data);
            };
            process.Start();process.BeginErrorReadLine();
            Action kill=delegate{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}};
            using(token.Register(kill)){
                try{
                    if(consume!=null)consume(process.StandardOutput.BaseStream);
                    else process.StandardOutput.BaseStream.CopyTo(Stream.Null);
                    process.WaitForExit();
                }catch{kill();process.WaitForExit();token.ThrowIfCancellationRequested();throw;}
            }
            token.ThrowIfCancellationRequested();
            if(process.ExitCode!=0)throw new InvalidDataException("媒体处理失败。"+errors.ToString().Trim());
        }
    }
    static void ReadVideo(string path,int start,int duration,int fps,int edge,bool preview,CancellationToken token,Action<Bitmap> take)
    {
        string ext=Path.GetExtension(path).ToLowerInvariant();
        string format=ext==".avi"?"avi":ext==".mkv" || ext==".webm"?"matroska":ext==".flv"?"flv": "mov";
        string filter=(preview?"":"fps="+fps+",")+"scale=w='min("+edge+",iw)':h='min("+edge+",ih)':force_original_aspect_ratio=decrease,setsar=1";
        string args="-protocol_whitelist file -f "+format+" -ss "+Seconds(start)+" -i \""+Path.GetFullPath(path)+"\" -map 0:v:0 -an -sn -dn -vf \""+filter+"\" "+
            (preview?"-frames:v 1":"-t "+Seconds(duration))+" -pix_fmt bgr24 -c:v bmp -f image2pipe pipe:1";
        RunCodec(Directory.CreateDirectory(Path.Combine(Root,"build-temp")).FullName,args,token,delegate(Stream stream){
            using(var reader=new BinaryReader(stream)){
                while(true){
                    token.ThrowIfCancellationRequested();
                    var header=reader.ReadBytes(6);
                    if(header.Length==0)break;
                    if(header.Length!=6 || header[0]!=66 || header[1]!=77)throw new InvalidDataException("视频帧不完整。");
                    int n=BitConverter.ToInt32(header,2);
                    if(n<54 || n>edge*edge*4+4096)throw new InvalidDataException("视频帧尺寸异常。");
                    var data=new byte[n];header.CopyTo(data,0);
                    for(int at=6;at<n;){
                        int k=stream.Read(data,at,n-at);if(k==0)throw new EndOfStreamException();at+=k;
                    }
                    using(var ms=new MemoryStream(data,false))
                    using(var b=new Bitmap(ms))take(b);
                }
            }
        });
    }
    // Each PNG is the same composite as the editor preview. The concat script
    // only references generated numeric names in this job's private directory.
    long EncodeMedia(string temp,Size size,string type,CancellationToken token,Action<int> report)
    {
        if(type=="PNG"){
            using(var b=Renderer.Draw(frames,cut,seq.Now,size,null))b.Save(temp,ImageFormat.Png);
            return new FileInfo(temp).Length;
        }
        var work=Directory.CreateDirectory(temp+".frames").FullName;
        try{
            int i=0,last=0;
            using(var script=new StreamWriter(Path.Combine(work,"frames.txt"),false,Encoding.ASCII)){
                script.WriteLine("ffconcat version 1.0");
                foreach(var step in seq.Steps){
                    token.ThrowIfCancellationRequested();
                    string name=(i++)+".png";
                    using(var bitmap=Renderer.Draw(frames,cut,step,size,null))bitmap.Save(Path.Combine(work,name),ImageFormat.Png);
                    last=step.Ms;
                    int ms=type=="MP4" && i==seq.Steps.Count?last-10:last;
                    script.WriteLine("file "+name);
                    script.WriteLine("option framerate 100");
                    script.WriteLine("duration "+Seconds(ms));
                    if(i%8==0 || i==seq.Steps.Count)report(i);
                }
                if(type=="MP4"){
                    script.WriteLine("file "+(i-1)+".png");
                    script.WriteLine("option framerate 100");
                }
            }
            const string source="-protocol_whitelist file -f concat -safe 0 -i frames.txt ";
            if(type=="GIF"){
                RunCodec(work,source+"-vf palettegen=stats_mode=full -frames:v 1 -update 1 palette.png",token,null);
                RunCodec(work,source+"-i palette.png -filter_complex paletteuse=dither=sierra2_4a:diff_mode=rectangle "+
                    "-fps_mode passthrough -loop 0 -final_delay "+(last/10)+" -f gif \""+temp+"\"",token,null);
                return new FileInfo(temp).Length;
            }
            string options=type=="MP4"?"-vf pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:v libx264 -bf 0 -preset fast -crf 17 -pix_fmt yuv420p -movflags +faststart -f mp4":
                type=="APNG"?"-c:v apng -plays 0 -final_delay "+last+"/1000 -f apng":
                "-c:v libwebp -lossless 1 -pix_fmt bgra -loop 0 -f webp";
            RunCodec(work,source+"-an -fps_mode passthrough "+options+" \""+temp+"\"",token,null);
            if(type=="WebP" && i>1)SetWebpTiming(temp);
            return new FileInfo(temp).Length;
        }finally{
            // Only remove the files written for this invocation.
            for(int i=0;i<seq.Steps.Count;i++)File.Delete(Path.Combine(work,i+".png"));
            File.Delete(Path.Combine(work,"frames.txt"));
            File.Delete(Path.Combine(work,"palette.png"));
            Directory.Delete(work);
        }
    }
    // The WebP muxer infers the last delay from an earlier frame. Preserve
    // custom holds by filling the 24-bit duration field in every ANMF chunk.
    void SetWebpTiming(string path)
    {
        using(var s=File.Open(path,FileMode.Open,FileAccess.ReadWrite))
        using(var r=new BinaryReader(s)){
            int i=0;s.Position=12;
            while(s.Position+8<=s.Length){
                string tag=Encoding.ASCII.GetString(r.ReadBytes(4));
                long length=r.ReadUInt32(),next=s.Position+length+(length&1);
                if(next>s.Length)throw new InvalidDataException("WebP 数据不完整");
                if(tag=="ANMF"){
                    if(length<16 || i>=seq.Steps.Count)throw new InvalidDataException("WebP 帧数异常");
                    int ms=seq.Steps[i++].Ms;
                    s.Position+=12;s.WriteByte((byte)ms);s.WriteByte((byte)(ms>>8));s.WriteByte((byte)(ms>>16));
                }
                s.Position=next;
            }
            if(i!=seq.Steps.Count)throw new InvalidDataException("WebP 缺少画面");
        }
    }
}