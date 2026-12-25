using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

/// <summary>The energy that turns in the ring while the gains come: one white picture, in the color of Qi or Physique.
/// Graphics needs 10 ms to turn a picture of this size smoothly. This needs about one, because the picture has only one channel.</summary>
public class Swirl : IDisposable
{
    byte[] light; int[] pixels; Bitmap picture; int size;
    readonly int[] colors = new int[256];

    /// <summary>The picture, turned clockwise. It is the same object each time, only drawn anew. `bright`: 0 to 1.</summary>
    public Bitmap Turned(int size, Color c, double degrees, double bright)
    {
        if (this.size != size) Load(size);
        Mix(c, Math.Max(0, Math.Min(1, bright)));
        double a = degrees * Math.PI / 180, mid = (size - 1) / 2.0, far = size / 2.0 - 1.5;
        int cos = (int)Math.Round(Math.Cos(a) * 65536), sin = (int)Math.Round(Math.Sin(a) * 65536), center = (int)(mid * 65536);
        for (int y = 0; y < size; y++)
        {
            double dy = y - mid; int half = (int)Math.Sqrt(Math.Max(0, far * far - dy * dy)), from = (int)Math.Ceiling(mid - half), to = (int)Math.Floor(mid + half), row = y * size;
            if (dy < -far || dy > far) continue;            // the corners stay empty
            // Where this pixel comes from, in 1/65536 of a pixel.
            int u = (int)(center + (from - mid) * cos + dy * sin), v = (int)(center - (from - mid) * sin + dy * cos);
            for (int x = from; x <= to; x++, u += cos, v -= sin)
            {
                int at = (v >> 16) * size + (u >> 16), fu = (u >> 8) & 255, fv = (v >> 8) & 255;
                int top = light[at] * (256 - fu) + light[at + 1] * fu, low = light[at + size] * (256 - fu) + light[at + size + 1] * fu;
                pixels[row + x] = colors[(top * (256 - fv) + low * fv) >> 16];
            }
        }
        BitmapData d = picture.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < size; y++) Marshal.Copy(pixels, y * size, d.Scan0 + y * d.Stride, size);
        picture.UnlockBits(d);
        return picture;
    }

    /// <summary>The color for each strength of the light. The strongest is nearly white.</summary>
    void Mix(Color c, double bright)
    {
        for (int n = 0; n < 256; n++)
        {
            double a = n * bright, hot = Math.Max(0, (n - 150) / 105.0) * .75;
            colors[n] = (int)a << 24 | (int)((c.R + (255 - c.R) * hot) * a / 255) << 16 | (int)((c.G + (255 - c.G) * hot) * a / 255) << 8 | (int)((c.B + (255 - c.B) * hot) * a / 255);
        }
    }

    void Load(int size)
    {
        if (picture != null) picture.Dispose();
        this.size = size; light = new byte[size * size]; pixels = new int[size * size]; picture = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
        using (Stream s = typeof(Swirl).Assembly.GetManifestResourceStream("swirl.png"))
        using (Bitmap full = new Bitmap(s))
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(full, new Rectangle(0, 0, size, size));
            }
            BitmapData d = b.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < size; y++) Marshal.Copy(d.Scan0 + y * d.Stride, pixels, y * size, size);
            b.UnlockBits(d);
        }
        for (int n = 0; n < light.Length; n++) { light[n] = (byte)pixels[n]; pixels[n] = 0; }
    }

    public void Dispose() { if (picture != null) picture.Dispose(); picture = null; size = 0; }
}
