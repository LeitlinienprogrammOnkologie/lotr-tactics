namespace LotrTactics.MapImport;

/// <summary>Where a point lies on a road: segment <see cref="Segment"/> of line <see cref="Line"/>, <see cref="T"/> of the way along it.</summary>
internal readonly record struct RoadLocation(int Line, int Segment, double T, Point At, double Distance);

/// <summary>A way along the roads: the nodes it passes, their points, the segment each step follows, and its length in metres.</summary>
internal sealed record RoadPath(IReadOnlyList<int> Nodes, IReadOnlyList<Point> Points, IReadOnlyList<(int Line, int Segment)> Steps, double Length);

/// <summary>
/// The road layer as a graph. Its nodes are the lines' vertices and every point cut into them later, such as a place
/// snapped to a road. Nodes closer than a millimetre are one node, so lines that share a vertex meet there. Lines
/// also meet where they cross, and where one ends on another or within the join distance of it: road layers are
/// hand-digitised, so a road meant to join another often stops just short of it.
/// Everything is built in a fixed order from the layer, so the same layer always gives the same graph and paths.
/// </summary>
internal sealed class RoadNetwork
{
    private const double KeysPerMetre = 1000;
    private const double GridMetres = 2000;
    private const int NoLine = -1;

    private readonly List<Point[]> _lines;
    private readonly List<(double T, int Node)>[][] _cuts;
    private readonly List<Point> _nodes = [];
    private readonly Dictionary<(long, long), int> _nodeAt = [];
    private readonly List<List<Edge>> _edges = [];
    private readonly List<(int A, int B)> _gaps = [];
    private readonly bool _built;

    public RoadNetwork(IEnumerable<Point[]> lines, double joinMetres)
    {
        _lines = lines.Where(line => line.Length >= 2).ToList();
        _cuts = _lines.Select(line => Enumerable.Range(0, line.Length - 1).Select(_ => new List<(double, int)>()).ToArray()).ToArray();

        for (int line = 0; line < _lines.Count; line++)
        {
            for (int segment = 0; segment < _cuts[line].Length; segment++)
            {
                Cut(line, segment, 0, _lines[line][segment]);
                Cut(line, segment, 1, _lines[line][segment + 1]);
            }
        }

        for (int line = 0; line < _lines.Count; line++)
        {
            foreach (var end in new[] { _lines[line][0], _lines[line][^1] })
            {
                var nearest = Locate(end, exceptLine: line);
                if (nearest.Distance <= joinMetres)
                {
                    _gaps.Add((NodeAt(end), Insert(nearest)));
                }
            }
        }

        foreach (var (a, b, at) in Crossings())
        {
            Cut(a.Line, a.Segment, a.T, at);
            Cut(b.Line, b.Segment, b.T, at);
        }

        foreach (var (a, b) in _gaps)
        {
            Connect(a, b, NoLine, NoLine);
        }

        for (int line = 0; line < _lines.Count; line++)
        {
            for (int segment = 0; segment < _cuts[line].Length; segment++)
            {
                var cuts = _cuts[line][segment];
                for (int i = 1; i < cuts.Count; i++)
                {
                    Connect(cuts[i - 1].Node, cuts[i].Node, line, segment);
                }
            }
        }

        _built = true;
    }

    public Point PointOf(int node) => _nodes[node];

    /// <summary>The point on any road nearest to <paramref name="point"/>. Of equally near ones, the first in the layer wins.</summary>
    public RoadLocation Locate(Point point) => Locate(point, exceptLine: NoLine);

    private RoadLocation Locate(Point point, int exceptLine)
    {
        var best = new RoadLocation(NoLine, NoLine, 0, point, double.PositiveInfinity);
        for (int line = 0; line < _lines.Count; line++)
        {
            for (int segment = 0; line != exceptLine && segment < _cuts[line].Length; segment++)
            {
                var (t, nearest) = Geometry.Project(point, _lines[line][segment], _lines[line][segment + 1]);
                double distance = point.DistanceTo(nearest);
                if (distance < best.Distance)
                {
                    best = new RoadLocation(line, segment, t, nearest, distance);
                }
            }
        }

        return best;
    }

    /// <summary>Cuts a node into the road at <paramref name="location"/>, joined to its neighbours along the road.</summary>
    public int Insert(RoadLocation location) => Cut(location.Line, location.Segment, location.T, location.At);

    /// <summary>Cuts a node into the road <paramref name="distance"/> metres along <paramref name="path"/>.</summary>
    public int InsertAlong(RoadPath path, double distance)
    {
        double walked = 0;
        for (int step = 0; step < path.Steps.Count; step++)
        {
            var (a, b) = (path.Points[step], path.Points[step + 1]);
            double length = a.DistanceTo(b);
            if (walked + length < distance && step + 1 < path.Steps.Count)
            {
                walked += length;
                continue;
            }

            var at = a.Towards(b, length == 0 ? 0 : Math.Clamp((distance - walked) / length, 0, 1));
            var (line, segment) = path.Steps[step];
            if (line != NoLine)
            {
                return Cut(line, segment, Geometry.Project(at, _lines[line][segment], _lines[line][segment + 1]).T, at);
            }

            int node = NodeAt(at);
            Connect(path.Nodes[step], node, NoLine, NoLine);
            Connect(node, path.Nodes[step + 1], NoLine, NoLine);
            return node;
        }

        return path.Nodes[0];
    }

    /// <summary>The shortest way along the roads from node <paramref name="from"/> to node <paramref name="to"/>, or null if there is none.</summary>
    public RoadPath? ShortestPath(int from, int to)
    {
        var distance = new double[_nodes.Count];
        Array.Fill(distance, double.PositiveInfinity);
        var previous = new Edge[_nodes.Count];
        var reached = new int[_nodes.Count];
        Array.Fill(reached, -1);

        distance[from] = 0;
        var frontier = new PriorityQueue<int, double>();
        frontier.Enqueue(from, 0);
        while (frontier.TryDequeue(out int here, out double soFar))
        {
            if (soFar > distance[here])
            {
                continue;
            }

            if (here == to)
            {
                break;
            }

            foreach (var edge in _edges[here])
            {
                double viaHere = soFar + edge.Length;
                if (viaHere < distance[edge.To])
                {
                    distance[edge.To] = viaHere;
                    previous[edge.To] = edge;
                    reached[edge.To] = here;
                    frontier.Enqueue(edge.To, viaHere);
                }
            }
        }

        if (double.IsPositiveInfinity(distance[to]))
        {
            return null;
        }

        var nodes = new List<int> { to };
        var steps = new List<(int, int)>();
        for (int node = to; node != from; node = reached[node])
        {
            steps.Add((previous[node].Line, previous[node].Segment));
            nodes.Add(reached[node]);
        }

        nodes.Reverse();
        steps.Reverse();
        return new RoadPath(nodes, nodes.Select(PointOf).ToList(), steps, distance[to]);
    }

    /// <summary>
    /// Every point where segments of two different lines cross, found through a grid of squares so that only
    /// segments sharing a square are compared. A crossing is reported once, by the square it lies in, and squares
    /// are visited in order.
    /// </summary>
    private List<(RoadLocation A, RoadLocation B, Point At)> Crossings()
    {
        var grid = new Dictionary<(long, long), List<(int Line, int Segment)>>();
        for (int line = 0; line < _lines.Count; line++)
        {
            for (int segment = 0; segment < _cuts[line].Length; segment++)
            {
                var (a, b) = (_lines[line][segment], _lines[line][segment + 1]);
                for (long x = Square(Math.Min(a.X, b.X)); x <= Square(Math.Max(a.X, b.X)); x++)
                {
                    for (long y = Square(Math.Min(a.Y, b.Y)); y <= Square(Math.Max(a.Y, b.Y)); y++)
                    {
                        if (!grid.TryGetValue((x, y), out var inSquare))
                        {
                            grid.Add((x, y), inSquare = []);
                        }

                        inSquare.Add((line, segment));
                    }
                }
            }
        }

        var crossings = new List<(RoadLocation, RoadLocation, Point)>();
        foreach (var square in grid.Keys.Order())
        {
            var inSquare = grid[square];
            for (int i = 0; i < inSquare.Count; i++)
            {
                for (int j = i + 1; j < inSquare.Count; j++)
                {
                    var (p, q) = (inSquare[i], inSquare[j]);
                    if (p.Line == q.Line
                        || Geometry.Intersect(_lines[p.Line][p.Segment], _lines[p.Line][p.Segment + 1], _lines[q.Line][q.Segment], _lines[q.Line][q.Segment + 1])
                            is not var (t, u, at)
                        || (Square(at.X), Square(at.Y)) != square)
                    {
                        continue;
                    }

                    crossings.Add((new RoadLocation(p.Line, p.Segment, t, at, 0), new RoadLocation(q.Line, q.Segment, u, at, 0), at));
                }
            }
        }

        return crossings;
    }

    private static long Square(double metres) => (long)Math.Floor(metres / GridMetres);

    private int NodeAt(Point point)
    {
        var key = ((long)Math.Round(point.X * KeysPerMetre), (long)Math.Round(point.Y * KeysPerMetre));
        if (!_nodeAt.TryGetValue(key, out int node))
        {
            node = _nodes.Count;
            _nodes.Add(point);
            _edges.Add([]);
            _nodeAt.Add(key, node);
        }

        return node;
    }

    /// <summary>
    /// Adds the node at <paramref name="point"/> to segment <paramref name="segment"/> of <paramref name="line"/>,
    /// <paramref name="t"/> of the way along it. Once the network is built, it is joined to its neighbours there.
    /// </summary>
    private int Cut(int line, int segment, double t, Point point)
    {
        int node = NodeAt(point);
        var cuts = _cuts[line][segment];
        if (cuts.Exists(c => c.Node == node))
        {
            return node;
        }

        int index = cuts.FindIndex(c => c.T > t);
        if (index < 0)
        {
            index = cuts.Count;
        }

        cuts.Insert(index, (t, node));
        if (_built)
        {
            if (index > 0)
            {
                Connect(cuts[index - 1].Node, node, line, segment);
            }

            if (index + 1 < cuts.Count)
            {
                Connect(node, cuts[index + 1].Node, line, segment);
            }
        }

        return node;
    }

    private void Connect(int a, int b, int line, int segment)
    {
        if (a == b)
        {
            return;
        }

        double length = _nodes[a].DistanceTo(_nodes[b]);
        _edges[a].Add(new Edge(b, length, line, segment));
        _edges[b].Add(new Edge(a, length, line, segment));
    }

    /// <summary>A step to node <see cref="To"/> along segment <see cref="Segment"/> of <see cref="Line"/>, or along a gap between roads if the line is -1.</summary>
    private readonly record struct Edge(int To, double Length, int Line, int Segment);
}
