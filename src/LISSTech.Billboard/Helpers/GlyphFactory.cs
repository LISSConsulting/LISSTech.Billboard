using System;
using System.Windows;
using System.Windows.Media;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Helpers;

/// <summary>Vector tiles for the Modern design: a soft accent disc with a stroked glyph, in a 48 x 48 space.</summary>
internal static class GlyphFactory
{
    public const string RestartName = "restart";

    // Clock with a restart arrow: a 290 degree arc, an arrow head at its end, and clock hands.
    private const string RestartArc = "M 24 9 A 15 15 0 1 1 9.9 18.87";
    private const string RestartHead = "M 3.74 24.08 L 9.9 18.87 L 11.26 26.82";
    private const string RestartHands = "M 24 16 L 24 24 L 30 28";

    public static ImageSource Restart(Brush tile, Brush stroke)
    {
        var group = Tile(tile);
        var pen = Pen(stroke);
        group.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(RestartArc)));
        group.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(RestartHead)));
        group.Children.Add(new GeometryDrawing(null, pen, Geometry.Parse(RestartHands)));
        return Freeze(group);
    }

    /// <summary>Type glyph (info, alert, ...) from the shared 24 x 24 icon geometry, centred in the tile.</summary>
    public static ImageSource TypeGlyph(Geometry icon24, Brush tile, Brush stroke)
    {
        var group = Tile(tile);
        var geometry = icon24.Clone();
        geometry.Transform = new TransformGroup
        {
            Children =
            {
                new ScaleTransform(1.1, 1.1),
                new TranslateTransform(10.8, 10.8)
            }
        };
        group.Children.Add(new GeometryDrawing(null, Pen(stroke), geometry));
        return Freeze(group);
    }

    public static Geometry RingArc(double fraction, double radius, double center)
    {
        // Clockwise from 12 o'clock, covering the share still left.
        if (fraction <= 0)
            return Geometry.Empty;
        if (fraction >= 0.9999)
            return new EllipseGeometry(new Point(center, center), radius, radius);

        var angle = fraction * 2 * Math.PI;
        var end = new Point(center + radius * Math.Sin(angle), center - radius * Math.Cos(angle));
        var figure = new PathFigure { StartPoint = new Point(center, center - radius), IsClosed = false };
        figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, fraction > 0.5, SweepDirection.Clockwise, true));
        return new PathGeometry(new[] { figure });
    }

    private static DrawingGroup Tile(Brush fill)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(fill, null, new EllipseGeometry(new Point(24, 24), 24, 24)));
        return group;
    }

    private static Pen Pen(Brush stroke) => new Pen(stroke, 2.6)
    {
        StartLineCap = PenLineCap.Round,
        EndLineCap = PenLineCap.Round,
        LineJoin = PenLineJoin.Round
    };

    private static ImageSource Freeze(DrawingGroup group)
    {
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }
}
