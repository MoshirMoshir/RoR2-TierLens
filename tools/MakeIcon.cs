// Draws the 256x256 icon.png used for Thunderstore and the Risk Of Options menu.
// Build and run with the .NET Framework compiler that ships with Windows:
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -r:System.Drawing.dll -out:MakeIcon.exe tools\MakeIcon.cs
//   MakeIcon.exe icon.png
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text.RegularExpressions;

static class MakeIcon
{
    const int Size = 256;

    // Lens-Maker's Glasses: frame and lenses traced from the item's 256px icon, smoothed into curves.
    // SVG path data in absolute M/C/Z commands only, in the item icon's own 256px coordinates.
    const string Frame =
        "M70.9 79.6C75.4 77 75.1 79.6 76.1 80.4C77.1 81.1 78.1 83.3 76.9 84.1C75.7 84.9 72.5 83.4 68.7 85.2" +
        "C64.8 87.1 58.8 91.4 53.8 95.3C48.9 99.2 42 105.4 39 108.5C36 111.5 36.1 112.5 35.9 113.5" +
        "C35.7 114.5 35.5 114.7 38 114.6C40.4 114.6 45.8 112.4 50.4 113.1C55 113.8 61.2 116.7 65.5 119" +
        "C69.9 121.3 72.8 123 76.5 127C80.2 131 84.9 139.5 87.7 142.8C90.6 146.1 91 145.9 93.6 146.9" +
        "C96.3 147.9 99.7 149.7 103.7 148.7C107.7 147.8 112.9 142.5 117.7 141.2C122.5 139.9 127.3 140.2 132.4 141.1" +
        "C137.6 142 143 143.8 148.7 146.8C154.3 149.8 161.9 156.8 166.3 159.2C170.6 161.6 172.4 161.3 174.9 161.2" +
        "C177.4 161.2 174.3 164.1 181.4 158.9C188.5 153.7 210.7 135 217.6 130.2C224.5 125.3 221.4 129.3 222.8 129.8" +
        "C224.2 130.4 227.2 132.2 226 133.7C224.9 135.2 220.2 136.2 216.2 138.7C212.2 141.2 209.4 142.1 202.1 148.6" +
        "C194.7 155 179.7 170.7 171.9 177.4C164.2 184.2 159.4 186.7 155.5 189C151.6 191.3 151.5 191 148.8 191.2" +
        "C146 191.5 142.4 191.5 138.9 190.6C135.3 189.7 132.4 188.9 127.7 185.8C122.9 182.7 115.1 176.4 110.5 172" +
        "C106 167.5 103.8 161.9 100.4 159.1C97.1 156.2 94.4 155.9 90.5 155C86.6 154.1 81.5 153.3 77.3 153.8" +
        "C73.1 154.3 69 156.8 65.3 157.8C61.5 158.7 58.7 159.4 54.9 159.4C51.2 159.4 46.2 159 42.7 157.8" +
        "C39.3 156.5 36.7 154.8 34.3 152.2C31.9 149.6 29.6 145.3 28.4 142.1C27.1 139 26.9 137.6 26.9 133.1" +
        "C26.9 128.5 24.7 121.1 28.4 114.9C32.1 108.6 42.1 101.5 49.2 95.7C56.3 89.8 66.4 82.1 70.9 79.6Z";

    const string Lenses =
        "M36.8 121.3C38.7 120.8 40.9 120.7 44 121.5C47.2 122.2 52.2 124.3 55.6 125.9C59 127.5 61.9 129.5 64.2 131.3" +
        "C66.5 133.2 68 135 69.5 137C71 139 72.5 141.4 73.2 143.2C73.9 145.1 74 146.7 73.5 148.4" +
        "C73.1 150 72.1 151.8 70.6 153.1C69.1 154.4 67.2 155.2 64.5 156C61.9 156.8 57.8 157.7 54.6 157.8" +
        "C51.4 158 47.9 157.5 45.5 157C43 156.5 41.8 156.1 39.8 154.7C37.8 153.4 35.3 151.2 33.6 148.9" +
        "C31.9 146.6 30.4 143.5 29.6 140.9C28.8 138.3 28.4 136 28.8 133.2C29.3 130.5 30.8 126.6 32.2 124.7" +
        "C33.5 122.7 34.8 121.9 36.8 121.3Z" +
        "M111.9 149.4C114.3 148.7 117.5 148.5 120.8 148.7C124.1 149 127.6 149.6 131.5 151C135.4 152.4 141.1 155.3 144.3 157.2" +
        "C147.6 159.1 149.1 160.4 151 162.5C152.9 164.6 154.7 167.4 155.7 169.8C156.7 172.2 157.3 174.2 157 176.8" +
        "C156.8 179.3 155.8 183 154.4 184.9C153.1 186.9 151.4 188 149.2 188.7C147 189.4 144.3 189.5 141.3 189.2" +
        "C138.3 188.8 134.1 187.6 131.1 186.4C128.2 185.1 127.1 184.5 123.7 181.8C120.3 179.1 113.6 173.1 110.5 170" +
        "C107.5 166.8 106.6 165.1 105.5 163C104.4 160.9 104.1 158.9 104.2 157.2C104.3 155.5 105 154 106.2 152.7" +
        "C107.5 151.4 109.4 150 111.9 149.4Z";

    // The S on the grade tag, as one open stroke.
    const string Letter = "M201 174C194 165 181 164 174 170C165 178 173 187 187 190C200 193 203 204 194 210C186 216 172 213 166 205";

    static void Main(string[] args)
    {
        Color tile = Color.FromArgb(28, 31, 39);
        Color cream = Color.FromArgb(242, 238, 230);
        Color frame = Color.FromArgb(47, 51, 61);
        Color lens = Color.FromArgb(142, 26, 34);
        Color sRed = Color.FromArgb(255, 79, 79);
        Color sInk = Color.FromArgb(255, 243, 238);

        using (Bitmap bmp = new Bitmap(Size, Size, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);

            using (GraphicsPath back = RoundRect(0, 0, Size, Size, 56))
            using (Brush b = new SolidBrush(tile))
                g.FillPath(b, back);

            // Glasses, centered: the item's light rim, a dark gap, then the frame and lenses.
            using (GraphicsPath body = Parse(Frame))
            using (GraphicsPath glass = Parse(Lenses))
            using (Matrix place = new Matrix())
            {
                place.Translate(2f, -10.5f);
                body.Transform(place);
                glass.Transform(place);
                Outline(g, body, cream, 26f);
                Outline(g, body, tile, 14f);
                using (Brush b = new SolidBrush(frame)) g.FillPath(b, body);
                using (Brush b = new SolidBrush(lens)) g.FillPath(b, glass);
            }

            // Grade tag in the bottom-right corner, cut out of the glasses by a tile-colored border.
            using (GraphicsPath cut = RoundRect(150, 150, 88, 88, 24))
            using (Brush b = new SolidBrush(tile))
                g.FillPath(b, cut);
            using (GraphicsPath tag = RoundRect(159, 159, 70, 70, 18))
            using (Brush b = new SolidBrush(sRed))
                g.FillPath(b, tag);
            using (GraphicsPath s = Parse(Letter))
            using (Matrix place = new Matrix())
            using (Pen pen = new Pen(sInk, 11f * 0.95f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                place.Translate(194f, 194f);
                place.Scale(0.95f, 0.95f);
                place.Translate(-184.5f, -188f);
                s.Transform(place);
                g.DrawPath(pen, s);
            }

            bmp.Save(args.Length > 0 ? args[0] : "icon.png", ImageFormat.Png);
        }
    }

    // Fills the shape grown by half the width on every side, with round corners.
    static void Outline(Graphics g, GraphicsPath path, Color color, float width)
    {
        using (Pen pen = new Pen(color, width) { LineJoin = LineJoin.Round })
        using (Brush fill = new SolidBrush(color))
        {
            g.DrawPath(pen, path);
            g.FillPath(fill, path);
        }
    }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        GraphicsPath p = new GraphicsPath();
        float d = r * 2;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // Reads SVG path data made of absolute M, C and Z commands, which is all the shapes above use.
    static GraphicsPath Parse(string data)
    {
        GraphicsPath path = new GraphicsPath(FillMode.Alternate);
        List<float> nums = new List<float>();
        PointF at = PointF.Empty;
        char command = '\0';
        foreach (Match m in Regex.Matches(data, @"[A-Za-z]|-?\d*\.?\d+"))
        {
            string t = m.Value;
            if (char.IsLetter(t[0]))
            {
                if (t != "M" && t != "C" && t != "Z") throw new FormatException("Unsupported path command " + t);
                if (nums.Count != 0) throw new FormatException("Incomplete " + command + " before " + t);
                command = t[0];
                if (command == 'Z') path.CloseFigure();
                continue;
            }
            if (command != 'M' && command != 'C') throw new FormatException("Number outside M or C: " + t);
            nums.Add(float.Parse(t, CultureInfo.InvariantCulture));
            if (command == 'M' && nums.Count == 2)
            {
                path.StartFigure();
                at = new PointF(nums[0], nums[1]);
                nums.Clear();
            }
            else if (command == 'C' && nums.Count == 6)
            {
                PointF end = new PointF(nums[4], nums[5]);
                path.AddBezier(at, new PointF(nums[0], nums[1]), new PointF(nums[2], nums[3]), end);
                at = end;
                nums.Clear();
            }
        }
        if (nums.Count != 0) throw new FormatException("Path data ends mid-command.");
        return path;
    }
}
