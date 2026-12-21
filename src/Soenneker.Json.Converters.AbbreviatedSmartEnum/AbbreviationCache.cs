using System;
using System.Text.Json;
using System.Threading;

namespace Soenneker.Json.Converters.AbbreviatedSmartEnum;

// Share decoded text across enum types without retaining enum instances.
internal static class AbbreviationCache
{
    private static readonly string?[] _codes = new string?[256];

    internal static string? GetDecoded(ref Utf8JsonReader reader)
    {
        // Two ASCII letters occupy at most twelve bytes when escaped.
        long length = reader.HasValueSequence ? reader.ValueSequence.Length : reader.ValueSpan.Length;
        if (length is not (1 or 2 or 6 or 7 or 12))
            return null;

        Span<byte> bytes = stackalloc byte[12];
        int written = reader.CopyString(bytes);
        return GetCode(bytes[..written]) ?? System.Text.Encoding.UTF8.GetString(bytes[..written]);
    }

    internal static string? GetCode(ReadOnlySpan<byte> bytes)
    {
        if (bytes is [byte code] && code < 128)
            return Get(code);

        if (bytes is [byte first, byte second] && char.IsAsciiLetter((char)first) && char.IsAsciiLetter((char)second))
            return GetPair(first, second);

        // Only C2 and C3 can start a two-byte UTF-8 character in Latin-1.
        if (bytes is [0xC2 or 0xC3, byte tail] && (tail & 0xC0) == 0x80)
            return Get((byte)(((bytes[0] & 3) << 6) | (tail & 0x3F)));

        return null;
    }

    internal static string Get(byte code)
    {
        string? text = Volatile.Read(ref _codes[code]);
        if (text is not null)
            return text;

        text = ((char)code).ToString();
        Volatile.Write(ref _codes[code], text);
        return text;
    }

    // Preserve case for exact lookups. Allocate only the rows used by two-letter codes.
    private const int _width = 'z' - 'A' + 1;
    private static readonly string?[]?[] _pairs = new string?[_width][];

    private static string GetPair(byte first, byte second)
    {
        string?[] row = LazyInitializer.EnsureInitialized(ref _pairs[first - 'A'], static () => new string?[_width]);
        int index = second - 'A';
        string? text = Volatile.Read(ref row[index]);
        if (text is not null)
            return text;

        text = new string(stackalloc char[] { (char)first, (char)second });
        Volatile.Write(ref row[index], text);
        return text;
    }
}
