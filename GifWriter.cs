using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Media.Imaging;
using System.Windows.Media;

// The first frame covers the canvas. Later frames may replace just the changed rectangle.
// A platform-specific quantizer supplies each image and its own palette.
internal sealed class GifWriter : IDisposable
{
    readonly BinaryWriter output;
    readonly int width, height;
    bool finished;
    public GifWriter(Stream stream, int w, int h)
    {
        output = new BinaryWriter(stream, Encoding.ASCII, true);
        width = w; height = h;
        output.Write(Encoding.ASCII.GetBytes("GIF89a"));
        output.Write((ushort)w); output.Write((ushort)h);
        output.Write(new byte[] { 0x70, 0, 0, 0x21, 0xff, 11 });
        output.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
        output.Write(new byte[] { 3, 1, 0, 0, 0 });
    }
    static void SkipBlocks(byte[] b, ref int p)
    {
        while (p < b.Length && b[p] != 0) p += 1 + b[p];
        if (p >= b.Length) throw new InvalidDataException("GIF 数据不完整");
        p++;
    }
    public void Add(byte[] b, int delay,int x=0,int y=0)
    {
        if (finished || b.Length < 13 || x<0 || y<0 || x+BitConverter.ToUInt16(b, 6)>width ||
            y+BitConverter.ToUInt16(b, 8)>height) throw new InvalidDataException("帧尺寸不匹配");
        int p = 13, palette = p, bits = b[10] & 7;
        bool hasPalette = (b[10] & 128) != 0;
        if (hasPalette) p += 3 * (2 << bits);
        while (b[p] == 0x21) { p += 2; SkipBlocks(b, ref p); }
        if (b[p++] != 0x2c) throw new InvalidDataException("缺少图像帧");
        int descriptor = p; p += 8;
        int flags = b[p++];
        if ((flags & 128) != 0)
        {
            hasPalette = true; bits = flags & 7; palette = p; p += 3 * (2 << bits);
        }
        if (!hasPalette) throw new InvalidDataException("缺少 GIF 调色板");
        int pixels = p++; SkipBlocks(b, ref p);
        output.Write(new byte[] { 0x21, 0xf9, 4, 4 });
        output.Write((ushort)Math.Max(2, Math.Min(65535, delay)));
        output.Write(new byte[] { 0, 0, 0x2c });
        output.Write((ushort)x);output.Write((ushort)y);
        output.Write(b, descriptor+4, 4);
        output.Write((byte)(128 | (flags & 64) | bits));
        output.Write(b, palette, 3 * (2 << bits));
        output.Write(b, pixels, p - pixels);
    }
    public void Dispose()
    {
        if (finished) return;
        finished = true;
        output.Write((byte)0x3b); output.Dispose();
    }
}

internal static class WindowsQuantizer
{
    public static byte[] Encode(Bitmap frame,int colors=256)
    {
        var data = frame.LockBits(new Rectangle(0, 0, frame.Width, frame.Height),
            ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        try
        {
            var source = BitmapSource.Create(frame.Width, frame.Height, 96, 96, PixelFormats.Bgr24,
                null, data.Scan0, data.Stride * frame.Height, data.Stride);
            var indexed = new FormatConvertedBitmap(source, PixelFormats.Indexed8, new BitmapPalette(source, colors), 0);
            var encoder = new GifBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(indexed));
            using (var bytes = new MemoryStream()) { encoder.Save(bytes); return bytes.ToArray(); }
        }
        finally { frame.UnlockBits(data); }
    }
}