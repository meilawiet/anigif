using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

// Compare complete composited frames before quantization. A pending block
// keeps its duration editable until the next visible change is known.
internal sealed class GifPacking
{
    readonly GifWriter writer;
    readonly int colors;
    readonly bool optimize;
    byte[] previous,current,pending;
    int delay;
    Point at;
    public int Count {get;private set;}
    public GifPacking(GifWriter writer,int colors,bool optimize)
    {
        this.writer=writer;this.colors=colors;this.optimize=optimize;
    }
    public void Flush()
    {
        if(pending==null)return;
        writer.Add(pending,delay,at.X,at.Y);
        Count++;pending=null;
    }
    public void Push(Bitmap image,int ticks,CancellationToken cancel)
    {
        Rectangle rect=new Rectangle(Point.Empty,image.Size);
        if(optimize){
            var diff=Difference(image,cancel);
            if(diff.IsEmpty && ticks+delay<=65535){delay+=ticks;return;}
            // Avoid changing palettes for a negligible saving.
            if(!diff.IsEmpty && (long)diff.Width*diff.Height*10<(long)image.Width*image.Height*9)rect=diff;
        }
        Flush();delay=ticks;at=rect.Location;
        if(rect.Size==image.Size)pending=WindowsQuantizer.Encode(image,colors);
        else using(var patch=image.Clone(rect,PixelFormat.Format24bppRgb))
            pending=WindowsQuantizer.Encode(patch,colors);
    }
    Rectangle Difference(Bitmap image,CancellationToken cancel)
    {
        int w=image.Width,h=image.Height;
        var full=new Rectangle(0,0,w,h);
        var data=image.LockBits(full,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
        int stride=data.Stride;
        try{
            if(current==null)current=new byte[checked(stride*h)];
            Marshal.Copy(data.Scan0,current,0,current.Length);
        }finally{image.UnlockBits(data);}
        byte[] a=previous,b=current;
        previous=b;current=a;
        if(a==null)return full;
        int x1=w,x2=-1,y1=h,y2=-1;
        for(int y=0;y<h;y++){
            if((y&127)==0)cancel.ThrowIfCancellationRequested();
            int offset=y*stride,last=offset+w*3-1,k=offset;
            while(k<=last && a[k]==b[k])k++;
            if(k>last)continue;
            while(last>k && a[last]==b[last])last--;
            x1=Math.Min(x1,(k-offset)/3);x2=Math.Max(x2,(last-offset)/3);
            y1=Math.Min(y1,y);y2=y;
        }
        return x2<0?Rectangle.Empty:Rectangle.FromLTRB(x1,y1,x2+1,y2+1);
    }
}