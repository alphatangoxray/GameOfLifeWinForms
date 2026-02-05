namespace GameOfLifeWinForms;

using SkiaSharp;
using SkiaSharp.Views.Desktop;
using System.Reflection;

[Flags]
public enum RoundCorners {
    None = 0,
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 4,
    BottomLeft = 8,
    All = 15
}


public class SKCell {
    private SKRoundRect _rr;
    private float _cornerRadius;
    private SKPoint[][] _cornerRadii = new SKPoint[16][];

    private byte _neighbors = 0;

    public void SetNeighbors(byte neighbors) {
        _neighbors = neighbors;
        SetCornersBasedOnNeighbors();       
    }

    private void SetCornersBasedOnNeighbors() {
        /* Neighbor bit mapping:
        _____________
        | 1 | 2 | 4 |
        |---|---|---|
        | 8 |   |16 |
        |---|---|---|
        |32 |64 |128|
        -------------
        So bitmask to find neighbor to the top, left, or top-left would be 1 | 2 | 8 = 11
        */
        var corners = RoundCorners.None;
        corners |= (_neighbors & 11) == 0 ? RoundCorners.TopLeft : 0;
        corners |= (_neighbors & 22) == 0 ? RoundCorners.TopRight : 0;
        corners |= (_neighbors & 208) == 0 ? RoundCorners.BottomRight : 0;
        corners |= (_neighbors & 104) == 0 ? RoundCorners.BottomLeft : 0;
        _rr.SetRectRadii(_rr.Rect, _cornerRadii[(int)corners]);
    }

    public SKRoundRect CellRect {
        get { return _rr; }
    }

    public SKCell(float cornerRadius) {
        _rr = new SKRoundRect();
        _cornerRadius = cornerRadius;
        InitializeCornerRadii();
    }

    public void SetRect(SKRect rect) {
        _rr.SetRect(rect);
    }

    private void InitializeCornerRadii() {
        SKPoint round = new(_cornerRadius, _cornerRadius);
        SKPoint sharp = new(0, 0);

        // Precompute corner radii for all 16 combinations
        for (int i = 0; i < 16; i++) {
            // Check bits 0 through 3 to decide if a corner is round or sharp
            _cornerRadii[i] = [  
                (i & 1) != 0 ? round : sharp, // Top-Left
                (i & 2) != 0 ? round : sharp, // Top-Right
                (i & 4) != 0 ? round : sharp, // Bottom-Right
                (i & 8) != 0 ? round : sharp  // Bottom-Left
            ];
        }
    }

}


public static class SKExtensions {
    public static void DrawCell(this SKCanvas canvas, SKCell cell, SKPaint paint) {
        canvas.DrawRoundRect(cell.CellRect, paint);
    }

    public static Dictionary<string, SKColor> ToColorDictionary(this SKColors colors) {
        var source = typeof(SKColors)
            .GetFields(BindingFlags.Static | BindingFlags.Public)
            .Select(x => new KeyValuePair<string, SKColor>(
                x.Name,
                (SKColor)(x.GetValue(null) ?? SKColors.Black)
            ))
            .ToDictionary(x => x.Key, x => x.Value);
        return source;
    }
}


public class GeometryHelper {
    public static List<Point> GetPointsInCircle(int centerX, int centerY, int radius) {
        List<Point> points = [];

        // Define the bounding box of the circle to minimize iterations
        int minX = centerX - radius;
        int maxX = centerX + radius;
        int minY = centerY - radius;
        int maxY = centerY + radius;

        // Pre-calculate radius squared to avoid expensive Square Root operations
        int rSquared = radius * radius;

        for (int x = minX; x <= maxX; x++) {
            for (int y = minY; y <= maxY; y++) {
                // Calculate distance from center (squared)
                int dx = x - centerX;
                int dy = y - centerY;
                int distanceSquared = dx * dx + dy * dy;

                if (distanceSquared <= rSquared) {
                    points.Add(new Point(x, y));
                }
            }
        }

        return points;
    }
    
}