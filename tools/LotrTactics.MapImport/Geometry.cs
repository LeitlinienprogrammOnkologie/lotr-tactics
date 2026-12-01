namespace LotrTactics.MapImport;

/// <summary>A point in the layers' projected coordinates, in metres.</summary>
internal readonly record struct Point(double X, double Y)
{
    public double DistanceTo(Point other)
    {
        double dx = other.X - X;
        double dy = other.Y - Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>The point <paramref name="t"/> of the way from this point to <paramref name="to"/>.</summary>
    public Point Towards(Point to, double t) => new(X + ((to.X - X) * t), Y + ((to.Y - Y) * t));
}

/// <summary>An upright rectangle in the layers' projected coordinates, in metres.</summary>
internal readonly record struct Bounds(double MinX, double MinY, double MaxX, double MaxY)
{
    /// <summary>The smallest rectangle holding every one of <paramref name="points"/>, which must not be empty.</summary>
    public static Bounds Around(IEnumerable<Point> points)
    {
        var all = points.ToList();
        return new Bounds(all.Min(p => p.X), all.Min(p => p.Y), all.Max(p => p.X), all.Max(p => p.Y));
    }

    /// <summary>The length of the longer side.</summary>
    public double LongerSide => Math.Max(MaxX - MinX, MaxY - MinY);

    /// <summary>This rectangle moved out by <paramref name="margin"/> on every side.</summary>
    public Bounds Widened(double margin) => new(MinX - margin, MinY - margin, MaxX + margin, MaxY + margin);
}

internal static class Geometry
{
    /// <summary>
    /// The pieces of the polyline <paramref name="line"/> that lie inside <paramref name="bounds"/>, cut where it crosses
    /// the edges, in order along the line.
    /// </summary>
    public static List<List<Point>> Clip(IReadOnlyList<Point> line, Bounds bounds)
    {
        var pieces = new List<List<Point>>();
        List<Point>? piece = null;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            if (ClipSegment(line[i], line[i + 1], bounds) is not var (from, to))
            {
                piece = null;
                continue;
            }

            if (piece is null || piece[^1] != from)
            {
                piece = [from];
                pieces.Add(piece);
            }

            piece.Add(to);
            if (to != line[i + 1])
            {
                piece = null;
            }
        }

        return pieces;
    }

    /// <summary>
    /// The polyline <paramref name="line"/> with every vertex left out that lies within <paramref name="tolerance"/> of
    /// the line its neighbours kept would draw (Douglas and Peucker). The ends are always kept.
    /// </summary>
    public static List<Point> Simplify(IReadOnlyList<Point> line, double tolerance)
    {
        if (line.Count < 3)
        {
            return [.. line];
        }

        var keep = new bool[line.Count];
        keep[0] = keep[^1] = true;
        var spans = new Stack<(int From, int To)>();
        spans.Push((0, line.Count - 1));
        while (spans.Count > 0)
        {
            var (from, to) = spans.Pop();
            int farthest = -1;
            double distance = tolerance;
            for (int i = from + 1; i < to; i++)
            {
                double d = line[i].DistanceTo(Project(line[i], line[from], line[to]).Nearest);
                if (d > distance)
                {
                    (farthest, distance) = (i, d);
                }
            }

            if (farthest >= 0)
            {
                keep[farthest] = true;
                spans.Push((from, farthest));
                spans.Push((farthest, to));
            }
        }

        return [.. line.Where((_, i) => keep[i])];
    }

    /// <summary>The part of segment <paramref name="a"/>–<paramref name="b"/> inside <paramref name="bounds"/>, or null if none is (Liang and Barsky).</summary>
    private static (Point From, Point To)? ClipSegment(Point a, Point b, Bounds bounds)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double enter = 0, leave = 1;
        foreach (var (p, q) in new[] { (-dx, a.X - bounds.MinX), (dx, bounds.MaxX - a.X), (-dy, a.Y - bounds.MinY), (dy, bounds.MaxY - a.Y) })
        {
            if (p == 0)
            {
                if (q < 0)
                {
                    return null;
                }

                continue;
            }

            double r = q / p;
            if (p < 0)
            {
                enter = Math.Max(enter, r);
            }
            else
            {
                leave = Math.Min(leave, r);
            }
        }

        return enter > leave ? null : (enter == 0 ? a : a.Towards(b, enter), leave == 1 ? b : a.Towards(b, leave));
    }

    /// <summary>
    /// Where the polyline <paramref name="path"/> crosses any of <paramref name="lines"/>, as distances along the
    /// path, in order. A crossing exactly at a vertex of the path is counted once.
    /// </summary>
    public static List<double> Crossings(IReadOnlyList<Point> path, IReadOnlyList<Point[]> lines)
    {
        var crossings = new List<double>();
        double walked = 0;
        for (int i = 0; i + 1 < path.Count; i++)
        {
            var (a, b) = (path[i], path[i + 1]);
            bool last = i + 2 == path.Count;
            foreach (var line in lines)
            {
                for (int j = 0; j + 1 < line.Length; j++)
                {
                    if (Intersect(a, b, line[j], line[j + 1]) is var (t, _, _) && (t < 1 || last))
                    {
                        crossings.Add(walked + (t * a.DistanceTo(b)));
                    }
                }
            }

            walked += a.DistanceTo(b);
        }

        crossings.Sort();
        return crossings;
    }

    /// <summary>The point of segment <paramref name="a"/>–<paramref name="b"/> nearest to <paramref name="p"/>, and how far along it lies (0 to 1).</summary>
    public static (double T, Point Nearest) Project(Point p, Point a, Point b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double lengthSquared = (dx * dx) + (dy * dy);
        double t = lengthSquared == 0 ? 0 : Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / lengthSquared, 0, 1);
        return (t, a.Towards(b, t));
    }

    /// <summary>
    /// Where segment <paramref name="a"/>–<paramref name="b"/> meets segment <paramref name="c"/>–<paramref name="d"/>,
    /// with how far along each it lies, or null if they don't meet or run parallel.
    /// </summary>
    public static (double T, double U, Point At)? Intersect(Point a, Point b, Point c, Point d)
    {
        double rx = b.X - a.X, ry = b.Y - a.Y;
        double sx = d.X - c.X, sy = d.Y - c.Y;
        double denominator = (rx * sy) - (ry * sx);
        if (denominator == 0)
        {
            return null;
        }

        double qx = c.X - a.X, qy = c.Y - a.Y;
        double t = ((qx * sy) - (qy * sx)) / denominator;
        double u = ((qx * ry) - (qy * rx)) / denominator;
        return t is >= 0 and <= 1 && u is >= 0 and <= 1 ? (t, u, a.Towards(b, t)) : null;
    }
}
