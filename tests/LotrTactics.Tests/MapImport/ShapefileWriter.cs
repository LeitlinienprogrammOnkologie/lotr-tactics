using System.Buffers.Binary;
using System.Text;

namespace LotrTactics.Tests.MapImport;

/// <summary>
/// Writes small ESRI shapefiles (.shp with a .dbf of one NAME column) for synthetic map-import fixtures, so the tests
/// never need the ME-GIS layers. It follows the published format: a 100-byte header, then big-endian record headers
/// and little-endian content; the .dbf is dBASE III with fixed-width text fields.
/// </summary>
internal static class ShapefileWriter
{
    private const int PointType = 1;
    private const int PolyLineType = 3;
    private const int NameWidth = 40;

    /// <summary>A point layer: one named point per record.</summary>
    public static void WritePoints(string basePath, IReadOnlyList<(string Name, double X, double Y)> points)
    {
        var records = points.Select(p =>
        {
            var content = new byte[20];
            BinaryPrimitives.WriteInt32LittleEndian(content, PointType);
            BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(4), p.X);
            BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(12), p.Y);
            return content;
        }).ToList();
        var all = points.Select(p => (p.X, p.Y)).ToList();
        WriteShp(basePath + ".shp", PointType, all, records);
        WriteDbf(basePath + ".dbf", points.Select(p => p.Name).ToList());
    }

    /// <summary>A line layer: one named polyline per record, each made of one or more parts.</summary>
    public static void WriteLines(string basePath, IReadOnlyList<(string Name, (double X, double Y)[][] Parts)> lines)
    {
        var records = lines.Select(line =>
        {
            var points = line.Parts.SelectMany(p => p).ToList();
            var content = new byte[44 + (4 * line.Parts.Length) + (16 * points.Count)];
            BinaryPrimitives.WriteInt32LittleEndian(content, PolyLineType);
            WriteBox(content.AsSpan(4), points);
            BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(36), line.Parts.Length);
            BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(40), points.Count);
            int start = 0;
            for (int i = 0; i < line.Parts.Length; i++)
            {
                BinaryPrimitives.WriteInt32LittleEndian(content.AsSpan(44 + (4 * i)), start);
                start += line.Parts[i].Length;
            }

            int offset = 44 + (4 * line.Parts.Length);
            foreach (var (x, y) in points)
            {
                BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(offset), x);
                BinaryPrimitives.WriteDoubleLittleEndian(content.AsSpan(offset + 8), y);
                offset += 16;
            }

            return content;
        }).ToList();
        WriteShp(basePath + ".shp", PolyLineType, lines.SelectMany(l => l.Parts.SelectMany(p => p)).ToList(), records);
        WriteDbf(basePath + ".dbf", lines.Select(l => l.Name).ToList());
    }

    private static void WriteShp(string path, int shapeType, List<(double X, double Y)> allPoints, List<byte[]> records)
    {
        using var file = new MemoryStream();
        var header = new byte[100];
        BinaryPrimitives.WriteInt32BigEndian(header, 9994);
        int lengthInWords = (100 + records.Sum(r => 8 + r.Length)) / 2;
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(24), lengthInWords);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(28), 1000);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(32), shapeType);
        WriteBox(header.AsSpan(36), allPoints);
        file.Write(header);

        for (int i = 0; i < records.Count; i++)
        {
            var recordHeader = new byte[8];
            BinaryPrimitives.WriteInt32BigEndian(recordHeader, i + 1);
            BinaryPrimitives.WriteInt32BigEndian(recordHeader.AsSpan(4), records[i].Length / 2);
            file.Write(recordHeader);
            file.Write(records[i]);
        }

        File.WriteAllBytes(path, file.ToArray());
    }

    private static void WriteBox(Span<byte> target, List<(double X, double Y)> points)
    {
        if (points.Count == 0)
        {
            return;
        }

        BinaryPrimitives.WriteDoubleLittleEndian(target, points.Min(p => p.X));
        BinaryPrimitives.WriteDoubleLittleEndian(target[8..], points.Min(p => p.Y));
        BinaryPrimitives.WriteDoubleLittleEndian(target[16..], points.Max(p => p.X));
        BinaryPrimitives.WriteDoubleLittleEndian(target[24..], points.Max(p => p.Y));
    }

    private static void WriteDbf(string path, List<string> names)
    {
        const int headerLength = 32 + 32 + 1;
        const int recordLength = 1 + NameWidth;
        using var file = new MemoryStream();
        var header = new byte[32];
        header[0] = 0x03;
        header[1] = 123;
        header[2] = 1;
        header[3] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), names.Count);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(8), headerLength);
        BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(10), recordLength);
        file.Write(header);

        var field = new byte[32];
        Encoding.ASCII.GetBytes("NAME").CopyTo(field, 0);
        field[11] = (byte)'C';
        field[16] = NameWidth;
        file.Write(field);
        file.WriteByte(0x0D);

        foreach (string name in names)
        {
            file.WriteByte((byte)' ');
            file.Write(Encoding.Latin1.GetBytes(name.PadRight(NameWidth)));
        }

        file.WriteByte(0x1A);
        File.WriteAllBytes(path, file.ToArray());
    }
}
