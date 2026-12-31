using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PixelPunchPetApp
{
    public partial class PetWindow
    {
        // =====================================================================
        // CINEMA SUPER ARTS ENGINE (Unified Arcade Aesthetic · 100% Original)
        // 01 Skydive / 02 Booster Catch / 03 Cold-Jet Coupe / 04 Queue Slap
        // =====================================================================
        readonly Image film = new Image { Width = 460, Height = 340, IsHitTestVisible = false };
        DrawingContext ink;

        // --- Curated Frozen Palette (Obsidian-Terracotta Arcade Harmony) ---
        static SolidColorBrush MkBrush(byte a, byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            br.Freeze();
            return br;
        }
        static SolidColorBrush MkRgb(byte r, byte g, byte b) { return MkBrush(255, r, g, b); }
        static Pen MkPen(Brush b, double thick, bool round)
        {
            var p = new Pen(b, thick);
            if (round)
            {
                p.LineJoin = PenLineJoin.Round;
                p.StartLineCap = PenLineCap.Round;
                p.EndLineCap = PenLineCap.Round;
            }
            p.Freeze();
            return p;
        }
        static LinearGradientBrush MkGrad(double x0, double y0, double x1, double y1, params GradientStop[] stops)
        {
            var g = new LinearGradientBrush { StartPoint = new Point(x0, y0), EndPoint = new Point(x1, y1) };
            for (int i = 0; i < stops.Length; i++) g.GradientStops.Add(stops[i]);
            g.Freeze();
            return g;
        }
        static RadialGradientBrush MkRad(double cx, double cy, double rx, double ry, params GradientStop[] stops)
        {
            var g = new RadialGradientBrush
            {
                Center = new Point(cx, cy),
                GradientOrigin = new Point(cx, cy),
                RadiusX = rx,
                RadiusY = ry
            };
            for (int i = 0; i < stops.Length; i++) g.GradientStops.Add(stops[i]);
            g.Freeze();
            return g;
        }
        static Geometry MkGeo(string d) { var g = Geometry.Parse(d); g.Freeze(); return g; }
        static Geometry MkRectGeo(Rect r, double rx, double ry) { var g = new RectangleGeometry(r, rx, ry); g.Freeze(); return g; }

        static readonly Brush
            cInk = MkRgb(15, 19, 28),
            cShadow = MkBrush(115, 6, 8, 14),
            cIvory = MkRgb(248, 250, 252),
            cWarmWhite = MkRgb(255, 251, 235),
            cCoral = MkRgb(217, 119, 87),
            cCoralBright = MkRgb(249, 115, 22),
            cGold = MkRgb(245, 158, 11),
            cGoldLight = MkRgb(253, 230, 138),
            cMint = MkRgb(52, 211, 153),
            cCyan = MkRgb(56, 189, 248),
            cIce = MkRgb(186, 230, 253),
            cSlate900 = MkRgb(15, 23, 42),
            cSlate800 = MkRgb(30, 41, 59),
            cSlate700 = MkRgb(51, 65, 85),
            cSlate500 = MkRgb(100, 116, 139),
            cSlate300 = MkRgb(203, 213, 225),
            cSlate200 = MkRgb(226, 232, 240),
            cPillBg = MkBrush(226, 14, 17, 24),
            cPillEdge = MkBrush(195, 217, 119, 87),
            cPillHi = MkBrush(42, 255, 255, 255),
            cBlush = MkBrush(125, 244, 63, 94),
            cRedNeon = MkRgb(251, 113, 133),
            cRedDark = MkRgb(127, 29, 29);

        static readonly Pen
            pInk15 = MkPen(cInk, 1.5, true),
            pInk2 = MkPen(cInk, 2.0, true),
            pInk3 = MkPen(cInk, 3.2, true),
            pSlate1 = MkPen(cSlate500, 1.0, true),
            pSlate2 = MkPen(cSlate700, 2.0, true),
            pCord = MkPen(MkBrush(215, 241, 245, 249), 1.3, true),
            pPillBorder = MkPen(cPillEdge, 1.4, true);

        // --- Soft Volumetric Puffs (zero harsh edges) ---
        static readonly Brush
            puffAsh = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(165, 241, 245, 249), 0.0),
                new GradientStop(Color.FromArgb(95, 203, 213, 225), 0.45),
                new GradientStop(Color.FromArgb(24, 148, 163, 184), 0.78),
                new GradientStop(Color.FromArgb(0, 100, 116, 139), 1.0)),
            puffWarm = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(175, 254, 243, 199), 0.0),
                new GradientStop(Color.FromArgb(95, 217, 119, 87), 0.42),
                new GradientStop(Color.FromArgb(18, 148, 163, 184), 0.78),
                new GradientStop(Color.FromArgb(0, 100, 116, 139), 1.0)),
            puffCryo = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(175, 240, 249, 255), 0.0),
                new GradientStop(Color.FromArgb(100, 125, 211, 252), 0.45),
                new GradientStop(Color.FromArgb(24, 56, 189, 248), 0.78),
                new GradientStop(Color.FromArgb(0, 14, 165, 233), 1.0)),
            glowAmber = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(215, 255, 251, 235), 0.0),
                new GradientStop(Color.FromArgb(140, 251, 146, 60), 0.35),
                new GradientStop(Color.FromArgb(40, 217, 119, 87), 0.68),
                new GradientStop(Color.FromArgb(0, 217, 119, 87), 1.0)),
            glowCyan = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(215, 240, 249, 255), 0.0),
                new GradientStop(Color.FromArgb(120, 56, 189, 248), 0.40),
                new GradientStop(Color.FromArgb(0, 14, 165, 233), 1.0)),
            glowRuby = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(230, 254, 202, 202), 0.0),
                new GradientStop(Color.FromArgb(135, 239, 68, 68), 0.40),
                new GradientStop(Color.FromArgb(0, 220, 38, 38), 1.0)),
            glowMint = MkRad(0.5, 0.5, 0.5, 0.5,
                new GradientStop(Color.FromArgb(215, 209, 250, 229), 0.0),
                new GradientStop(Color.FromArgb(115, 52, 211, 153), 0.42),
                new GradientStop(Color.FromArgb(0, 16, 185, 129), 1.0));

        // --- Scene Backdrops & Materials ---
        static readonly Brush
            bgPadSky = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(12, 16, 28), 0.0),
                new GradientStop(Color.FromRgb(22, 26, 40), 0.55),
                new GradientStop(Color.FromRgb(42, 28, 26), 0.88),
                new GradientStop(Color.FromRgb(26, 20, 20), 1.0)),
            bgPadDeck = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(45, 52, 66), 0.0),
                new GradientStop(Color.FromRgb(24, 28, 38), 1.0)),
            bgCyber = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(9, 13, 26), 0.0),
                new GradientStop(Color.FromRgb(19, 24, 44), 0.58),
                new GradientStop(Color.FromRgb(36, 24, 38), 0.86),
                new GradientStop(Color.FromRgb(22, 20, 28), 1.0)),
            bgAsphalt = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(36, 38, 50), 0.0),
                new GradientStop(Color.FromRgb(18, 20, 28), 1.0)),
            bgSkyHigh = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(11, 21, 52), 0.0),
                new GradientStop(Color.FromRgb(24, 64, 124), 0.48),
                new GradientStop(Color.FromRgb(64, 138, 198), 0.82),
                new GradientStop(Color.FromRgb(147, 207, 242), 1.0)),
            bgSkyWarm = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(30, 58, 118), 0.0),
                new GradientStop(Color.FromRgb(74, 144, 204), 0.52),
                new GradientStop(Color.FromRgb(186, 224, 248), 0.86),
                new GradientStop(Color.FromRgb(253, 236, 210), 1.0)),
            bgDojo = MkRad(0.54, 0.46, 0.65, 0.65,
                new GradientStop(Color.FromRgb(42, 29, 24), 0.0),
                new GradientStop(Color.FromRgb(22, 20, 24), 0.62),
                new GradientStop(Color.FromRgb(12, 13, 18), 1.0)),
            bgDojoFloor = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(38, 33, 36), 0.0),
                new GradientStop(Color.FromRgb(18, 17, 22), 1.0));

        // --- Orbital Booster Materials ---
        static readonly Brush
            brStainless = MkGrad(0, 0, 1, 0,
                new GradientStop(Color.FromRgb(42, 52, 68), 0.0),
                new GradientStop(Color.FromRgb(148, 163, 184), 0.16),
                new GradientStop(Color.FromRgb(248, 250, 252), 0.31),
                new GradientStop(Color.FromRgb(203, 213, 225), 0.50),
                new GradientStop(Color.FromRgb(100, 116, 139), 0.72),
                new GradientStop(Color.FromRgb(30, 41, 59), 1.0)),
            brHeatShield = MkGrad(0, 0, 1, 0,
                new GradientStop(Color.FromRgb(24, 28, 38), 0.0),
                new GradientStop(Color.FromRgb(38, 44, 58), 0.45),
                new GradientStop(Color.FromRgb(15, 19, 28), 1.0)),
            brSteelBar = MkGrad(0, 0, 1, 0,
                new GradientStop(Color.FromRgb(51, 65, 85), 0.0),
                new GradientStop(Color.FromRgb(148, 163, 184), 0.45),
                new GradientStop(Color.FromRgb(30, 41, 59), 1.0)),
            brFlameOuter = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromArgb(245, 251, 146, 60), 0.0),
                new GradientStop(Color.FromArgb(195, 217, 119, 87), 0.52),
                new GradientStop(Color.FromArgb(0, 234, 88, 12), 1.0)),
            brFlameCore = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromArgb(255, 255, 255, 255), 0.0),
                new GradientStop(Color.FromArgb(230, 254, 240, 138), 0.55),
                new GradientStop(Color.FromArgb(0, 251, 191, 36), 1.0));

        // --- Hover Coupe Materials ---
        static readonly Brush
            brCoupeBody = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(127, 29, 29), 0.0),
                new GradientStop(Color.FromRgb(220, 38, 38), 0.28),
                new GradientStop(Color.FromRgb(239, 68, 68), 0.44),
                new GradientStop(Color.FromRgb(185, 28, 28), 0.62),
                new GradientStop(Color.FromRgb(88, 18, 24), 0.92),
                new GradientStop(Color.FromRgb(28, 14, 18), 1.0)),
            brCoupeGlass = MkGrad(0, 0, 1, 1,
                new GradientStop(Color.FromRgb(15, 23, 42), 0.0),
                new GradientStop(Color.FromRgb(30, 58, 95), 0.48),
                new GradientStop(Color.FromRgb(12, 19, 34), 1.0)),
            brCoupeRim = MkRad(0.45, 0.45, 0.55, 0.55,
                new GradientStop(Color.FromRgb(226, 232, 240), 0.0),
                new GradientStop(Color.FromRgb(100, 116, 139), 0.65),
                new GradientStop(Color.FromRgb(30, 41, 59), 1.0));

        // --- Skydive & Nova Crownless Dome Materials ---
        static readonly Brush
            brNovaDome = MkRad(0.36, 0.28, 0.68, 0.68,
                new GradientStop(Color.FromRgb(254, 243, 199), 0.0),
                new GradientStop(Color.FromRgb(253, 224, 71), 0.34),
                new GradientStop(Color.FromRgb(245, 158, 11), 0.72),
                new GradientStop(Color.FromRgb(217, 119, 87), 1.0)),
            brChuteCoral = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(238, 144, 108), 0.0),
                new GradientStop(Color.FromRgb(217, 119, 87), 0.48),
                new GradientStop(Color.FromRgb(166, 74, 46), 1.0)),
            brChuteCream = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(255, 252, 242), 0.0),
                new GradientStop(Color.FromRgb(254, 243, 199), 0.55),
                new GradientStop(Color.FromRgb(224, 200, 152), 1.0)),
            brChuteUnder = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(78, 34, 24), 0.0),
                new GradientStop(Color.FromRgb(36, 20, 22), 1.0)),
            brCloudTop = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(255, 255, 255), 0.0),
                new GradientStop(Color.FromRgb(236, 244, 252), 0.65),
                new GradientStop(Color.FromRgb(196, 216, 238), 1.0)),
            brMeadow = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(56, 82, 74), 0.0),
                new GradientStop(Color.FromRgb(28, 42, 42), 1.0));

        // --- Swarm Bot Materials ---
        static readonly Brush
            brBotShell = MkGrad(0, 0, 1, 1,
                new GradientStop(Color.FromRgb(248, 250, 252), 0.0),
                new GradientStop(Color.FromRgb(226, 232, 240), 0.52),
                new GradientStop(Color.FromRgb(148, 163, 184), 1.0)),
            brBotArmor = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(236, 140, 104), 0.0),
                new GradientStop(Color.FromRgb(217, 119, 87), 0.55),
                new GradientStop(Color.FromRgb(166, 74, 46), 1.0)),
            brVisor = MkGrad(0, 0, 0, 1,
                new GradientStop(Color.FromRgb(15, 23, 42), 0.0),
                new GradientStop(Color.FromRgb(30, 41, 59), 0.6),
                new GradientStop(Color.FromRgb(12, 18, 32), 1.0));

        // --- Geometries ---
        static readonly Geometry
            geoStageClip = MkRectGeo(new Rect(9, 9, 442, 253), 14, 14),
            geoBoosterNose = MkGeo("M-19,0 C-19,-20 -11,-40 0,-52 C11,-40 19,-20 19,0 Z"),
            geoBoosterFlapFwdL = MkGeo("M-19,-118 L-31,-107 L-31,-94 L-19,-91 Z"),
            geoBoosterFlapFwdR = MkGeo("M19,-118 L31,-107 L31,-94 L19,-91 Z"),
            geoBoosterFlapAftL = MkGeo("M-19,-38 L-33,-22 L-33,-4 L-19,-2 Z"),
            geoBoosterFlapAftR = MkGeo("M19,-38 L33,-22 L33,-4 L19,-2 Z"),
            geoCoupeShell = MkGeo("M-74,10 L-76,0 C-75,-7 -65,-11 -46,-13 C-24,-31 10,-33 36,-13 C58,-11 73,-5 77,6 L76,14 C65,18 46,18 28,18 L-56,18 C-68,18 -73,15 -74,10 Z"),
            geoCoupeCanopy = MkGeo("M-38,-12 C-20,-29 8,-30 31,-12 L10,-9 L-32,-9 Z"),
            geoCoupeVent = MkGeo("M-26,0 L-10,-4 L-8,6 L-28,7 Z"),
            geoNovaCrownClip = MkRectGeo(new Rect(-88, -104, 176, 56), 0, 0),
            geoNovaLowerClip = MkRectGeo(new Rect(-88, -48, 176, 152), 0, 0),
            geoCursor = MkGeo("M0,0 L0,29 L7,22 L13,34 L18,31 L12,20 L22,20 Z"),
            geoSparkle4 = MkGeo("M0,-10 Q2,-2 10,0 Q2,2 0,10 Q-2,2 -10,0 Q-2,-2 0,-10 Z");

        // --- Easing & Timing Math ---
        static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        static double Phase(double t, double start, double length) { return Clamp01((t - start) / length); }
        static double EaseOutCubic(double u) { u = Clamp01(u); double a = 1 - u; return 1 - a * a * a; }
        static double EaseInCubic(double u) { u = Clamp01(u); return u * u * u; }
        static double EaseOutQuart(double u) { u = Clamp01(u); double a = 1 - u; return 1 - a * a * a * a; }
        static double EaseInOutCubic(double u) { u = Clamp01(u); return u < 0.5 ? 4 * u * u * u : 1 - Math.Pow(-2 * u + 2, 3) / 2.0; }
        static double EaseOutBack(double u, double s) { u = Clamp01(u); double a = u - 1; return 1 + (s + 1) * a * a * a + s * a * a; }

        // --- Core Drawing Helpers ---
        void Box(Brush b, double x, double y, double w, double h, double r) { ink.DrawRoundedRectangle(b, null, new Rect(x, y, w, h), r, r); }
        void Box(Brush b, double x, double y, double w, double h) { ink.DrawRectangle(b, null, new Rect(x, y, w, h)); }
        void BoxOutline(Brush b, Pen p, double x, double y, double w, double h, double r) { ink.DrawRoundedRectangle(b, p, new Rect(x, y, w, h), r, r); }
        void Ball(Brush b, double x, double y, double rx, double ry) { ink.DrawEllipse(b, null, new Point(x, y), rx, ry); }
        void BallOutline(Brush b, Pen p, double x, double y, double rx, double ry) { ink.DrawEllipse(b, p, new Point(x, y), rx, ry); }
        void Bar(Pen p, double x0, double y0, double x1, double y1) { ink.DrawLine(p, new Point(x0, y0), new Point(x1, y1)); }
        void Pose(double x, double y, double s, double angle)
        {
            ink.PushTransform(new TranslateTransform(x, y));
            ink.PushTransform(new RotateTransform(angle));
            ink.PushTransform(new ScaleTransform(s, s));
        }
        void EndPose() { ink.Pop(); ink.Pop(); ink.Pop(); }

        void DrawSoftPuff(Brush puffBrush, double x, double y, double rx, double ry, double opacity)
        {
            if (opacity <= 0.01 || rx <= 0.5 || ry <= 0.5) return;
            ink.PushOpacity(Clamp01(opacity));
            Ball(puffBrush, x, y, rx, ry);
            ink.Pop();
        }

        void DrawSparkle(double x, double y, double scale, double rotDeg, Brush fill, double opacity)
        {
            if (opacity <= 0.01 || scale <= 0.02) return;
            ink.PushOpacity(Clamp01(opacity));
            Pose(x, y, scale, rotDeg);
            ink.DrawGeometry(fill, null, geoSparkle4);
            EndPose();
            ink.Pop();
        }

        void DrawHitSpark(double x, double y, double scale, double rotDeg, double opacity)
        {
            if (opacity <= 0.01 || scale <= 0.02) return;
            ink.PushOpacity(Clamp01(opacity));
            Pose(x, y, scale, rotDeg);
            ink.DrawImage(_imgs["fx-hitspark.png"], new Rect(-56, -56, 112, 112));
            EndPose();
            ink.Pop();
        }

        void DrawDizzyStars(double cx, double cy, double rx, double ry, double t, double opacity)
        {
            if (opacity <= 0.02) return;
            ink.PushOpacity(Clamp01(opacity));
            for (int i = 0; i < 3; i++)
            {
                double a = t * 5.2 + i * (Math.PI * 2.0 / 3.0);
                double sx = cx + Math.Cos(a) * rx;
                double sy = cy + Math.Sin(a) * ry;
                double depth = 0.65 + 0.35 * Math.Sin(a);
                DrawSparkle(sx, sy, 0.55 * depth, t * 90 + i * 45, i % 2 == 0 ? cGoldLight : cCoral, 0.95);
            }
            ink.Pop();
        }

        void DrawStagePill(string tag, string label, double cx, double y, Brush dotBrush, double opacity)
        {
            if (opacity <= 0.02) return;
            var ftTag = string.IsNullOrEmpty(tag) ? null : new FormattedText(
                tag, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(TermMono, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                10.5, cGoldLight, 1.0);
            var ftLbl = new FormattedText(
                label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(PixelUiFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                12.0, cWarmWhite, 1.0);
            double padL = 12, padR = 13, gap = (ftTag != null ? 8 : 0);
            double dotW = 10;
            double totalW = padL + dotW + (ftTag != null ? ftTag.Width + gap : 0) + ftLbl.Width + padR;
            double h = 24;
            double left = cx - totalW / 2.0;

            ink.PushOpacity(Clamp01(opacity));
            BoxOutline(cPillBg, pPillBorder, left, y, totalW, h, 12);
            Box(cPillHi, left + 8, y + 1.5, totalW - 16, 1.2, 0.6);
            Ball(dotBrush, left + 12, y + h / 2.0, 3.2, 3.2);
            double curX = left + padL + dotW;
            if (ftTag != null)
            {
                ink.DrawText(ftTag, new Point(curX, y + (h - ftTag.Height) / 2.0 + 0.5));
                curX += ftTag.Width + gap;
                Bar(MkPen(MkBrush(90, 248, 250, 252), 1.0, false), curX - 4, y + 6, curX - 4, y + h - 6);
            }
            ink.DrawText(ftLbl, new Point(curX, y + (h - ftLbl.Height) / 2.0));
            ink.Pop();
        }

        void DrawComicPop(string text, double x, double y, double scale, double rotDeg, Brush fill, double opacity)
        {
            if (opacity <= 0.02 || scale <= 0.05) return;
            var ft = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(TermMono, FontStyles.Italic, FontWeights.Black, FontStretches.Normal),
                17.0, fill, 1.0);
            var geo = ft.BuildGeometry(new Point(-ft.Width / 2.0, -ft.Height / 2.0));
            ink.PushOpacity(Clamp01(opacity));
            Pose(x, y, scale, rotDeg);
            ink.DrawGeometry(null, MkPen(cInk, 4.2, true), geo);
            ink.DrawGeometry(fill, null, geo);
            EndPose();
            ink.Pop();
        }

        // Fixed layering: ALWAYS draw Nova's head FIRST, then rig-suit.png ON TOP so collar cleanly covers neck!
        void DrawNova(double x, double y, double scale, double bodyAngle, string headKey,
            double headDx, double headDy, double headRot, double headSx, double headSy,
            bool crownlessMode, double blushAlpha)
        {
            var rect = new Rect(-88, -104, 176, 208);
            Pose(x, y, scale, bodyAngle);

            // Head transform anchored at neck collar joint (0, 32)
            ink.PushTransform(new TranslateTransform(headDx, headDy));
            ink.PushTransform(new TranslateTransform(0, 32));
            ink.PushTransform(new RotateTransform(headRot));
            ink.PushTransform(new ScaleTransform(headSx, headSy));
            ink.PushTransform(new TranslateTransform(0, -32));

            if (crownlessMode)
            {
                // Bare shiny golden robot dome when golden crown pops off in Skydive!
                BallOutline(brNovaDome, pInk3, 0, -24, 60, 36);
                // Glossy anime dome specular shine
                ink.PushOpacity(0.68);
                Ball(cWarmWhite, -20, -44, 14, 6);
                ink.Pop();
                // Cute tiny bare crown-mount stud on top
                BoxOutline(cSlate300, pInk2, -7, -64, 14, 7, 3);
                // Clip head sprite below crown base (y = -48) so ZERO crown spikes remain!
                ink.PushClip(geoNovaLowerClip);
                ink.DrawImage(_imgs[headKey], rect);
                ink.Pop();
            }
            else
            {
                ink.DrawImage(_imgs[headKey], rect);
            }

            if (blushAlpha > 0.02)
            {
                ink.PushOpacity(Clamp01(blushAlpha));
                Ball(cBlush, -36, -6, 12, 7);
                Ball(cBlush, 36, -6, 12, 7);
                ink.Pop();
            }

            ink.Pop(); ink.Pop(); ink.Pop(); ink.Pop(); ink.Pop();

            // Suit collar ALWAYS on top of neck!
            ink.DrawImage(_imgs["rig-suit.png"], rect);
            EndPose();
        }

        void Rattle(double t, double start, double dur, double amp)
        {
            double p = Phase(t, start, dur);
            if (p > 0 && p < 1)
            {
                double power = amp * (1.0 - p);
                _shakeTx.X = power * Math.Sin(48.0 * p);
                _shakeTx.Y = power * Math.Cos(37.0 * p) * 0.85;
            }
        }

        void Cinema(double dt)
        {
            double t = _superTimer;
            if (t >= 6.8) { CompleteSuperRecovery(dt, t - 6.8, 0.65); return; }
            _rigRoot.Opacity = 0;
            _superAura.Opacity = (t < 0.22) ? (t / 0.22) * 0.95 : (t > 6.35 ? Math.Max(0, 0.95 * (1.0 - (t - 6.35) / 0.45)) : 0.95);
            _power = Math.Max(0, 100.0 * (1.0 - t / 1.35));

            var group = new DrawingGroup();
            using (ink = group.Open())
            {
                Box(Brushes.Transparent, 0, 0, 460, 340);
                ink.PushClip(geoStageClip);
                if (_currentSuper == SuperArtType.FlyerAbduct) Road(t);
                else if (_currentSuper == SuperArtType.Skydive) Dive(t);
                else if (_currentSuper == SuperArtType.RocketSeat) Catch(t);
                else if (_currentSuper == SuperArtType.QueueSlap) Lineup(t);
                // Crisp subtle inner rim polish
                ink.DrawRoundedRectangle(null, MkPen(MkBrush(52, 248, 250, 252), 1.0, false), new Rect(9.5, 9.5, 441, 252), 13.5, 13.5);
                ink.Pop();
            }
            group.Freeze();
            film.Source = new DrawingImage(group);
        }

        // =====================================================================
        // SUPER 02: ORBITAL BOOSTER CATCH · 火箭坐头 + 机械筷子回收
        // =====================================================================
        void DrawTrussSegment(double length, double halfW)
        {
            BoxOutline(cSlate900, pInk15, 0, -halfW, length, halfW * 2, 1.5);
            double step = 15.0;
            var penDiag = MkPen(cSlate500, 1.6, true);
            var penBack = MkPen(cSlate700, 1.2, true);
            for (double x = 0; x < length - 4; x += step)
            {
                double x2 = Math.Min(length, x + step);
                Bar(penBack, x, halfW - 1.5, x2, -halfW + 1.5);
                Bar(penDiag, x, -halfW + 1.5, x2, halfW - 1.5);
                Bar(pSlate1, x2, -halfW + 1, x2, halfW - 1);
            }
            Box(cSlate300, 0, -halfW, length, 2.2);
            Box(cSlate700, 0, halfW - 2.6, length, 2.6);
            BoxOutline(null, pInk15, 0, -halfW, length, halfW * 2, 1.5);
        }

        void DrawBoosterHull(double burn, double t)
        {
            // 3 Bell Nozzles + Luminous Mach-Diamond Retro Plume
            for (int i = -1; i <= 1; i++)
            {
                double nx = i * 9.5;
                var bell = MkGeo("M-4.5,-8 L-3.2,0 L3.2,0 L4.5,-8 Z");
                Pose(nx, 2, 1, 0);
                ink.DrawGeometry(cSlate800, pInk15, bell);
                if (burn > 0.02)
                {
                    double flicker = 0.88 + 0.12 * Math.Sin(54 * t + i * 2.1);
                    double len = burn * (62 + (i == 0 ? 12 : 0)) * flicker;
                    double w = burn * (i == 0 ? 7.5 : 6.0);
                    DrawSoftPuff(glowAmber, 0, len * 0.34, w * 2.3, len * 0.52, 0.52 * burn);
                    var plume = new StreamGeometry();
                    using (var sg = plume.Open())
                    {
                        sg.BeginFigure(new Point(-w * 0.55, 0), true, true);
                        sg.QuadraticBezierTo(new Point(-w * 0.9, len * 0.42), new Point(0, len), true, false);
                        sg.QuadraticBezierTo(new Point(w * 0.9, len * 0.42), new Point(w * 0.55, 0), true, false);
                    }
                    ink.DrawGeometry(brFlameOuter, null, plume);
                    var core = new StreamGeometry();
                    using (var sg = core.Open())
                    {
                        sg.BeginFigure(new Point(-w * 0.32, 0), true, true);
                        sg.QuadraticBezierTo(new Point(-w * 0.45, len * 0.32), new Point(0, len * 0.68), true, false);
                        sg.QuadraticBezierTo(new Point(w * 0.45, len * 0.32), new Point(w * 0.32, 0), true, false);
                    }
                    ink.DrawGeometry(brFlameCore, null, core);
                    for (int m = 1; m <= 3; m++)
                    {
                        double my = len * (0.16 * m);
                        double mr = Math.Max(1.0, (4 - m) * 1.1 * burn);
                        DrawSparkle(0, my, mr * 0.28, 0, cWarmWhite, 0.85 * burn);
                    }
                }
                EndPose();
            }

            // Forward & Aft Aero Flaps
            ink.DrawGeometry(brSteelBar, pInk15, geoBoosterFlapFwdL);
            ink.DrawGeometry(brSteelBar, pInk15, geoBoosterFlapFwdR);
            ink.DrawGeometry(brSteelBar, pInk15, geoBoosterFlapAftL);
            ink.DrawGeometry(brSteelBar, pInk15, geoBoosterFlapAftR);
            Bar(MkPen(cCoral, 1.4, true), -28, -16, -21, -14);
            Bar(MkPen(cCoral, 1.4, true), 21, -14, 28, -16);

            // Sleek Brushed Stainless Steel Cylinder + Nosecone
            Box(brStainless, -19, -124, 38, 124);
            Pose(0, -124, 1, 0);
            ink.DrawGeometry(brStainless, null, geoBoosterNose);
            EndPose();

            // Thermal Ceramic Heat-Shield Right Side
            ink.PushClip(new RectangleGeometry(new Rect(6, -176, 14, 176)));
            Box(brHeatShield, -19, -124, 38, 124);
            Pose(0, -124, 1, 0);
            ink.DrawGeometry(brHeatShield, null, geoBoosterNose);
            EndPose();
            ink.Pop();

            // Weld Seam Rings & Specular Ribbon
            var penWeld = MkPen(MkBrush(110, 51, 65, 85), 0.9, false);
            for (int y = -18; y >= -114; y -= 14) Bar(penWeld, -18.5, y, 18.5, y);
            Box(MkBrush(95, 255, 255, 255), -9.5, -122, 3.2, 118, 1.5);
            Box(cSlate900, -19.5, -12, 39, 9);
            Box(cCoral, -15, -104, 10, 3.2, 1);
            Box(cSlate200, -15, -99, 7, 1.8, 0.8);

            // Crisp Outer Ink Outline
            var hullOutline = MkGeo("M-19,0 L-19,-124 C-19,-144 -11,-164 0,-176 C11,-164 19,-144 19,-124 L19,0 Z");
            ink.DrawGeometry(null, pInk2, hullOutline);

            // Side Catch-Pin Lugs (aligned to chopstick pads at y = -88)
            for (int s = -1; s <= 1; s += 2)
            {
                BoxOutline(cSlate300, pInk15, s * 19 - (s > 0 ? 1 : 5), -95, 6, 14, 2);
                Box(cGold, s * 19 - (s > 0 ? 0 : 4), -90, 4, 4, 1);
            }
        }

        void Catch(double t)
        {
            bool hitStop = (t >= 2.22 && t < 2.31);
            double te = hitStop ? 2.22 : t;

            double wide = EaseOutCubic(Phase(te, 0.0, 0.86));
            double desc = EaseOutCubic(Phase(te, 0.72, 1.18));
            double drop = EaseInCubic(Phase(te, 1.92, 0.30));
            double clamp = EaseOutBack(Phase(te, 2.66, 0.82), 0.75);
            double sink = EaseOutCubic(Phase(te, 3.48, 0.22)) - 0.45 * EaseOutCubic(Phase(te, 3.70, 0.38));
            double lift = EaseInOutCubic(Phase(te, 4.58, 1.42));
            double spring = Phase(te, 4.82, 1.25);

            double burn = EaseOutCubic(Phase(te, 0.82, 0.24)) * (1.0 - EaseOutCubic(Phase(te, 1.76, 0.24)));
            double baseY = -12 + 122 * desc + 75 * drop + 8 * sink - 225 * lift;

            Rattle(t, 2.24, 0.28, 6.5);
            if (t >= 3.48) Rattle(t, 3.48, 0.22, 3.5);
            if (t >= 2.22) _hp = Math.Max(15, 100.0 - 85.0 * EaseOutCubic(Phase(t, 2.22, 0.25)));

            // 1. Launch-Pad Twilight Sky + Stars + Concrete Deck
            Box(bgPadSky, 9, 9, 442, 253);
            for (int i = 0; i < 16; i++)
            {
                double sx = 24 + (i * 97) % 412;
                double sy = 20 + (i * 43) % 108;
                double tw = 0.28 + 0.32 * Math.Sin(t * 2.8 + i * 1.7);
                ink.PushOpacity(tw);
                Ball(cWarmWhite, sx, sy, (i % 3 == 0) ? 1.3 : 0.9, (i % 3 == 0) ? 1.3 : 0.9);
                ink.Pop();
            }
            DrawSoftPuff(glowAmber, 230, 248, 220, 42, 0.16 + 0.22 * burn);
            Box(bgPadDeck, 9, 242, 442, 22);
            Bar(MkPen(MkBrush(130, 217, 119, 87), 1.4, false), 9, 242, 451, 242);
            for (int i = 0; i < 11; i++)
                Box(MkBrush(75, 245, 158, 11), 24 + i * 40, 246, 16, 3, 1);

            // 2. Twin Steel Catch Towers
            for (int side = -1; side <= 1; side += 2)
            {
                double tx = 230 + side * (252 - 78 * wide);
                Pose(tx, 244, 1, -90);
                DrawTrussSegment(198, 9.5);
                EndPose();
                BoxOutline(cSlate700, pInk15, tx - 22, 236, 44, 11, 2.5);
                Box(cSlate300, tx - 18, 237.5, 36, 2, 1);
                Bar(MkPen(cSlate300, 1.5, false), tx - side * 11, 52, tx - side * 11, 236);
                for (int k = 0; k < 4; k++)
                    Box(MkBrush(170, 245, 158, 11), tx - 7, 74 + k * 42, 14, 2.5, 1);
                bool blink = Math.Sin(t * 10.0) > -0.15;
                if (blink) DrawSoftPuff(glowRuby, tx, 42, 15, 15, 0.72);
                BallOutline(blink ? cRedNeon : cRedDark, pInk15, tx, 42, 4.8, 4.8);
                if (blink) Ball(cWarmWhite, tx - 1.2, 40.8, 1.6, 1.6);
            }

            // 3. Nova on Launch Pad (comical squash under booster & elastic rebound!)
            double dScale = 0.90 - 0.32 * wide + 0.14 * EaseOutCubic(Phase(te, 5.15, 1.0));
            double dFootY = 244;
            double squash = drop * (1.0 - EaseOutCubic(Phase(te, 4.78, 0.18)));
            double bounce = (spring > 0) ? Math.Sin(spring * Math.PI * 3.0) * Math.Pow(1.0 - spring, 2.2) : 0;

            DrawSoftPuff(cShadow, 230, 244, 48 + 18 * desc, 7.5, 0.75);

            string dHead = "head-surprised.png";
            if (te >= 1.75 && te < 2.22) dHead = "head-hysterical.png";
            else if (te >= 2.22 && te < 4.78) dHead = "head-impact-up.png";
            else if (te >= 4.78) dHead = "head-blackeye.png";

            double headSx = 1.0 + 0.24 * squash - 0.14 * bounce;
            double headSy = 1.0 - 0.50 * squash + 0.22 * bounce;
            double headDy = 28.0 * squash - 22.0 * bounce;
            DrawNova(230, dFootY - 104 * dScale, dScale, 0, dHead, 0, headDy, 3.5 * bounce, headSx, headSy, false, squash * 0.45);

            if (te > 4.95)
            {
                double starA = EaseOutCubic(Phase(te, 4.95, 0.35));
                DrawDizzyStars(230, dFootY - 186 * dScale, 38, 9, t, starA);
            }

            // 4. Low-Profile Ground-Wash Exhaust Mist (keeps Nova's face 100% readable)
            if (t > 0.95 && t < 3.05)
            {
                double q = Phase(t, 0.95, 2.10);
                double env = Math.Sin(q * Math.PI);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        double u = ((i / 10.0) + t * 1.15) % 1.0;
                        double px = 230 + side * (34 + 155 * u);
                        double py = 240 - 18 * Math.Sin(u * Math.PI) + 3.5 * Math.Sin(i * 3.1 + t * 6);
                        double rx = 16 + 30 * u;
                        double ry = 9 + 13 * u;
                        DrawSoftPuff(i % 2 == 0 ? puffAsh : puffWarm, px, py, rx, ry, 0.48 * env * (1.0 - u * 0.85));
                    }
                }
            }

            // 5. Orbital Booster Vehicle
            Pose(230, baseY, 1.0, 0);
            DrawBoosterHull(burn, t);
            EndPose();

            // 6. Touchdown Impact Spark + Dual Shockwave Rings
            if (t >= 2.22 && t < 2.75)
            {
                double iq = Phase(t, 2.22, 0.53);
                double ringE = EaseOutQuart(iq);
                ink.PushOpacity(1.0 - ringE);
                ink.DrawEllipse(null, MkPen(cGoldLight, 3.2 * (1.0 - ringE) + 0.5, true), new Point(230, 186), 18 + 155 * ringE, 6 + 26 * ringE);
                ink.DrawEllipse(null, MkPen(cCoral, 1.8 * (1.0 - ringE) + 0.3, true), new Point(230, 186), 10 + 110 * ringE, 4 + 18 * ringE);
                ink.Pop();
                if (t < 2.48)
                {
                    double sp = Phase(t, 2.22, 0.26);
                    DrawHitSpark(230, 182, 0.55 + 0.45 * EaseOutCubic(sp), 12 + sp * 45, 1.0 - sp);
                }
            }

            // 7. Mechanical Chopsticks Catch Arms
            bool locked = (t >= 3.48);
            double armY = 97 + 8 * sink - 225 * lift;
            for (int side = -1; side <= 1; side += 2)
            {
                double tx = 230 + side * (252 - 78 * wide);
                double armLen = 34 + 113 * clamp;
                Pose(tx, armY, 1, 0);
                ink.PushTransform(new ScaleTransform(-side, 1));
                BoxOutline(cSlate700, pInk15, -13, -17, 24, 36, 3);
                Box(cSlate300, -9, -13, 4, 28, 1);
                Bar(MkPen(cSlate700, 5.5, true), 4, 34, armLen - 10, 6);
                Bar(MkPen(cSlate200, 2.4, true), armLen * 0.44, 21, armLen - 10, 6);
                DrawTrussSegment(armLen, 7.0);
                BallOutline(cSlate500, pInk15, 0, 0, 9.5, 9.5);
                Ball(cSlate900, 0, 0, 4.2, 4.2);
                BoxOutline(cSlate800, pInk2, armLen - 6, -15, 13, 30, 3);
                Box(cCoral, armLen - 4, -12, 3.5, 24, 1);
                Brush ledCol = locked ? cMint : cGold;
                Box(ledCol, armLen + 1, -8, 4, 16, 1.5);
                if (locked && t < 4.15)
                    DrawSoftPuff(glowMint, armLen + 3, 0, 15, 19, 0.62 * (1.0 - Phase(t, 3.48, 0.67)));
                ink.Pop();
                EndPose();

                if (t > 3.66 && t < 4.95)
                {
                    double ventEnv = Math.Sin(Phase(t, 3.66, 1.29) * Math.PI);
                    for (int j = 0; j < 8; j++)
                    {
                        double u = ((j / 8.0) + t * 1.65) % 1.0;
                        double vx = 230 + side * (25 + 90 * u);
                        double vy = armY + 2 - 32 * u + 5 * Math.Sin(j * 2.3 + t * 6);
                        DrawSoftPuff(puffCryo, vx, vy, 6 + 15 * u, 4 + 11 * u, 0.44 * ventEnv * (1.0 - u));
                    }
                }
            }

            if (hitStop)
            {
                ink.PushOpacity(0.18);
                Box(cWarmWhite, 9, 9, 442, 253);
                ink.Pop();
            }

            string stTag = t < 2.15 ? "01" : t < 2.66 ? "02" : t < 3.48 ? "03" : t < 4.58 ? "04" : "05";
            string stLbl = t < 2.15 ? "逆推制动" : t < 2.66 ? "精准坐头！" : t < 3.48 ? "筷子合拢" : t < 4.58 ? "锁定 · 泄压" : "回收完成";
            DrawStagePill(stTag, stLbl, 114, 16, locked ? cMint : (t >= 2.15 && t < 2.66 ? cCoralBright : cGold), 0.96);
        }

        // =====================================================================
        // SUPER 01: SKYDIVE · 高空安全着陆（皇冠分离彩蛋）
        // =====================================================================
        void DrawStyledCloud(double cx, double cy, double s, double opacity)
        {
            if (opacity <= 0.02) return;
            ink.PushOpacity(Clamp01(opacity));
            Pose(cx, cy, s, 0);
            Ball(MkBrush(135, 147, 197, 253), 2, 7, 40, 11);
            Ball(brCloudTop, 0, 2, 38, 12);
            Ball(brCloudTop, -18, -3, 18, 13);
            Ball(brCloudTop, 14, -4, 21, 14);
            Ball(cWarmWhite, -3, -9, 17, 13);
            EndPose();
            ink.Pop();
        }

        void DrawParachuteCanopy(double cx, double cy, double sx, double sy, double swingDeg)
        {
            if (sx <= 0.02 || sy <= 0.02) return;
            ink.PushTransform(new TranslateTransform(cx, cy));
            ink.PushTransform(new RotateTransform(swingDeg));
            ink.PushTransform(new ScaleTransform(sx, sy));

            double[] cordXs = { -54, -30, -10, 10, 30, 54 };
            for (int i = 0; i < cordXs.Length; i++)
                Bar(pCord, cordXs[i], 4, 0, 44);
            BoxOutline(cSlate300, pInk15, -6, 40, 12, 6, 2);

            BallOutline(brChuteUnder, pInk15, 0, 5, 56, 11);

            var dome = MkGeo("M-58,4 C-56,-36 -28,-46 0,-46 C28,-46 56,-36 58,4 Q38,-5 22,4 Q0,-6 -22,4 Q-38,-5 -58,4 Z");
            ink.DrawGeometry(brChuteCoral, null, dome);

            ink.PushClip(dome);
            var goreL = MkGeo("M-36,8 C-34,-28 -18,-46 -6,-46 L-12,8 Z");
            var goreR = MkGeo("M36,8 C34,-28 18,-46 6,-46 L12,8 Z");
            ink.DrawGeometry(brChuteCream, null, goreL);
            ink.DrawGeometry(brChuteCream, null, goreR);
            ink.PushOpacity(0.32);
            Ball(cWarmWhite, -12, -32, 26, 9);
            ink.Pop();
            var penRib = MkPen(MkBrush(150, 15, 19, 28), 1.3, true);
            ink.DrawGeometry(null, penRib, MkGeo("M-35,4 C-32,-22 -16,-44 -4,-46"));
            ink.DrawGeometry(null, penRib, MkGeo("M-12,4 C-11,-22 -6,-44 -1,-46"));
            ink.DrawGeometry(null, penRib, MkGeo("M12,4 C11,-22 6,-44 1,-46"));
            ink.DrawGeometry(null, penRib, MkGeo("M35,4 C32,-22 16,-44 4,-46"));
            ink.Pop();

            ink.DrawGeometry(null, pInk2, dome);
            BallOutline(cSlate200, pInk15, 0, -45, 7, 2.8);

            ink.Pop(); ink.Pop(); ink.Pop();
        }

        void Dive(double t)
        {
            bool hitStop = (t >= 4.76 && t < 4.83);
            double te = hitStop ? 4.76 : t;

            double rise = EaseOutCubic(Phase(te, 0.45, 1.05));
            double hatch = EaseInCubic(Phase(te, 1.56, 0.34));
            double fall = EaseInOutCubic(Phase(te, 1.88, 1.12));
            double chuteOpen = EaseOutBack(Phase(te, 2.98, 0.40), 1.15);
            double split = EaseOutCubic(Phase(te, 4.02, 0.16));
            double plummet = EaseInCubic(Phase(te, 4.05, 0.71));
            double landBounce = Phase(te, 4.76, 0.85);
            double crownLand = EaseInOutCubic(Phase(te, 5.42, 0.88));

            double dScale = 0.58 - 0.14 * rise + 0.09 * fall + 0.13 * plummet;
            double dY = 186 - 62 * rise + 48 * fall - 16 * Clamp01(chuteOpen) + 46 * plummet;
            double landSquash = (landBounce > 0 && landBounce < 0.35) ? Math.Sin((landBounce / 0.35) * Math.PI) : 0;
            if (landBounce > 0) dY += 10 * landSquash - 16 * Math.Abs(Math.Sin(landBounce * Math.PI * 2.0)) * Math.Pow(1.0 - landBounce, 2.0);

            Rattle(t, 4.78, 0.28, 7.0);
            if (t >= 4.76) _hp = Math.Max(18, 100.0 - 82.0 * EaseOutCubic(Phase(t, 4.76, 0.22)));

            // 1. Atmospheric Sky Gradient + High-Altitude Stars
            double skyFade = Clamp01(rise * (1.0 - 0.85 * plummet));
            Box(bgSkyWarm, 9, 9, 442, 253);
            ink.PushOpacity(0.25 + 0.75 * skyFade);
            Box(bgSkyHigh, 9, 9, 442, 253);
            ink.Pop();

            if (skyFade > 0.25)
            {
                for (int i = 0; i < 14; i++)
                {
                    double sx = 24 + (i * 83) % 412;
                    double sy = 18 + (i * 29) % 72;
                    ink.PushOpacity(0.45 * skyFade * (0.6 + 0.4 * Math.Sin(t * 3.5 + i)));
                    Ball(cWarmWhite, sx, sy, 1.1, 1.1);
                    ink.Pop();
                }
            }

            // 2. Parallax Clouds
            double cloudScroll = fall * 420 + plummet * 520 + t * 28;
            if (plummet < 0.96)
            {
                double cloudVis = Clamp01(0.35 + 0.65 * rise) * (1.0 - EaseInCubic(Phase(te, 4.45, 0.35)));
                for (int i = 0; i < 4; i++)
                {
                    double cy = 290 - ((i * 85 + cloudScroll * 0.42) % 330);
                    double cx = 42 + (i * 127) % 370;
                    DrawStyledCloud(cx, cy, 0.68, 0.35 * cloudVis);
                }
                for (int i = 0; i < 5; i++)
                {
                    double cy = 296 - ((i * 76 + cloudScroll * 0.85) % 340);
                    double cx = 28 + (i * 103 + 45) % 395;
                    DrawStyledCloud(cx, cy, 0.95, 0.78 * cloudVis);
                }
            }

            // 3. Wind-Shear Speed Lines
            double windAmt = (te > 1.85 && te < 3.15) ? Math.Sin(Phase(te, 1.85, 1.30) * Math.PI) : 0;
            if (te > 4.04 && te < 4.76) windAmt = Math.Max(windAmt, 1.0);
            if (windAmt > 0.04)
            {
                for (int i = 0; i < 16; i++)
                {
                    double side = (i % 2 == 0) ? -1 : 1;
                    double wx = 230 + side * (62 + ((i * 37) % 150));
                    double wy = 280 - ((i * 53 + t * (480 + 260 * plummet)) % 310);
                    double wLen = 28 + (i % 4) * 14;
                    var penWind = MkPen(MkBrush((byte)(170 * windAmt), 224, 242, 254), (i % 3 == 0) ? 1.8 : 1.1, true);
                    Bar(penWind, wx, wy, wx, wy - wLen);
                }
            }

            // 4. Meadow Ground Deck + Rolling Hills
            if (plummet > 0.35)
            {
                double gUp = EaseOutCubic(Phase(te, 4.30, 0.46));
                double groundY = 266 - 28 * gUp;
                ink.PushOpacity(0.55 * gUp);
                Ball(MkRgb(42, 74, 78), 96, groundY + 14, 130, 32);
                Ball(MkRgb(36, 66, 72), 348, groundY + 16, 145, 34);
                ink.Pop();
                Box(brMeadow, 9, groundY, 442, 265 - groundY);
                Bar(MkPen(MkBrush(145, 134, 239, 172), 1.8, false), 9, groundY, 451, groundY);
                DrawSoftPuff(cShadow, 230, groundY + 4, 38 + 22 * landSquash, 6.5, 0.65 * gUp);
            }

            // 5. High-Altitude Drop-Hatch Platform + Retro Pixel Cursor
            if (hatch < 0.99)
            {
                double platY = dY + 104 * dScale;
                double fadeOut = 1.0 - hatch;
                ink.PushOpacity(fadeOut);
                for (int side = -1; side <= 1; side += 2)
                {
                    double rx = 230 + side * 88;
                    BoxOutline(cSlate300, pInk15, rx - 3, platY - 34, 6, 36, 1.5);
                    BoxOutline(cSlate700, pInk15, rx - 14, platY, 28, 12, 2);
                }
                Bar(MkPen(cIce, 2.0, true), 230 - 85, platY - 26, 230 + 85, platY - 26);
                Bar(MkPen(MkBrush(110, 186, 230, 253), 1.2, true), 230 - 85, platY - 14, 230 + 85, platY - 14);

                double swing = hatch * 84.0;
                for (int side = -1; side <= 1; side += 2)
                {
                    Pose(230 + side * 74, platY + 2, 1, -side * swing);
                    double x0 = (side < 0) ? 0 : -74;
                    BoxOutline(cSlate800, pInk15, x0, -2, 74, 11, 2);
                    Box(cCoral, x0 + 4, -0.5, 66, 2.5, 1);
                    EndPose();
                }

                double curMove = EaseOutCubic(Phase(te, 0.72, 0.65));
                double curX = 335 - 48 * curMove;
                double curY = platY + 34 - 32 * curMove;
                double clickP = Phase(te, 1.44, 0.20);
                double curScale = 1.0 - 0.16 * Math.Sin(clickP * Math.PI);
                if (clickP > 0 && clickP < 1)
                {
                    ink.PushOpacity(1.0 - clickP);
                    ink.DrawEllipse(null, MkPen(cGoldLight, 2.2, true), new Point(curX, curY), 5 + 22 * clickP, 5 + 22 * clickP);
                    ink.Pop();
                }
                Pose(curX, curY, curScale, 0);
                ink.DrawGeometry(cIvory, pInk2, geoCursor);
                EndPose();
                ink.Pop();
            }

            // 6. Floating Golden Crown & Parachute Canopy
            double sway = Math.Sin(t * 4.4) * (1.0 - crownLand);
            double crownX = 230 + split * (1.0 - crownLand) * (54 + 16 * sway) + 2 * crownLand;
            double crownY = dY * (1.0 - split) + (154 + 4 * Math.Sin(t * 5.2) + (dY - 154) * crownLand) * split;
            double chuteFold = 1.0 - EaseInCubic(Phase(te, 5.95, 0.42));

            if (chuteOpen > 0.01 && chuteFold > 0.01)
            {
                double cs = Clamp01(chuteOpen) * chuteFold;
                double canopyX = (split > 0.01) ? crownX : 230;
                double canopyY = ((split > 0.01) ? crownY : dY) - 66 * dScale - 26 * cs;
                DrawParachuteCanopy(canopyX, canopyY, cs * 0.86, cs * 0.82, sway * 8.0);
            }

            // 7. Nova with Dynamic Expressions & Crownless Bare-Dome Comedy!
            string diveHead = "head-surprised.png";
            if (te >= 1.92 && te < 3.05) diveHead = "head-hysterical.png";
            else if (te >= 3.05 && te < 4.02) diveHead = "head-happy.png";
            else if (te >= 4.02 && te < 4.76) diveHead = "head-hysterical.png";
            else if (te >= 4.76) diveHead = "head-blackeye.png";

            double bodyTilt = (te > 1.88 && te < 4.76) ? Math.Sin(t * 11.0) * (te > 4.02 ? 6.5 : 3.5) : 0;
            double dHeadSx = 1.0 + 0.22 * landSquash;
            double dHeadSy = 1.0 - 0.24 * landSquash;
            DrawNova(230, dY, dScale, bodyTilt, diveHead, 0, 10 * landSquash, -bodyTilt * 0.4, dHeadSx, dHeadSy, split > 0.02, 0);

            // Comic bare-dome sparkle shine when crown detaches!
            if (split > 0.25 && crownLand < 0.72)
            {
                double glintA = (1.0 - crownLand) * (0.65 + 0.35 * Math.Sin(t * 14.0));
                DrawSparkle(230 - 18 * dScale, dY - 52 * dScale, 0.95, t * 55, cWarmWhite, glintA);
            }

            // Comic *SNAP!* burst right at crown separation
            if (te >= 4.00 && te < 4.38)
            {
                double sp = Phase(te, 4.00, 0.38);
                DrawHitSpark(230, dY - 62 * dScale, 0.38 + 0.25 * sp, sp * 65, 1.0 - sp);
                DrawComicPop("SNAP!", 284, dY - 66 * dScale - 14 * sp, 0.78 + 0.12 * EaseOutBack(sp, 1.2), -10, cGoldLight, 1.0 - sp);
            }

            // Floating pixel golden crown (drifts gently down & lands slightly askew back on Nova's dome!)
            if (split > 0.01)
            {
                double crownRot = (1.0 - crownLand) * (sway * 10.0) + crownLand * 11.0;
                double crownScale = dScale * (1.0 + 0.05 * Math.Sin(crownLand * Math.PI));
                Pose(crownX, crownY, crownScale, crownRot);
                ink.PushClip(geoNovaCrownClip);
                ink.DrawImage(_imgs["head-happy.png"], new Rect(-88, -104, 176, 208));
                ink.Pop();
                EndPose();
                if (crownLand > 0.88)
                {
                    double spk = Phase(te, 6.18, 0.55);
                    DrawSparkle(crownX + 18, crownY - 64 * dScale, 0.9 * Math.Sin(spk * Math.PI), spk * 90, cGoldLight, 1.0);
                }
            }

            // 8. Touchdown Dust Puffs + Ground Impact Spark + Dizzy Stars
            if (te >= 4.76 && te < 5.55)
            {
                double dq = Phase(te, 4.76, 0.79);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        double u = Clamp01(dq * (1.15 - k * 0.12));
                        double px = 230 + side * (36 + 74 * u + k * 9);
                        double py = 242 - 14 * Math.Sin(u * Math.PI) - k * 2;
                        DrawSoftPuff(puffWarm, px, py, 12 + 16 * u, 7 + 9 * u, 0.45 * (1.0 - dq));
                    }
                }
                if (te < 5.04)
                {
                    double sp = Phase(te, 4.76, 0.28);
                    ink.PushOpacity(0.85 * (1.0 - sp));
                    ink.DrawEllipse(null, MkPen(cGoldLight, 2.5 * (1.0 - sp) + 0.5, true), new Point(230, 240), 22 + 92 * EaseOutCubic(sp), 5 + 14 * EaseOutCubic(sp));
                    ink.Pop();
                    DrawHitSpark(188, 236, 0.32 + 0.20 * sp, sp * 60, 0.85 * (1.0 - sp));
                    DrawHitSpark(272, 236, 0.32 + 0.20 * sp, -sp * 60, 0.85 * (1.0 - sp));
                }
            }
            if (te > 4.95 && crownLand < 0.85)
                DrawDizzyStars(230, dY - 68 * dScale, 34, 8, t, 0.85 * (1.0 - crownLand));

            if (hitStop)
            {
                ink.PushOpacity(0.16);
                Box(cWarmWhite, 9, 9, 442, 253);
                ink.Pop();
            }

            string dTag = te < 1.85 ? "ALT 4000M" : te < 2.98 ? "FREEFALL" : te < 4.02 ? "CHUTE OK" : te < 5.42 ? "DETACHED" : "SAFE LAND";
            string dLbl = te < 1.85 ? "帮他安全着陆" : te < 2.98 ? "高空自由落体" : te < 4.02 ? "开伞成功！" : te < 5.42 ? "乘客已分离" : "皇冠安全着陆";
            Brush dotCol = te < 2.98 ? cCyan : te < 4.02 ? cMint : te < 5.42 ? cCoralBright : cGold;
            DrawStagePill(dTag, dLbl, 230, 16, dotCol, 0.96);
        }

        // =====================================================================
        // SUPER 03: COLD-JET HOVER COUPE · 赛博冷气飞车 360° 翻滚
        // =====================================================================
        void DrawHoverCoupe(double t, double lift, double door, double plate, double wheelSpin, bool showDriver, bool showNova)
        {
            DrawSoftPuff(glowCyan, 0, 19, 68, 12, 0.16 + 0.34 * lift);

            if (door > 0.02)
            {
                Pose(18, -11, 1, 56 * door);
                BoxOutline(brCoupeBody, pInk15, -42, -2, 42, 13, 3);
                Box(brCoupeGlass, -36, -12, 30, 11, 3);
                Bar(MkPen(cIce, 1.4, true), -30, -9, -18, -4);
                EndPose();
            }

            ink.DrawGeometry(brCoupeBody, pInk2, geoCoupeShell);
            ink.DrawGeometry(brCoupeGlass, pInk15, geoCoupeCanopy);
            Bar(MkPen(MkBrush(155, 186, 230, 253), 2.2, true), -22, -22, -8, -13);
            Bar(MkPen(MkBrush(95, 240, 249, 255), 1.2, true), -10, -23, 0, -16);

            Bar(MkPen(MkBrush(145, 254, 202, 202), 1.4, true), -56, -7, 48, -5);
            ink.DrawGeometry(cSlate900, pInk15, geoCoupeVent);
            Bar(MkPen(cCyan, 1.2, true), -24, 3, -12, 1);

            Bar(MkPen(cWarmWhite, 2.6, true), 56, -4, 71, 2);
            Bar(MkPen(cCyan, 1.2, true), 58, -2, 72, 3.5);
            DrawSoftPuff(glowCyan, 82, 5, 24, 9, 0.24);

            DrawSoftPuff(glowRuby, -73, -3, 14, 9, 0.65);
            Bar(MkPen(cRedNeon, 3.0, true), -74, -4, -60, -5);

            // Rear Cold-Gas Thruster Housing + Flipping Plate Shutter
            BoxOutline(cSlate900, pInk15, -79, -1, 13, 13, 2.5);
            Box(lift > 0.05 ? cIce : cSlate700, -78, 1.5, 6, 8, 1.5);
            Pose(-78, 12, 1, -108 * plate);
            BoxOutline(cSlate300, pInk15, -2.5, -12, 7, 12, 1.5);
            Bar(pSlate2, 0, -7, 3.5, -7);
            EndPose();

            // Cockpit: Swarm Bot Driver + Panicked Nova Passenger!
            if (showDriver)
            {
                Pose(8, -16, 0.44, 0);
                ink.DrawImage(_imgs["bot-fighter.png"], new Rect(-24, -24, 48, 48));
                EndPose();
            }
            if (showNova)
            {
                ink.PushClip(new RectangleGeometry(new Rect(-42, -36, 54, 28)));
                DrawNova(-15, -10, 0.18, -6, "head-hysterical.png", 0, 0, 0, 1, 1, false, 0.35);
                ink.Pop();
            }

            // Wheels fold into glowing cyan hover thruster pods on liftoff!
            for (int side = -1; side <= 1; side += 2)
            {
                double wx = side * 46;
                double hoverTuck = Clamp01(lift);
                double wy = 14 + 2 * hoverTuck;
                double ry = 15.5 * (1.0 - 0.55 * hoverTuck);
                BallOutline(cInk, pInk15, wx, wy, 16, ry);
                if (hoverTuck < 0.65)
                {
                    ink.PushOpacity(1.0 - hoverTuck / 0.65);
                    BallOutline(brCoupeRim, pInk15, wx, wy, 11, ry * 0.72);
                    Pose(wx, wy, 1, wheelSpin);
                    for (int s = 0; s < 5; s++)
                    {
                        double a = s * (Math.PI * 2.0 / 5.0);
                        Bar(pSlate2, 0, 0, 9.5 * Math.Cos(a), 9.5 * Math.Sin(a) * (1.0 - 0.55 * hoverTuck));
                    }
                    Ball(cCoral, 0, 0, 3.0, 3.0 * (1.0 - 0.55 * hoverTuck));
                    EndPose();
                    ink.Pop();
                }
                if (hoverTuck > 0.1)
                {
                    DrawSoftPuff(glowCyan, wx, wy + 5, 18, 9, 0.68 * hoverTuck);
                    BallOutline(cIce, MkPen(cCyan, 1.8, true), wx, wy + 1, 12, Math.Max(3.5, ry * 0.55));
                }
            }
        }

        void Road(double t)
        {
            double brake = EaseOutQuart(Phase(t, 0.0, 0.85));
            double runOut = EaseInOutCubic(Phase(t, 1.0, 0.92));
            double haulIn = EaseInOutCubic(Phase(t, 1.98, 0.92));
            double lift = EaseOutCubic(Phase(t, 3.38, 0.54));
            double roll = EaseInOutCubic(Phase(t, 3.98, 1.58));
            double rad = roll * Math.PI * 2.0;
            double exit = EaseInCubic(Phase(t, 5.75, 0.88));

            double crouch = Math.Sin(Phase(t, 3.05, 0.34) * Math.PI) * 3.5;
            double carX = 64 + 88 * brake + (72 + 86 * Math.Cos(rad)) * lift + 265 * exit;
            double carY = 222 + crouch - 82 * lift + 40 * Math.Sin(rad) - 78 * exit;
            double zoom = 1.0 - 0.16 * lift - 0.38 * Math.Abs(Math.Sin(rad)) - 0.25 * exit;
            double pitch = (t < 0.88) ? 3.5 * Math.Sin(Phase(t, 0.25, 0.63) * Math.PI) : 0;
            double door = EaseOutBack(Phase(t, 0.78, 0.32), 0.9) * (1.0 - EaseOutCubic(Phase(t, 2.80, 0.34)))
                        + EaseOutBack(Phase(t, 5.42, 0.22), 0.9) * (1.0 - EaseOutCubic(Phase(t, 5.88, 0.26)));
            double plate = EaseOutBack(Phase(t, 2.95, 0.32), 0.9);
            double jet = Clamp01(0.18 * Math.Sin(Phase(t, 3.0, 0.28) * Math.PI)
                       + 0.26 * EaseOutCubic(Phase(t, 3.25, 0.14))
                       + 0.74 * EaseOutCubic(Phase(t, 3.38, 0.18))
                       - EaseOutCubic(Phase(t, 5.72, 0.35)));
            if (exit > 0.01) jet = Math.Max(jet, 0.85 * (1.0 - exit * 0.5));

            bool ejectHitStop = (t >= 5.58 && t < 5.65);
            Rattle(t, 3.40, 0.24, 5.0);
            Rattle(t, 5.60, 0.22, 5.5);
            if (t >= 5.58) _hp = Math.Max(15, 100.0 - 85.0 * EaseOutCubic(Phase(t, 5.58, 0.28)));

            // 1. Cyber-Noir Skyline & Asphalt Deck
            Box(bgCyber, 9, 9, 442, 253);
            int[] bldH = { 28, 46, 22, 54, 32, 40, 18, 48, 36, 26, 44, 30 };
            for (int i = 0; i < bldH.Length; i++)
            {
                double bx = 14 + i * 38;
                double bh = bldH[i];
                Box(MkBrush(155, 15, 20, 36), bx, 236 - bh, 30, bh);
                if (i % 2 == 0) Box(MkBrush(90, 253, 230, 138), bx + 6, 236 - bh + 8, 4, 2);
                if (i % 3 == 1) Box(MkBrush(85, 56, 189, 248), bx + 18, 236 - bh + 16, 5, 2);
            }
            Box(bgAsphalt, 9, 236, 442, 28);
            Bar(MkPen(MkBrush(145, 56, 189, 248), 1.3, false), 9, 236, 451, 236);
            for (int i = 0; i < 9; i++)
                Box(MkBrush(55, 248, 250, 252), 20 + i * 50, 249, 22, 2, 1);

            // Skid marks & brake dust
            if (t < 1.35)
            {
                double skidA = 1.0 - EaseOutCubic(Phase(t, 0.95, 0.40));
                ink.PushOpacity(skidA * 0.55);
                Bar(MkPen(cInk, 3.0, true), 14, 240, Math.Max(16, carX - 38), 240);
                Bar(MkPen(cInk, 2.0, true), 14, 244, Math.Max(16, carX - 42), 244);
                ink.Pop();
                if (t > 0.25 && t < 0.98)
                {
                    double smk = Math.Sin(Phase(t, 0.25, 0.73) * Math.PI);
                    for (int k = 0; k < 4; k++)
                        DrawSoftPuff(puffAsh, carX - 52 - k * 14, 238 - k * 4, 10 + k * 4, 6 + k * 2, 0.30 * smk);
                }
            }

            // 2. Clean Luminous Cold-Gas Hover Cones & 360° Aerobatic Plasma Trail
            if (t > 3.28 && t < 4.45)
            {
                double hEnv = EaseOutCubic(Phase(t, 3.28, 0.20)) * (1.0 - EaseOutCubic(Phase(t, 3.96, 0.49)));
                for (int side = -1; side <= 1; side += 2)
                {
                    double jx = carX + side * 40 * zoom;
                    double jy0 = carY + 14 * zoom;
                    double jLen = Math.Max(8, 240 - jy0);
                    var cone = new StreamGeometry();
                    using (var sg = cone.Open())
                    {
                        sg.BeginFigure(new Point(jx - 5, jy0), true, true);
                        sg.LineTo(new Point(jx + 5, jy0), true, false);
                        sg.LineTo(new Point(jx + 15, jy0 + jLen), true, false);
                        sg.LineTo(new Point(jx - 15, jy0 + jLen), true, false);
                    }
                    ink.PushOpacity(0.36 * hEnv);
                    ink.DrawGeometry(MkGrad(0, 0, 0, 1,
                        new GradientStop(Color.FromArgb(245, 224, 242, 254), 0.0),
                        new GradientStop(Color.FromArgb(145, 56, 189, 248), 0.55),
                        new GradientStop(Color.FromArgb(0, 56, 189, 248), 1.0)), null, cone);
                    ink.Pop();
                    Bar(MkPen(MkBrush((byte)(210 * hEnv), 240, 249, 255), 3.0, true), jx, jy0, jx, jy0 + jLen * 0.72);
                    DrawSoftPuff(glowCyan, jx, 239, 24, 5.5, 0.55 * hEnv);
                    for (int k = 0; k < 5; k++)
                    {
                        double u = ((k / 5.0) + t * 1.6) % 1.0;
                        DrawSoftPuff(puffCryo, jx + side * (12 + 88 * u), 239 - 9 * Math.Sin(u * Math.PI), 12 + 18 * u, 5 + 6 * u, 0.30 * hEnv * (1.0 - u));
                    }
                }
            }

            double rollActive = (t >= 3.96 && t <= 5.65) ? Math.Sin(Phase(t, 3.96, 1.69) * Math.PI) : 0;
            if (t > 3.38 && t < 6.72)
            {
                if (rollActive > 0.08)
                {
                    ink.PushOpacity(0.28 * rollActive);
                    ink.DrawEllipse(null, MkPen(cIce, 1.2, true), new Point(224, 140), 106, 54);
                    ink.DrawEllipse(null, MkPen(cCyan, 0.9, true), new Point(224, 140), 124, 64);
                    ink.Pop();
                }

                var pts = new List<Point>();
                for (int i = 0; i <= 42; i++)
                {
                    double age = i * 0.015;
                    double born = t - age;
                    if (born < 3.38) break;
                    double bLift = EaseOutCubic(Phase(born, 3.38, 0.54));
                    double bRoll = EaseInOutCubic(Phase(born, 3.98, 1.58));
                    double bRad = bRoll * Math.PI * 2.0;
                    double bExit = EaseInCubic(Phase(born, 5.75, 0.88));
                    double bZoom = 1.0 - 0.16 * bLift - 0.38 * Math.Abs(Math.Sin(bRad)) - 0.25 * bExit;
                    double bx = 152 + (72 + 86 * Math.Cos(bRad)) * bLift + 265 * bExit;
                    double by = 222 - 82 * bLift + 40 * Math.Sin(bRad) - 78 * bExit;
                    double tailD = 75 * bZoom;
                    pts.Add(new Point(bx - tailD * Math.Cos(bRad), by - tailD * Math.Sin(bRad)));
                }
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    double frac = 1.0 - (i / (double)pts.Count);
                    double wOuter = 17.0 * frac * jet;
                    double wMid = 8.2 * frac * jet;
                    double wCore = 2.6 * frac * jet;
                    if (wOuter < 0.5) continue;
                    Bar(MkPen(MkBrush((byte)(68 * frac), 56, 189, 248), wOuter, true), pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y);
                    Bar(MkPen(MkBrush((byte)(155 * frac), 186, 230, 253), wMid, true), pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y);
                    Bar(MkPen(MkBrush((byte)(230 * frac), 255, 255, 255), wCore, true), pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y);
                }
                if (rollActive > 0.05 && pts.Count > 6)
                {
                    for (int k = 3; k < pts.Count - 3; k += 6)
                    {
                        double frac = 1.0 - (k / (double)pts.Count);
                        double tAng = Math.Atan2(pts[k - 1].Y - pts[k + 1].Y, pts[k - 1].X - pts[k + 1].X) * 180.0 / Math.PI;
                        Pose(pts[k].X, pts[k].Y, 1.0, tAng);
                        ink.PushOpacity(0.65 * frac * rollActive);
                        ink.DrawEllipse(null, MkPen(cIce, 1.2, true), new Point(0, 0), 2.8 + 3.6 * (1 - frac), 7.0 + 8.0 * (1 - frac));
                        ink.Pop();
                        EndPose();
                    }
                }
            }

            // 3. Hover Coupe + Straight-Flight Shock Rings
            Pose(carX, carY, zoom, roll * 360.0 + pitch);
            double straightJet = jet * (1.0 - Clamp01(rollActive * 2.2));
            if (straightJet > 0.04)
            {
                ink.PushOpacity(Clamp01(straightJet * 1.35));
                double jLen = 142 * straightJet;
                for (int s = 0; s < 10; s++)
                {
                    double u0 = s / 10.0, u1 = (s + 1) / 10.0;
                    double x0 = -78 - jLen * u0, x1 = -78 - jLen * u1;
                    double fade = 1.0 - u0;
                    Bar(MkPen(MkBrush((byte)(90 * fade), 56, 189, 248), 15 * fade * straightJet + 1, true), x0, 5, x1, 5);
                    Bar(MkPen(MkBrush((byte)(215 * fade), 240, 249, 255), 5.0 * fade * straightJet + 0.8, true), x0, 5, x1, 5);
                }
                for (int j = 0; j < 5; j++)
                {
                    double v = ((j / 5.0) + (t * 3.8 % 1.0)) % 1.0;
                    double rx = (3.2 + 6.8 * v) * straightJet;
                    double ry = (6.5 + 12.0 * v) * straightJet;
                    double dx = -82 - 118 * v * straightJet;
                    ink.PushOpacity(0.75 * (1.0 - v));
                    ink.DrawEllipse(null, MkPen(cIce, 1.3, true), new Point(dx, 5), rx, ry);
                    ink.Pop();
                }
                ink.Pop();
            }
            DrawHoverCoupe(t, lift, door, plate, 520 * brake + 680 * lift + 900 * exit, t < 0.96 || t >= 2.90, t >= 2.90 && t < 5.58);
            EndPose();

            // 4. Act 2 Boarding: Swarm Bot dashes out, hooks Nova & loads him in!
            if (t >= 0.96 && t < 2.90)
            {
                double cx = 166 + 134 * runOut - 134 * haulIn;
                double cy = 205 + 14 * runOut - 14 * haulIn - Math.Abs(Math.Sin(t * 16.0)) * 9.0;
                double dir = (t < 1.96) ? 1.0 : -1.0;
                DrawSoftPuff(cShadow, cx, 240, 18, 4.5, 0.55);
                ink.PushTransform(new TranslateTransform(cx, cy));
                ink.PushTransform(new ScaleTransform(dir, 1));
                ink.DrawImage(_imgs["bot-fighter.png"], new Rect(-24, -24, 48, 48));
                ink.Pop();
                ink.Pop();
                if (t > 1.82)
                {
                    double gx = 352 - 196 * haulIn, gy = 198 - 10 * haulIn;
                    Bar(MkPen(cCoral, 2.2, true), cx, cy, gx, gy);
                    DrawSparkle(gx, gy, 0.65, t * 120, cGoldLight, 0.85);
                }
            }

            // 5. Nova Standing -> Boarded -> Parabolic Eject + Bounce!
            if (t < 2.90)
            {
                double dx = 362 - 208 * haulIn;
                double dy = 192 - 12 * haulIn - Math.Sin(haulIn * Math.PI) * 18;
                double ds = 0.54 - 0.34 * haulIn;
                DrawSoftPuff(cShadow, dx, 240, 32 * (1.0 - haulIn * 0.7), 5.5, 0.55);
                DrawNova(dx, dy, ds, -18 * haulIn, haulIn > 0.05 ? "head-hysterical.png" : "head-surprised.png", 0, 0, 0, 1, 1, false, 0);
            }
            else if (t >= 5.58)
            {
                if (t < 5.95)
                {
                    double sp = Phase(t, 5.58, 0.37);
                    DrawHitSpark(292, 134, 0.48 + 0.42 * sp, sp * 85, 1.0 - sp);
                    DrawComicPop("EJECT!", 336, 86 - 14 * sp, 0.84 + 0.14 * EaseOutBack(sp, 1.2), 10, cCyan, 1.0 - sp);
                }
                double eq = Phase(t, 5.58, 0.74);
                double landQ = Phase(t, 6.26, 0.54);
                double ex = 296 - 66 * EaseOutCubic(eq);
                double ey = 132 + 64 * eq * eq - 62 * Math.Sin(eq * Math.PI);
                double landSq = (landQ > 0 && landQ < 0.45) ? Math.Sin((landQ / 0.45) * Math.PI) : 0;
                if (landQ > 0) ey = 196 + 8 * landSq - 10 * Math.Abs(Math.Sin(landQ * Math.PI * 2)) * (1.0 - landQ);
                double es = 0.22 + 0.44 * EaseOutCubic(eq);
                double eRot = (eq < 1.0) ? 720.0 * eq : 0;
                DrawSoftPuff(cShadow, ex, 240, 20 + 24 * eq, 5.5, 0.55 * eq);
                DrawNova(ex, ey, es, eRot, landQ > 0.02 ? "head-blackeye.png" : "head-impact-r.png",
                    0, 8 * landSq, 0, 1.0 + 0.20 * landSq, 1.0 - 0.22 * landSq, false, 0.25);
                if (landQ > 0.02)
                {
                    for (int side = -1; side <= 1; side += 2)
                        DrawSoftPuff(puffAsh, ex + side * (22 + 38 * landQ), 238 - 8 * landQ, 12 + 12 * landQ, 6 + 5 * landQ, 0.42 * (1.0 - landQ));
                    DrawDizzyStars(ex, ey - 70 * es, 32, 8, t, EaseOutCubic(Phase(t, 6.30, 0.25)));
                }
            }

            if (ejectHitStop)
            {
                ink.PushOpacity(0.15);
                Box(cIce, 9, 9, 442, 253);
                ink.Pop();
            }

            string rTag = t < 0.96 ? "01" : t < 2.90 ? "02" : t < 3.98 ? "03" : t < 5.58 ? "04" : "05";
            string rLbl = t < 0.96 ? "DRIFT BRAKE · 急刹甩尾" : t < 2.90 ? "PICK UP · 请君入座" : t < 3.98 ? "COLD GAS · 冷气悬浮" : t < 5.58 ? "ROLL 360° · 空中翻滚" : "EJECT · 弹射出舱";
            DrawStagePill(rTag, rLbl, 230, 16, t < 2.90 ? cCoral : (t < 5.58 ? cCyan : cGold), 0.96);
        }

        // =====================================================================
        // SUPER 04: QUEUE SLAP · 编号队列连环掌 (Original Swarm Agents)
        // =====================================================================
        void DrawSwarmAgent(double x, double y, double s, double leanDeg, int index, int eyeMode, double stepPhase)
        {
            DrawSoftPuff(cShadow, x, 240, 26 * s, 5.5 * s, 0.55);
            Pose(x, y, s, leanDeg);

            double footL = Math.Max(0, Math.Sin(stepPhase * Math.PI * 2.0)) * 5.0;
            double footR = Math.Max(0, -Math.Sin(stepPhase * Math.PI * 2.0)) * 5.0;
            BoxOutline(cSlate800, pInk15, -18, 22 - footL, 14, 24, 4);
            BoxOutline(cSlate200, pInk15, -20, 38 - footL, 17, 9, 3);
            BoxOutline(cSlate800, pInk15, 4, 22 - footR, 14, 24, 4);
            BoxOutline(cSlate200, pInk15, 3, 38 - footR, 17, 9, 3);

            BoxOutline(brBotShell, pInk2, -23, -15, 46, 46, 11);
            BoxOutline(brBotArmor, pInk15, -24, -14, 10, 16, 4);
            BoxOutline(brBotArmor, pInk15, 14, -14, 10, 16, 4);
            BoxOutline(cSlate900, pInk15, -15, -5, 30, 20, 5);
            var ftNum = new FormattedText(
                "0" + index, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                new Typeface(TermMono, FontStyles.Normal, FontWeights.Black, FontStretches.Normal),
                12.5, cGoldLight, 1.0);
            ink.DrawText(ftNum, new Point(-ftNum.Width / 2.0, 5 - ftNum.Height / 2.0));

            Bar(pInk2, 0, -56, 0, -64);
            BallOutline(eyeMode == 2 ? cMint : cCoral, pInk15, 0, -66, 4.2, 4.2);

            BoxOutline(brBotShell, pInk2, -27, -56, 54, 40, 13);
            Box(brBotArmor, -14, -55, 28, 4.5, 2);
            BoxOutline(brVisor, pInk15, -22, -48, 44, 24, 8);
            Bar(MkPen(MkBrush(55, 255, 255, 255), 2.5, true), -16, -45, -8, -28);

            if (eyeMode == 0)
            {
                Box(cCyan, -12, -42, 6.5, 11, 2.5);
                Box(cCyan, 5.5, -42, 6.5, 11, 2.5);
                Box(cWarmWhite, -10.5, -40.5, 2.2, 3.2, 1);
                Box(cWarmWhite, 7.0, -40.5, 2.2, 3.2, 1);
            }
            else if (eyeMode == 1)
            {
                var penEye = MkPen(cGoldLight, 2.8, true);
                Bar(penEye, -14, -42, -5, -36);
                Bar(penEye, 14, -42, 5, -36);
                Box(cCoralBright, -11, -37, 5, 5, 1.5);
                Box(cCoralBright, 6, -37, 5, 5, 1.5);
            }
            else
            {
                var penHappy = MkPen(cMint, 2.6, true);
                ink.DrawGeometry(null, penHappy, MkGeo("M-14,-35 Q-9,-43 -4,-35"));
                ink.DrawGeometry(null, penHappy, MkGeo("M4,-35 Q9,-43 14,-35"));
            }

            EndPose();
        }

        void DrawSlapPalm(double x, double y, double angleDeg, double scale)
        {
            Pose(x, y, scale, angleDeg);
            BoxOutline(cIvory, pInk15, -10, -7, 20, 19, 5);
            for (int f = 0; f < 4; f++)
                BoxOutline(cIvory, pInk15, -10 + f * 5.2, -19 - (f == 1 || f == 2 ? 3 : 0), 4.8, 15, 2);
            BoxOutline(cIvory, pInk15, 7, -3, 10, 5.5, 2.5);
            BoxOutline(brBotArmor, pInk15, -10, 8, 20, 6, 2);
            EndPose();
        }

        void Lineup(double t)
        {
            double rawStep = Math.Min(3.999, t / 1.35);
            int idx = (int)rawStep;
            double u = rawStep - idx;
            bool isVictory = (t >= 5.36);

            double windup = EaseOutCubic(Phase(u, 0.08, 0.22)) * (1.0 - EaseOutCubic(Phase(u, 0.30, 0.08)));
            double whip = EaseInCubic(Phase(u, 0.30, 0.09));
            bool hitStop = (!isVictory && u >= 0.39 && u < 0.45);
            double recoil = EaseOutCubic(Phase(u, 0.39, 0.08)) * (1.0 - EaseOutCubic(Phase(u, 0.50, 0.30)));
            double hopOut = (idx < 3) ? EaseInOutCubic(Phase(u, 0.72, 0.26)) : 0;

            if (!isVictory && u >= 0.39 && u < 0.65)
                Rattle(u, 0.39, 0.22, idx == 3 ? 7.5 : 4.2);

            double hpTarget = 100.0 - (idx + (u >= 0.39 ? 1 : 0)) * 22.0;
            _hp = Math.Max(12, Math.Min(_hp, hpTarget));

            // 1. Warm Arcade Dojo Backdrop + Perspective Floor
            Box(bgDojo, 9, 9, 442, 253);
            Box(bgDojoFloor, 9, 224, 442, 40);
            Bar(MkPen(MkBrush(135, 217, 119, 87), 1.5, false), 9, 224, 451, 224);
            for (int k = 0; k < 4; k++)
            {
                double sx = 226 - k * 62;
                Box(MkBrush(k == 0 ? (byte)95 : (byte)38, 217, 119, 87), sx - 18, 237, 36, 4.5, 2);
            }
            DrawSoftPuff(glowAmber, 344, 178, 92, 88, 0.14 + 0.14 * recoil);

            // 2. Nova on the right with escalating expressions & elastic head snap!
            string[] hitHeads = { "head-impact-l.png", "head-impact-r.png", "head-hysterical.png", "head-blackeye.png" };
            string[] idleHeads = { "head-surprised.png", "head-confused.png", "head-furious.png", "head-hysterical.png" };
            string dHead = isVictory ? "head-blackeye.png" : (recoil > 0.22 ? hitHeads[idx] : idleHeads[idx]);
            double dLean = recoil * (idx == 3 ? 22.0 : 14.0);
            double dShift = recoil * (idx == 3 ? 26.0 : 16.0);
            double dBlush = Math.Min(0.85, idx * 0.22 + recoil * 0.45);
            double dSway = isVictory ? Math.Sin(t * 5.0) * 5.0 : 0;

            DrawSoftPuff(cShadow, 356 + dShift * 0.5, 240, 44, 7, 0.62);
            DrawNova(356 + dShift, 184, 0.66, dLean * 0.35 + dSway * 0.3, dHead,
                recoil * 6, recoil * 4, dLean * 0.8 + dSway, 1.0 - 0.08 * recoil, 1.0 + 0.08 * recoil, false, dBlush);

            if (isVictory || (idx == 3 && recoil > 0.3))
                DrawDizzyStars(356 + dShift, 108, 36, 9, t, isVictory ? 0.95 : recoil);

            // 3. Waiting Queue Bots
            for (int j = 3; j > idx; j--)
            {
                double bx = 226 - (j - idx) * 62 + 62 * hopOut;
                double by = 192 - Math.Abs(Math.Sin(hopOut * Math.PI * 2.0)) * 9.0;
                DrawSwarmAgent(bx, by, 0.92, 0, j + 1, 0, hopOut);
            }

            // 4. Active Slapping Bot (#01..#04)
            double lunge = (!isVictory && hopOut < 0.15) ? (26.0 * whip * (1.0 - 0.5 * EaseOutCubic(Phase(u, 0.52, 0.24)))) : 0;
            double actX = 226 + lunge - 48 * hopOut;
            double actY = 192 - 64 * Math.Sin(hopOut * Math.PI * 0.85) - (isVictory ? Math.Abs(Math.Sin((t - 5.36) * 8.0)) * 8.0 : 0);
            double actScale = 0.95 * (1.0 - 0.85 * hopOut);
            double actLean = -12.0 * windup + 14.0 * recoil;
            int eyeMode = isVictory ? 2 : (windup > 0.1 || recoil > 0.1 ? 1 : 0);

            if (actScale > 0.06)
            {
                ink.PushOpacity(1.0 - hopOut * 0.95);
                DrawSwarmAgent(actX, actY, actScale, actLean, idx + 1, eyeMode, 0);

                if (!isVictory && hopOut < 0.25)
                {
                    double shX = actX + 18 * actScale;
                    double shY = actY - 2 * actScale;
                    double palmX = shX + (22 - 30 * windup + 68 * whip * (1.0 - 0.14 * (1.0 - recoil))) * actScale;
                    double palmY = shY - (8 + 18 * windup + 12 * Math.Sin(whip * Math.PI) + 12 * recoil) * actScale;

                    if (u >= 0.29 && u <= 0.54)
                    {
                        double smA = Math.Sin(Phase(u, 0.29, 0.25) * Math.PI);
                        var smear = new StreamGeometry();
                        using (var sg = smear.Open())
                        {
                            sg.BeginFigure(new Point(shX - 24, shY - 34), true, true);
                            sg.QuadraticBezierTo(new Point(shX + 46, shY - 68), new Point(palmX + 10, palmY - 2), true, false);
                            sg.QuadraticBezierTo(new Point(shX + 36, shY - 32), new Point(shX - 18, shY - 12), true, false);
                        }
                        ink.PushOpacity(0.76 * smA);
                        ink.DrawGeometry(MkGrad(0, 0, 1, 0,
                            new GradientStop(Color.FromArgb(0, 217, 119, 87), 0.0),
                            new GradientStop(Color.FromArgb(205, 249, 115, 22), 0.48),
                            new GradientStop(Color.FromArgb(255, 255, 251, 235), 1.0)), null, smear);
                        ink.Pop();
                    }

                    double midX = (shX + palmX) * 0.5 - 6 * windup;
                    double midY = (shY + palmY) * 0.5 + 8 * (1.0 - whip);
                    Bar(MkPen(cInk, 9.5 * actScale, true), shX, shY, midX, midY);
                    Bar(MkPen(cSlate500, 5.5 * actScale, true), shX, shY, midX, midY);
                    Bar(MkPen(cInk, 8.5 * actScale, true), midX, midY, palmX, palmY);
                    Bar(MkPen(cSlate300, 4.8 * actScale, true), midX, midY, palmX, palmY);
                    BallOutline(cCoral, pInk15, midX, midY, 4.2 * actScale, 4.2 * actScale);

                    double palmPunchScale = (0.94 + 0.20 * recoil) * actScale;
                    DrawSlapPalm(palmX, palmY, 22 - 48 * windup + 62 * recoil, palmPunchScale);
                }

                if (isVictory)
                {
                    double vp = EaseOutBack(Phase(t, 5.36, 0.34), 1.2);
                    double vx = actX + 34, vy = actY - 38 * vp;
                    Bar(MkPen(cInk, 9.0, true), actX + 18, actY - 4, vx, vy + 10);
                    Bar(MkPen(cSlate300, 5.0, true), actX + 18, actY - 4, vx, vy + 10);
                    Pose(vx, vy, vp, -6);
                    BoxOutline(cIvory, pInk15, -9, -6, 18, 16, 5);
                    BoxOutline(brBotArmor, pInk15, -9, 6, 18, 5.5, 2);
                    Pose(-4, -7, 1, -18); BoxOutline(cIvory, pInk15, -3, -20, 6, 20, 3); EndPose();
                    Pose(4, -7, 1, 18); BoxOutline(cIvory, pInk15, -3, -20, 6, 20, 3); EndPose();
                    EndPose();
                    DrawSparkle(vx + 22, vy - 24, 0.95 * (0.7 + 0.3 * Math.Sin(t * 11)), t * 75, cGoldLight, 0.95);
                    DrawComicPop("V !", vx - 2, vy - 38, 0.95 * vp, -8, cMint, 0.96);
                }
                ink.Pop();
            }

            // 5. Starburst Hit-Spark + Shock Ring + Comic Pop Text
            if (!isVictory && u >= 0.39 && u < 0.72)
            {
                double ip = Phase(u, 0.39, 0.33);
                double hx = 342 + idx * 3, hy = 156 + (idx % 2 == 0 ? -4 : 6);
                double big = (idx == 3) ? 1.38 : 1.0;
                DrawHitSpark(hx, hy, (0.48 + 0.42 * EaseOutCubic(ip)) * big, idx * 38 + ip * 50, 1.0 - ip);
                ink.PushOpacity(0.85 * (1.0 - ip));
                ink.DrawEllipse(null, MkPen(idx == 3 ? cGoldLight : cCoral, 2.5 * (1.0 - ip) + 0.5, true),
                    new Point(hx, hy), (10 + 46 * EaseOutCubic(ip)) * big, (10 + 46 * EaseOutCubic(ip)) * big);
                ink.Pop();

                string[] pops = { "SLAP!", "SMACK!", "WHACK!", "K.O.!!" };
                Brush[] popCols = { cWarmWhite, cGoldLight, cCoralBright, cGold };
                DrawComicPop(pops[idx], hx - 12, hy - 34 - 16 * EaseOutCubic(ip),
                    (0.75 + 0.25 * EaseOutBack(Math.Min(1, ip * 2.2), 1.3)) * big, -12 + (idx % 2) * 20, popCols[idx], 1.0 - ip * 0.85);
            }

            if (hitStop && idx == 3)
            {
                ink.PushOpacity(0.18);
                Box(cGoldLight, 9, 9, 442, 253);
                ink.Pop();
            }

            string qTag = isVictory ? "CLEAR" : string.Format("0{0} / 04", idx + 1);
            string qLbl = isVictory ? "全员排队完毕 · V!" : "SWARM 队列 · 连环巴掌";
            DrawStagePill(qTag, qLbl, 230, 16, isVictory ? cMint : cCoralBright, 0.96);
        }
    }
}
