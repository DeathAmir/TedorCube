using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace TedorBox.Pack;

public sealed class PkArchive
{
    private const int Version = 1;
    private static readonly byte[] Magic = "TBPK"u8.ToArray();
    private readonly Dictionary<string, byte[]> _entries;

    private PkArchive(Dictionary<string, byte[]> entries) => _entries = entries;

    public IReadOnlyCollection<string> Entries => _entries.Keys;

    public bool TryGetBytes(string path, out byte[] bytes) =>
        _entries.TryGetValue(Normalize(path), out bytes!);

    public byte[] GetBytes(string path) => TryGetBytes(path, out var bytes)
        ? bytes
        : throw new FileNotFoundException($"Asset '{path}' was not found in TedorBox.pk.");

    public Stream Open(string path) => new MemoryStream(GetBytes(path), writable: false);

    public static PkArchive Load(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var reader = new BinaryReader(input, Encoding.UTF8, leaveOpen: true);
        var magic = reader.ReadBytes(4);
        if (!magic.AsSpan().SequenceEqual(Magic)) throw new InvalidDataException("Invalid TedorBox.pk magic.");
        if (reader.ReadInt32() != Version) throw new InvalidDataException("Unsupported TedorBox.pk version.");

        int count = reader.ReadInt32();
        if (count < 0 || count > 100_000) throw new InvalidDataException("Invalid TedorBox.pk entry count.");
        var entries = new Dictionary<string, byte[]>(count, StringComparer.Ordinal);

        for (int i = 0; i < count; i++)
        {
            int pathLength = reader.ReadUInt16();
            if (pathLength <= 0 || pathLength > 4096) throw new InvalidDataException("Invalid asset path length.");
            string path = Normalize(Encoding.UTF8.GetString(reader.ReadBytes(pathLength)));
            int rawLength = reader.ReadInt32();
            int compressedLength = reader.ReadInt32();
            if (rawLength < 0 || compressedLength < 0 || rawLength > 512 * 1024 * 1024 || compressedLength > 512 * 1024 * 1024)
                throw new InvalidDataException("Invalid asset length.");

            byte[] expectedHash = reader.ReadBytes(32);
            byte[] compressed = reader.ReadBytes(compressedLength);
            if (expectedHash.Length != 32 || compressed.Length != compressedLength) throw new EndOfStreamException();

            using var compressedStream = new MemoryStream(compressed, writable: false);
            using var brotli = new BrotliStream(compressedStream, CompressionMode.Decompress);
            using var raw = new MemoryStream(rawLength);
            brotli.CopyTo(raw);
            byte[] data = raw.ToArray();
            if (data.Length != rawLength) throw new InvalidDataException($"Length mismatch for '{path}'.");
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(data), expectedHash))
                throw new InvalidDataException($"SHA-256 mismatch for '{path}'.");
            if (!entries.TryAdd(path, data)) throw new InvalidDataException($"Duplicate asset '{path}'.");
        }

        return new PkArchive(entries);
    }

    public static void PackDirectory(string sourceDirectory, string outputFile)
    {
        string root = Path.GetFullPath(sourceDirectory);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
        string? outputDirectory = Path.GetDirectoryName(Path.GetFullPath(outputFile));
        if (!string.IsNullOrEmpty(outputDirectory)) Directory.CreateDirectory(outputDirectory);

        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => (Full: path, Relative: Normalize(Path.GetRelativePath(root, path))))
            .OrderBy(x => x.Relative, StringComparer.Ordinal)
            .ToArray();

        using var stream = File.Create(outputFile);
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: false);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write(files.Length);

        foreach (var file in files)
        {
            byte[] pathBytes = Encoding.UTF8.GetBytes(file.Relative);
            if (pathBytes.Length is 0 or > ushort.MaxValue) throw new InvalidDataException($"Invalid asset path '{file.Relative}'.");
            byte[] raw = File.ReadAllBytes(file.Full);
            byte[] hash = SHA256.HashData(raw);
            using var compressedMemory = new MemoryStream();
            using (var brotli = new BrotliStream(compressedMemory, CompressionLevel.SmallestSize, leaveOpen: true))
                brotli.Write(raw);
            byte[] compressed = compressedMemory.ToArray();

            writer.Write((ushort)pathBytes.Length);
            writer.Write(pathBytes);
            writer.Write(raw.Length);
            writer.Write(compressed.Length);
            writer.Write(hash);
            writer.Write(compressed);
        }
    }

    private static string Normalize(string path) => path.Replace('\\', '/').TrimStart('/');
}
