// Copyright (C) 2016 Voronin Igor <Voron.exe@gmail.com>

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using AuroraRgb.EffectsEngine;
using AuroraRgb.Settings;

namespace AuroraRgb.Vorons;

internal sealed class PingGradientCascade
{
    private readonly record struct GradientSlice(
        ColorSpectrum Spectrum, float GradientStart, float GradientEnd, float TargetStart, float TargetEnd);

    private readonly List<GradientSlice> _gradients = new(5);

    internal void Add(ColorSpectrum spectrum, float gradientStart, float gradientEnd, float targetStart, float targetEnd)
    {
        if (targetStart < 1 && targetEnd > 0 && targetStart < targetEnd && gradientStart < gradientEnd)
        {
            _gradients.Add(new GradientSlice(spectrum, gradientStart, gradientEnd, targetStart, targetEnd));
        }
    }

    internal void Draw(FreeFormObject freeform, BitmapEffectLayer effectLayer)
    {
        var canvas = Effects.Canvas;
        var x = (float)Math.Round((freeform.X + canvas.GridBaselineX) * canvas.EditorToCanvasWidth);
        var y = (float)Math.Round((freeform.Y + canvas.GridBaselineY) * canvas.EditorToCanvasHeight);
        var width = Math.Max(3, freeform.Width * canvas.EditorToCanvasWidth);
        var height = Math.Max(3, freeform.Height * canvas.EditorToCanvasHeight);

        var graphics = effectLayer.GetGraphics();
        var center = new PointF(x + width / 2f, y + height / 2f);
        using var transform = new Matrix();
        transform.RotateAt(freeform.Angle, center, MatrixOrder.Append);
        graphics.SetTransform(transform);

        var bounds = new RectangleF(x, y, width, height);
        foreach (var gradient in _gradients)
        {
            var left = x + width * gradient.TargetStart;
            var targetWidth = width * (gradient.TargetEnd - gradient.TargetStart);
            var rectangle = RectangleF.Intersect(bounds, new RectangleF(left, y, targetWidth, height));
            if (rectangle.Width <= 0 || rectangle.Height <= 0)
            {
                continue;
            }

            var gradientWidth = targetWidth / (gradient.GradientEnd - gradient.GradientStart);
            using var brush = gradient.Spectrum.ToLinearGradient(gradientWidth, x: left - gradientWidth * gradient.GradientStart);
            brush.WrapMode = WrapMode.TileFlipX;
            graphics.DrawRectangle(brush, rectangle);
        }
    }
}
