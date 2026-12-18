using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

// A timed capture keeps its small, bounded set of bitmaps in RAM. A manual
// capture writes independently decodable PNG frames to a session-local file.
internal sealed class CapturedFrames : IDisposable
{
    readonly List<Bitmap> memory=new List<Bitmap>();
    readonly List<long> ends=new List<long>{0};
    readonly FileStream cache;
    public readonly Size Size;
    public int Count { get { return cache==null ? memory.Count : ends.Count-1; } }
    public CapturedFrames(Size size,bool manual)
    {
        Size=size;
        if(manual)
        {
            string dir=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"capture-cache")).FullName;
            string path=Path.Combine(dir,Guid.NewGuid().ToString("N")+".frames");
            cache=new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose);
        }
    }
    // Ownership is transferred only on success.
    public void Add(Bitmap frame)
    {
        if(cache==null){memory.Add(frame);return;}
        using(var bytes=new MemoryStream()){
            frame.Save(bytes,ImageFormat.Png);
            cache.Write(bytes.GetBuffer(),0,(int)bytes.Length);
            ends.Add(cache.Position);
        }
        frame.Dispose();
    }
    public Bitmap Read(int index)
    {
        if(cache==null){
            var frame=memory[index];
            lock(frame) return frame.Clone(new Rectangle(Point.Empty,Size),PixelFormat.Format24bppRgb);
        }
        var bytes=new byte[checked((int)(ends[index+1]-ends[index]))];
        lock(cache){
            cache.Position=ends[index];
            int offset=0;
            while(offset<bytes.Length){
                int n=cache.Read(bytes,offset,bytes.Length-offset);
                if(n==0) throw new EndOfStreamException("录制缓存不完整");
                offset+=n;
            }
        }
        using(var stream=new MemoryStream(bytes,false))
        using(var image=new Bitmap(stream))
            return image.Clone(new Rectangle(Point.Empty,Size),PixelFormat.Format24bppRgb);
    }
    public void Dispose(){if(cache!=null)cache.Dispose();foreach(var image in memory)image.Dispose();memory.Clear();}
}