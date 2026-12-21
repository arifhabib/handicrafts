using System.Buffers.Binary;

namespace Market.Application.Common;

/// <summary>
/// Reads the width of a JPEG, PNG or WEBP image from its header, without an image library.
/// Used to reject customer images that are too small for a good print or engraving.
/// </summary>
public static class ImageDimensions
{
    /// <summary>Width in pixels, or null when the header cannot be read.</summary>
    public static int? GetWidth(ReadOnlySpan<byte> content)
    {
        return ImageFileSignature.DetectContentType(content) switch
        {
            ImageFileSignature.PngContentType => GetPngWidth(content),
            ImageFileSignature.JpegContentType => GetJpegWidth(content),
            ImageFileSignature.WebpContentType => GetWebpWidth(content),
            _ => null
        };
    }

    // PNG: 8-byte signature, then the IHDR chunk; the width is a big-endian int at offset 16.
    private static int? GetPngWidth(ReadOnlySpan<byte> content)
    {
        if (content.Length < 24)
            return null;

        return BinaryPrimitives.ReadInt32BigEndian(content.Slice(16, 4));
    }

    // JPEG: a list of segments "FF marker length data"; the SOF (start of frame) segment
    // holds precision (1 byte), height (2) and width (2).
    private static int? GetJpegWidth(ReadOnlySpan<byte> content)
    {
        var i = 2; // after FF D8 (start of image)
        while (i + 8 < content.Length)
        {
            if (content[i] != 0xFF)
                return null;

            var marker = content[i + 1];
            if (marker == 0xFF)
            {
                i++; // fill byte
                continue;
            }

            // SOF0..SOF15, except DHT (C4), JPG (C8) and DAC (CC), which share the range
            if (marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC))
                return BinaryPrimitives.ReadUInt16BigEndian(content.Slice(i + 7, 2));

            var length = BinaryPrimitives.ReadUInt16BigEndian(content.Slice(i + 2, 2));
            if (length < 2)
                return null;

            i += 2 + length;
        }

        return null;
    }

    // WEBP: "RIFF" size "WEBP", then the first chunk (VP8, VP8L or VP8X) with the size in its own format.
    private static int? GetWebpWidth(ReadOnlySpan<byte> content)
    {
        if (content.Length < 30)
            return null;

        var chunk = content.Slice(12, 4);

        // lossy: 14-bit width after the 9D 01 2A start code
        if (chunk.SequenceEqual("VP8 "u8))
            return BinaryPrimitives.ReadUInt16LittleEndian(content.Slice(26, 2)) & 0x3FFF;

        // lossless: (width - 1) in 14 bits after the 0x2F signature byte
        if (chunk.SequenceEqual("VP8L"u8))
            return 1 + (content[21] | ((content[22] & 0x3F) << 8));

        // extended: (width - 1) in 24 bits
        if (chunk.SequenceEqual("VP8X"u8))
            return 1 + (content[24] | (content[25] << 8) | (content[26] << 16));

        return null;
    }
}
