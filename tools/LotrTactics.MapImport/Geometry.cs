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

internal static class Geometry
{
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
