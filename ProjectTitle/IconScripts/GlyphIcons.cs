using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Gold glyph icons for NAV's Skills tab (skills without an item, and the shared perk set by stat).
// 128 px, transparent, gold gradient fill, dark-brown outline, soft drop shadow - one look for all.
public static class GlyphIcons
{
    const int S = 128;
    static readonly Color Light = Color.FromArgb(255, 246, 222, 150);
    static readonly Color Dark = Color.FromArgb(255, 176, 126, 46);
    static readonly Color Outline = Color.FromArgb(255, 52, 32, 16);

    public static void Make(string name, string outFolder)
    {
        using (var bmp = new Bitmap(S, S, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            using (GraphicsPath shape = Shape(name))
            {
                // shadow
                using (var m = new Matrix()) { m.Translate(3, 4); var sh = (GraphicsPath)shape.Clone(); sh.Transform(m);
                    using (var sb = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(sb, sh); sh.Dispose(); }
                using (var pen = new Pen(Outline, 7f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, shape);
                using (var fill = new LinearGradientBrush(new Rectangle(0, 8, S, S - 16), Light, Dark, 90f)) g.FillPath(fill, shape);
                using (var hi = new Pen(Color.FromArgb(110, 255, 250, 225), 1.6f) { LineJoin = LineJoin.Round }) g.DrawPath(hi, shape);
            }
            bmp.Save(System.IO.Path.Combine(outFolder, "Glyph_" + name + ".png"), ImageFormat.Png);
        }
    }

    // A thick stroked line as a filled outline (so it gets the same outline + fill).
    static GraphicsPath Stroke(GraphicsPath centre, float width, LineCap cap = LineCap.Round)
    {
        using (var pen = new Pen(Color.Black, width) { StartCap = cap, EndCap = cap, LineJoin = LineJoin.Round })
        {
            centre.Widen(pen);
        }
        return centre;
    }

    static GraphicsPath Union(params GraphicsPath[] parts)
    {
        var p = new GraphicsPath(FillMode.Winding);
        foreach (var part in parts) { p.AddPath(part, false); part.Dispose(); }
        return p;
    }

    static GraphicsPath Poly(params float[] xy)
    {
        var pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
        var p = new GraphicsPath(FillMode.Winding); p.AddPolygon(pts); return p;
    }

    static GraphicsPath Ellipse(float x, float y, float w, float h) { var p = new GraphicsPath(FillMode.Winding); p.AddEllipse(x, y, w, h); return p; }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath(FillMode.Winding);
        p.AddArc(x, y, r * 2, r * 2, 180, 90); p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
        p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90); p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
        p.CloseFigure(); return p;
    }

    static GraphicsPath Line(float width, params float[] xy)
    {
        var c = new GraphicsPath();
        var pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
        c.AddLines(pts);
        return Stroke(c, width);
    }

    static GraphicsPath Curve(float width, params float[] xy)
    {
        var c = new GraphicsPath();
        var pts = new PointF[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
        c.AddCurve(pts, 0.5f);
        return Stroke(c, width);
    }

    static GraphicsPath Shape(string name)
    {
        switch (name)
        {
            case "Sword": // blade up, cross-guard, grip, pommel
                return Union(Poly(64, 10, 74, 26, 72, 80, 56, 80, 54, 26), RoundRect(36, 80, 56, 10, 4), RoundRect(59, 88, 10, 20, 3), Ellipse(56, 104, 16, 16));
            case "Chevrons": // attack speed
                return Union(Poly(22, 30, 42, 30, 70, 64, 42, 98, 22, 98, 50, 64), Poly(58, 30, 78, 30, 106, 64, 78, 98, 58, 98, 86, 64));
            case "Bolt": // stamina
                return Poly(74, 8, 30, 70, 58, 70, 46, 120, 98, 50, 68, 50, 86, 8);
            case "Reach": // double arrow
                return Union(Poly(8, 64, 38, 36, 38, 54, 90, 54, 90, 36, 120, 64, 90, 92, 90, 74, 38, 74, 38, 92));
            case "Shield":
            {
                var p = new GraphicsPath(FillMode.Winding);
                p.AddLine(22, 20, 106, 20); p.AddBezier(106, 20, 108, 78, 88, 104, 64, 120); p.AddBezier(64, 120, 40, 104, 20, 78, 22, 20); p.CloseFigure();
                return p;
            }
            case "Hourglass":
                return Union(RoundRect(28, 12, 72, 12, 4), RoundRect(28, 104, 72, 12, 4), Poly(36, 24, 92, 24, 70, 64, 92, 104, 36, 104, 58, 64));
            case "Armor": // chestplate
                return Poly(30, 18, 50, 12, 64, 22, 78, 12, 98, 18, 112, 42, 98, 52, 96, 116, 32, 116, 30, 52, 16, 42);
            case "Heart":
            {
                var p = new GraphicsPath(FillMode.Winding);
                p.AddBezier(64, 112, 20, 80, 8, 56, 14, 38); p.AddBezier(14, 38, 22, 12, 56, 12, 64, 36);
                p.AddBezier(64, 36, 72, 12, 106, 12, 114, 38); p.AddBezier(114, 38, 120, 56, 108, 80, 64, 112); p.CloseFigure();
                return p;
            }
            case "Regen": // circular arrow
            {
                var arc = new GraphicsPath(); arc.AddArc(24, 24, 80, 80, 40, 290);
                return Union(Stroke(arc, 14, LineCap.Flat), Poly(86, 14, 112, 40, 80, 46));
            }
            case "Boot": // running boot with speed lines
                return Union(Poly(52, 14, 78, 14, 78, 70, 112, 84, 112, 106, 42, 106, 42, 80, 50, 70),
                    Line(8, 10, 52, 32, 52), Line(8, 6, 72, 30, 72), Line(8, 14, 92, 30, 92));
            case "JumpUp": // arrow up over the ground
                return Union(Poly(64, 6, 102, 46, 78, 46, 78, 92, 50, 92, 50, 46, 26, 46), RoundRect(14, 104, 100, 12, 5));
            case "Footprints":
                return Union(Ellipse(24, 56, 26, 44), Ellipse(26, 40, 8, 10), Ellipse(36, 36, 8, 10), Ellipse(46, 40, 7, 9),
                    Ellipse(70, 22, 26, 44), Ellipse(72, 6, 8, 10), Ellipse(82, 2, 8, 10), Ellipse(92, 6, 7, 9));
            case "Eye":
            {
                var lens = new GraphicsPath(FillMode.Alternate);
                lens.AddBezier(8, 64, 36, 22, 92, 22, 120, 64); lens.AddBezier(120, 64, 92, 106, 36, 106, 8, 64); lens.CloseFigure();
                lens.AddEllipse(46, 46, 36, 36); lens.AddEllipse(56, 56, 16, 16);
                return lens;
            }
            case "Waves":
                return Union(Curve(11, 10, 40, 32, 28, 54, 40, 76, 28, 98, 40, 118, 28), Curve(11, 10, 70, 32, 58, 54, 70, 76, 58, 98, 70, 118, 58),
                    Curve(11, 10, 100, 32, 88, 54, 100, 76, 88, 98, 100, 118, 88));
            case "Fist": // a clenched fist seen from the front
                return Union(RoundRect(26, 52, 76, 62, 16), Ellipse(26, 30, 22, 32), Ellipse(46, 24, 22, 32), Ellipse(66, 26, 22, 32), Ellipse(84, 34, 20, 28),
                    Poly(26, 70, 12, 60, 12, 84, 30, 96));
            case "Pickaxe":
            {
                var head = new GraphicsPath(); head.AddArc(14, 14, 100, 70, 200, 140);
                return Union(Stroke(head, 14), Line(12, 64, 18, 64, 120));
            }
            case "Arrow": // a flying arrow
                return Union(Line(7, 22, 106, 96, 32), Poly(110, 18, 106, 46, 96, 36, 82, 26), Poly(22, 106, 14, 88, 32, 80, 30, 96),
                    Poly(22, 106, 40, 114, 48, 96, 32, 96));
            case "Ward": // eight-pointed star - against the unclean
            {
                var p = new GraphicsPath(FillMode.Winding);
                var pts = new PointF[16];
                for (int i = 0; i < 16; i++) { double a = Math.PI * i / 8 - Math.PI / 2; float r = i % 2 == 0 ? 56 : 24; pts[i] = new PointF(64 + (float)(Math.Cos(a) * r), 64 + (float)(Math.Sin(a) * r)); }
                p.AddPolygon(pts);
                return p;
            }
            case "Dagger": // short wide blade, small guard
                return Union(Poly(64, 22, 76, 40, 72, 78, 56, 78, 52, 40), RoundRect(42, 78, 44, 9, 4), RoundRect(59, 86, 10, 18, 3), Ellipse(56, 100, 16, 14));
            case "Mace": // a studded club head on a haft
                return Union(Line(12, 40, 112, 74, 54), Ellipse(62, 14, 48, 48),
                    Poly(86, 4, 92, 16, 80, 16), Poly(116, 34, 104, 42, 104, 28), Poly(96, 66, 88, 56, 100, 54), Poly(56, 40, 68, 32, 68, 46));
            case "Spear":
                return Union(Line(8, 18, 116, 88, 30), Poly(112, 6, 108, 38, 98, 30, 86, 24), Poly(80, 36, 92, 48, 86, 52, 74, 42));
            case "Axe": // a broad bearded axe
            {
                var head = new GraphicsPath(FillMode.Winding);
                head.AddLine(60, 22, 76, 28); head.AddBezier(76, 28, 108, 18, 120, 40, 116, 70); head.AddBezier(116, 70, 100, 64, 86, 66, 78, 76);
                head.AddLine(78, 76, 64, 64); head.CloseFigure();
                return Union(Line(11, 30, 118, 74, 24), head);
            }
            case "Bow": // a drawn bow with an arrow
            {
                var limb = new GraphicsPath(); limb.AddArc(-6, 12, 96, 104, -70, 140);
                return Union(Stroke(limb, 10), Line(3, 22, 18, 52, 64, 22, 110), Line(6, 52, 64, 118, 64), Poly(122, 64, 106, 54, 106, 74), Poly(48, 64, 40, 54, 56, 58), Poly(48, 64, 40, 74, 56, 70));
            }
            case "Logs": // two stacked logs
                return Union(RoundRect(14, 30, 92, 30, 15), RoundRect(26, 68, 92, 30, 15), Ellipse(90, 30, 30, 30), Ellipse(102, 68, 30, 30));
            default:
                throw new ArgumentException(name);
        }
    }
}
