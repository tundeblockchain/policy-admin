using System.Buffers.Binary;
using System.Globalization;

namespace PolicyAdmin.Service.Applications;

internal static class EvidenceFile
{
    internal const int MaximumBytes = 5 * 1024 * 1024;
    private const int MaximumNameLength = 120;
    private const int PngChunkHeader = 8, PngChunkOverhead = 12, PngHeaderLength = 13;
    private const byte JpegMarker = 0xff, StartOfImage = 0xd8, EndOfImage = 0xd9, StartOfScan = 0xda;

    internal static bool Valid(string? fileName, string? mediaType, byte[]? content)
    {
        if (content is not { Length: > 0 and <= MaximumBytes } || string.IsNullOrWhiteSpace(fileName) ||
            fileName.Length > MaximumNameLength || fileName.Trim() != fileName || fileName.StartsWith('.') ||
            fileName.Any(c => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format ||
                "<>:\"/\\|?*".Contains(c)))
            return false;

        // Check the declared format and framing before storage. Never render uploaded bytes inline.
        ReadOnlySpan<byte> bytes = content;
        return (Path.GetExtension(fileName).ToLowerInvariant(), mediaType) switch
        {
            (".pdf", "application/pdf") => bytes.StartsWith("%PDF-"u8) &&
                bytes.IndexOf("startxref"u8) > 0 && bytes.TrimEnd(" \r\n\t"u8).EndsWith("%%EOF"u8),
            (".png", "image/png") => IsPng(bytes),
            (".jpg" or ".jpeg", "image/jpeg") => bytes is [JpegMarker, StartOfImage, JpegMarker, ..,
                JpegMarker, EndOfImage] && bytes.IndexOf([JpegMarker, StartOfScan]) >= 0,
            _ => false
        };
    }

    private static bool IsPng(ReadOnlySpan<byte> bytes)
    {
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (!bytes.StartsWith(signature))
            return false;

        var remaining = bytes[signature.Length..];
        var first = true;
        var hasImage = false;
        while (remaining.Length >= PngChunkOverhead)
        {
            var size = BinaryPrimitives.ReadInt32BigEndian(remaining);
            if (size < 0 || size > remaining.Length - PngChunkOverhead)
                return false;
            var type = remaining[sizeof(int)..PngChunkHeader];
            if (first && (!type.SequenceEqual("IHDR"u8) || size != PngHeaderLength))
                return false;

            first = false;
            remaining = remaining[(size + PngChunkOverhead)..];
            if (type.SequenceEqual("IEND"u8))
                return hasImage && size == 0 && remaining.IsEmpty;
            hasImage |= type.SequenceEqual("IDAT"u8) && size > 0;
        }
        return false;
    }
}
