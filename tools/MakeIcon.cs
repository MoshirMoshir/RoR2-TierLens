// Draws the 256x256 icon.png used for Thunderstore and the Risk Of Options menu.
// Build and run with the .NET Framework compiler that ships with Windows:
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -r:System.Drawing.dll -out:MakeIcon.exe tools\MakeIcon.cs
//   MakeIcon.exe icon.png
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

static class MakeIcon
{
    const int Size = 256;

    static void Main(string[] args)
    {
        Color sRed = Color.FromArgb(255, 79, 79);
        Color rim = Color.FromArgb(236, 190, 60);
        using (Bitmap bmp = new Bitmap(Size, Size))
        using (Graphics g = Graphics.FromImage(bmp))
        using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(24, 30, 44));

            // Grade stripes in the background, S to D, as on a tier list.
            Color[] grades =
            {
                sRed, Color.FromArgb(255, 154, 61), Color.FromArgb(255, 217, 61),
                Color.FromArgb(111, 217, 111), Color.FromArgb(91, 155, 224),
            };
            for (int i = 0; i < grades.Length; i++)
                using (Brush stripe = new SolidBrush(Color.FromArgb(70, grades[i])))
                    g.FillRectangle(stripe, 0, 8 + i * 34, Size, 26);

            // Lens: handle, glass and rim, with the grade letter inside.
            using (Pen handle = new Pen(rim, 26) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(handle, 160, 160, 222, 222);
            using (Brush glass = new SolidBrush(Color.FromArgb(235, 18, 22, 34)))
                g.FillEllipse(glass, 24, 24, 150, 150);
            using (Pen ring = new Pen(rim, 14))
                g.DrawEllipse(ring, 24, 24, 150, 150);
            using (Font letter = new Font("Segoe UI Black", 110f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Brush red = new SolidBrush(sRed))
                g.DrawString("S", letter, red, new RectangleF(24, 30, 150, 150), center);

            using (Font title = new Font("Segoe UI Black", 34f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Brush white = new SolidBrush(Color.White))
                g.DrawString("TIERLENS", title, white, new RectangleF(0, 200, 190, 50), center);

            bmp.Save(args.Length > 0 ? args[0] : "icon.png", ImageFormat.Png);
        }
    }
}
