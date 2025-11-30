using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using NtsPolygon = NetTopologySuite.Geometries.Polygon;
using NtsCoordinate = NetTopologySuite.Geometries.Coordinate;
using NtsEnvelope = NetTopologySuite.Geometries.Envelope;
using VoronoiBuilder = NetTopologySuite.Triangulate.VoronoiDiagramBuilder;
using NtsFactory = NetTopologySuite.NtsGeometryServices;

namespace Polygon_Triangulasi_Demo_App.Controls;

public enum AppMode
{
    None,
    Voronoi,
    Thiessen,
    Monotone
}

public class VoronoiView : Control
{
    // STEP 1: Configuration & State
    private const double WorldSize = 10.0;
    private readonly List<Point> _points = new();
    private List<NtsPolygon> _allPolygons = new();
    private List<NtsPolygon> _innerPolygons = new();
    private List<Point> _voronoiVertices = new();
    public AppMode CurrentMode { get; private set; } = AppMode.None;

    private static readonly IBrush BackgroundBrush = Brushes.White;
    private static readonly Pen AxisPen = new(Brushes.Black, 1);
    private static readonly Pen VoronoiPen = new(Brushes.Blue, 1.5);
    private static readonly Pen ThiessenPen = new(Brushes.Green, 1.5);
    private static readonly Pen MonoBoundPen = new(Brushes.Gray, 1.5);
    private static readonly Pen MonoDiagPen = new(Brushes.Purple, 1.5, new DashStyle(new double[] { 4, 2 }, 0));
    private static readonly IBrush PointFill = Brushes.Red;
    private static readonly IBrush VertexFill = Brushes.Black;
    private static readonly Typeface LabelFont = new("Arial");

    // STEP 2: API
    public void Reset()
    {
        _points.Clear();
        _allPolygons.Clear();
        _innerPolygons.Clear();
        _voronoiVertices.Clear();
        CurrentMode = AppMode.None;
        InvalidateVisual();
    }

    public void SetModeVoronoi()
    {
        CurrentMode = AppMode.Voronoi;
        ComputeGeometries();
        InvalidateVisual();
    }

    public void SetModeThiessen()
    {
        CurrentMode = AppMode.Thiessen;
        ComputeGeometries();
        InvalidateVisual();
    }

    public void SetModeMonotone()
    {
        if (_innerPolygons.Count == 0)
        {
            Console.WriteLine("Warning: No inner polygons. Generate Voronoi/Thiessen first.");
            return;
        }
        CurrentMode = AppMode.Monotone;
        InvalidateVisual();
    }

    // STEP 3: Voronoi Generation
    private void ComputeGeometries()
    {
        _allPolygons.Clear();
        _innerPolygons.Clear();
        _voronoiVertices.Clear();

        if (_points.Count < 3) return;

        var gf = NtsFactory.Instance.CreateGeometryFactory();
        var coords = _points.Select(p => new NtsCoordinate(p.X, p.Y)).ToArray();
        var env = new NtsEnvelope(0, WorldSize, 0, WorldSize);

        var builder = new VoronoiBuilder();
        builder.SetSites(coords);
        builder.ClipEnvelope = env;
        var diagram = builder.GetDiagram(gf);

        var vertexSet = new HashSet<(double, double)>();

        for (int i = 0; i < diagram.NumGeometries; i++)
        {
            if (diagram.GetGeometryN(i) is not NtsPolygon poly) continue;

            _allPolygons.Add(poly);

            bool isBoundary = false;
            foreach (var coord in poly.ExteriorRing.Coordinates)
            {
                vertexSet.Add((coord.X, coord.Y));

                if (Math.Abs(coord.X) < 1e-9 || Math.Abs(coord.X - WorldSize) < 1e-9 ||
                    Math.Abs(coord.Y) < 1e-9 || Math.Abs(coord.Y - WorldSize) < 1e-9)
                {
                    isBoundary = true;
                }
            }

            if (!isBoundary) _innerPolygons.Add(poly);
        }

        _voronoiVertices = vertexSet.Select(v => new Point(v.Item1, v.Item2)).ToList();
    }

    // STEP 4: Rendering
    public override void Render(DrawingContext context)
    {
        var bounds = Bounds;
        context.DrawRectangle(BackgroundBrush, null, bounds);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        var transform = CalculateTransform(bounds);
        DrawAxes(context, transform);

        if (CurrentMode == AppMode.Voronoi)
        {
            DrawPolygons(context, transform, _allPolygons, VoronoiPen);
            DrawVertices(context, transform);
            DrawSites(context, transform);
        }
        else if (CurrentMode == AppMode.Thiessen)
        {
            DrawPolygons(context, transform, _innerPolygons, ThiessenPen);
            DrawSites(context, transform);
        }
        else if (CurrentMode == AppMode.Monotone)
        {
            DrawMonotoneTriangulation(context, transform);
        }
        else
        {
            DrawSites(context, transform);
        }
    }

    private void DrawPolygons(DrawingContext context, Matrix transform, List<NtsPolygon> polygons, Pen pen)
    {
        foreach (var poly in polygons)
        {
            var geometry = CreateStreamGeometry(poly, transform);
            context.DrawGeometry(null, pen, geometry);
        }
    }

    private void DrawSites(DrawingContext context, Matrix transform)
    {
        foreach (var p in _points)
        {
            var screenPoint = transform.Transform(p);
            context.DrawEllipse(PointFill, null, screenPoint, 4, 4);
        }
    }

    private void DrawVertices(DrawingContext context, Matrix transform)
    {
        foreach (var v in _voronoiVertices)
        {
            var screenPoint = transform.Transform(v);
            context.DrawEllipse(VertexFill, null, screenPoint, 3, 3);
        }
    }

    private void DrawAxes(DrawingContext context, Matrix transform)
    {
        for (int i = 0; i <= (int)WorldSize; i++)
        {
            var pX = transform.Transform(new Point(i, 0));
            context.DrawLine(AxisPen, pX, new Point(pX.X, pX.Y + 5));
            var tX = new FormattedText(i.ToString(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFont, 10, Brushes.Black);
            context.DrawText(tX, new Point(pX.X - 3, pX.Y + 6));

            var pY = transform.Transform(new Point(0, i));
            context.DrawLine(AxisPen, pY, new Point(pY.X - 5, pY.Y));
            var tY = new FormattedText(i.ToString(), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelFont, 10, Brushes.Black);
            context.DrawText(tY, new Point(pY.X - 15, pY.Y - 6));
        }

        var origin = transform.Transform(new Point(0, 0));
        var topR = transform.Transform(new Point(WorldSize, WorldSize));
        context.DrawRectangle(null, AxisPen, new Rect(new Point(origin.X, topR.Y), new Point(topR.X, origin.Y)));
    }

    // STEP 5: Monotone Triangulation
    private void DrawMonotoneTriangulation(DrawingContext context, Matrix transform)
    {
        foreach (var poly in _innerPolygons)
        {
            var geometry = CreateStreamGeometry(poly, transform);
            context.DrawGeometry(null, MonoBoundPen, geometry);

            var diagonals = TriangulateMonotoneY(poly);
            foreach (var (c1, c2) in diagonals)
            {
                var p1 = transform.Transform(new Point(c1.X, c1.Y));
                var p2 = transform.Transform(new Point(c2.X, c2.Y));
                context.DrawLine(MonoDiagPen, p1, p2);
            }
        }
    }

    private List<(NtsCoordinate, NtsCoordinate)> TriangulateMonotoneY(NtsPolygon polygon)
    {
        var diagonals = new List<(NtsCoordinate, NtsCoordinate)>();
        var coords = polygon.ExteriorRing.Coordinates.Take(polygon.ExteriorRing.Coordinates.Length - 1).ToList();
        int n = coords.Count;
        if (n < 3) return diagonals;

        var minY = coords.OrderBy(c => c.Y).ThenBy(c => c.X).First();
        var maxY = coords.OrderByDescending(c => c.Y).ThenBy(c => c.X).First();

        int iMin = coords.IndexOf(minY);
        int iMax = coords.IndexOf(maxY);

        List<int> leftChainIndices;
        List<int> rightChainIndices;

        if (iMin < iMax)
        {
            leftChainIndices = Enumerable.Range(iMin, (iMax - iMin) + 1).ToList();
            rightChainIndices = Enumerable.Range(iMax, n - iMax).ToList();
            rightChainIndices.AddRange(Enumerable.Range(0, iMin + 1));
        }
        else
        {
            rightChainIndices = Enumerable.Range(iMax, (iMin - iMax) + 1).ToList();
            leftChainIndices = Enumerable.Range(iMin, n - iMin).ToList();
            leftChainIndices.AddRange(Enumerable.Range(0, iMax + 1));
        }

        bool IsLeftChain(int idx) => leftChainIndices.Contains(idx);

        var allIndices = new List<int>(leftChainIndices);
        if (rightChainIndices.Count > 2)
        {
            allIndices.AddRange(rightChainIndices.GetRange(1, rightChainIndices.Count - 2));
        }

        var sortedIndices = allIndices
            .OrderByDescending(i => coords[i].Y)
            .ThenBy(i => coords[i].X)
            .ToList();

        if (sortedIndices.Count < 2) return diagonals;

        var stack = new Stack<int>();
        stack.Push(sortedIndices[0]);
        stack.Push(sortedIndices[1]);

        var geometryFactory = NtsFactory.Instance.CreateGeometryFactory();

        for (int j = 2; j < sortedIndices.Count; j++)
        {
            int uj = sortedIndices[j];

            if (IsLeftChain(uj) != IsLeftChain(stack.Peek()))
            {
                while (stack.Count > 0)
                {
                    int popped = stack.Pop();
                    if (stack.Count > 0) diagonals.Add((coords[uj], coords[popped]));
                }
                stack.Push(sortedIndices[j - 1]);
                stack.Push(uj);
            }
            else
            {
                int lastPopped = stack.Pop();

                while (stack.Count > 0)
                {
                    var midPoint = new NtsCoordinate(
                        (coords[uj].X + coords[stack.Peek()].X) / 2,
                        (coords[uj].Y + coords[stack.Peek()].Y) / 2);

                    if (polygon.Contains(geometryFactory.CreatePoint(midPoint)))
                    {
                        diagonals.Add((coords[uj], coords[stack.Peek()]));
                        lastPopped = stack.Pop();
                    }
                    else break;
                }
                stack.Push(lastPopped);
                stack.Push(uj);
            }
        }

        var stackList = stack.ToList();
        if (stackList.Count > 2)
        {
            int un = sortedIndices.Last();
            for (int k = 1; k < stackList.Count - 1; k++)
            {
                diagonals.Add((coords[un], coords[stackList[k]]));
            }
        }

        return diagonals;
    }

    // STEP 6: Input Handling
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var mousePos = e.GetPosition(this);
        var transform = CalculateTransform(Bounds);

        if (!transform.HasInverse) return;

        var worldPoint = transform.Invert().Transform(mousePos);

        if (worldPoint.X >= 0 && worldPoint.X <= WorldSize && worldPoint.Y >= 0 && worldPoint.Y <= WorldSize)
        {
            const double clickRadius = 0.3;
            var nearbyPoint = _points.FirstOrDefault(p =>
                Math.Sqrt(Math.Pow(p.X - worldPoint.X, 2) + Math.Pow(p.Y - worldPoint.Y, 2)) < clickRadius);

            if (nearbyPoint != default)
            {
                _points.Remove(nearbyPoint);
                if (CurrentMode != AppMode.None)
                {
                    ComputeGeometries();
                }
            }
            else
            {
                _points.Add(worldPoint);
            }

            InvalidateVisual();
        }
    }

    // STEP 7: Math & Transforms
    private Matrix CalculateTransform(Rect screenBounds)
    {
        double margin = 40;
        double w = screenBounds.Width - (margin * 2);
        double h = screenBounds.Height - (margin * 2);

        if (w <= 0 || h <= 0) return Matrix.Identity;

        double scale = Math.Min(w / WorldSize, h / WorldSize);
        double offsetX = margin + (w - (WorldSize * scale)) / 2;
        double offsetY = margin + (h - (WorldSize * scale)) / 2 + (WorldSize * scale);

        return new Matrix(scale, 0, 0, -scale, offsetX, offsetY);
    }

    private StreamGeometry CreateStreamGeometry(NtsPolygon poly, Matrix transform)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var coords = poly.ExteriorRing.Coordinates;
            if (coords.Length > 0)
            {
                ctx.BeginFigure(transform.Transform(new Point(coords[0].X, coords[0].Y)), true);
                for (int i = 1; i < coords.Length; i++)
                {
                    ctx.LineTo(transform.Transform(new Point(coords[i].X, coords[i].Y)));
                }
                ctx.EndFigure(true);
            }
        }
        return geometry;
    }
}