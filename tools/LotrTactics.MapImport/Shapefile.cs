using System.Buffers.Binary;
using System.Text;

namespace LotrTactics.MapImport;

/// <summary>A named shape from a layer: one point, or a line made of one or more parts.</summary>
internal sealed record Feature(string Name, IReadOnlyList<Point[]> Parts);

/// <summary>
/// Reads an ESRI shapefile layer: its geometry (.shp) and the NAME column of its attribute table (.dbf). Only point
/// and polyline layers are supported, which is all the import needs. Z and M values are ignored.
/// </summary>
internal static class Shapefile
{
    private const int FileCode = 9994;
    private const int HeaderLength = 100;

    /// <summary>The layer's named shapes, in file order. Empty shapes and deleted records are left out.</summary>
    /// <exception cref="MapImportException">The layer is not a readable point or polyline shapefile with a NAME column.</exception>
    public static IReadOnlyList<Feature> Read(string basePath)
    {
        var shapes = ReadShapes(basePath + ".shp");
        var names = ReadNames(basePath + ".dbf");
        if (shapes.Count != names.Count)
        {
            throw new MapImportException(
                $"The layer '{basePath}' has {shapes.Count} shapes but {names.Count} attribute records.");
        }

        var features = new List<Feature>();
        for (int i = 0; i < shapes.Count; i++)
        {
            if (shapes[i] is { } parts && names[i] is { } name)
            {
                features.Add(new Feature(name, parts));
            }
        }

        return features;
    }

    private static List<Point[][]?> ReadShapes(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        if (data.Length < HeaderLength || BinaryPrimitives.ReadInt32BigEndian(data) != FileCode)
        {
            throw new MapImportException($"'{path}' is not a shapefile.");
        }

        var shapes = new List<Point[][]?>();
        int offset = HeaderLength;
        while (offset + 8 <= data.Length)
        {
            int contentLength = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset + 4)) * 2;
            var content = data.AsSpan(offset + 8, contentLength);
            offset += 8 + contentLength;

            int type = BinaryPrimitives.ReadInt32LittleEndian(content);
            shapes.Add(type switch
            {
                0 => null,
                1 or 11 or 21 => [[ReadPoint(content[4..])]],
                3 or 13 or 23 => ReadPolyLine(content),
                _ => throw new MapImportException($"'{path}' holds shapes of type {type}; only points and polylines can be imported."),
            });
        }

        return shapes;
    }

    private static Point[][] ReadPolyLine(ReadOnlySpan<byte> content)
    {
        int partCount = BinaryPrimitives.ReadInt32LittleEndian(content[36..]);
        int pointCount = BinaryPrimitives.ReadInt32LittleEndian(content[40..]);
        var starts = new int[partCount + 1];
        for (int i = 0; i < partCount; i++)
        {
            starts[i] = BinaryPrimitives.ReadInt32LittleEndian(content[(44 + (4 * i))..]);
        }

        starts[partCount] = pointCount;
        int pointsAt = 44 + (4 * partCount);
        var parts = new Point[partCount][];
        for (int i = 0; i < partCount; i++)
        {
            parts[i] = new Point[starts[i + 1] - starts[i]];
            for (int j = 0; j < parts[i].Length; j++)
            {
                parts[i][j] = ReadPoint(content[(pointsAt + (16 * (starts[i] + j)))..]);
            }
        }

        return parts;
    }

    private static Point ReadPoint(ReadOnlySpan<byte> bytes) =>
        new(BinaryPrimitives.ReadDoubleLittleEndian(bytes), BinaryPrimitives.ReadDoubleLittleEndian(bytes[8..]));

    /// <summary>The NAME of each record, or null for a deleted record. Text is read as Latin-1 and trimmed.</summary>
    private static List<string?> ReadNames(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        if (data.Length < 32)
        {
            throw new MapImportException($"'{path}' is not a dBASE table.");
        }

        int recordCount = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4));
        int headerLength = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(8));
        int recordLength = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(10));

        int nameOffset = -1;
        int nameWidth = 0;
        int fieldOffset = 1;
        for (int at = 32; at + 32 <= headerLength && data[at] != 0x0D; at += 32)
        {
            string field = Encoding.ASCII.GetString(data, at, 11).TrimEnd('\0', ' ');
            int width = data[at + 16];
            if (string.Equals(field, "NAME", StringComparison.OrdinalIgnoreCase))
            {
                nameOffset = fieldOffset;
                nameWidth = width;
            }

            fieldOffset += width;
        }

        if (nameOffset < 0)
        {
            throw new MapImportException($"'{path}' has no NAME column.");
        }

        var names = new List<string?>(recordCount);
        for (int i = 0; i < recordCount; i++)
        {
            int record = headerLength + (i * recordLength);
            names.Add(data[record] == (byte)'*'
                ? null
                : Encoding.Latin1.GetString(data, record + nameOffset, nameWidth).Trim(' ', '\0'));
        }

        return names;
    }
}
