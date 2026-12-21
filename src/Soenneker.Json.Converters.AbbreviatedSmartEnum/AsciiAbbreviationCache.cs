using System.Threading;

namespace Soenneker.Json.Converters.AbbreviatedSmartEnum;

// Share decoded characters across enum types without retaining enum instances.
internal static class AsciiAbbreviationCache
{
    private static readonly string?[] _codes = new string?[128];

    internal static string Get(byte code)
    {
        string? text = Volatile.Read(ref _codes[code]);
        if (text is not null)
            return text;

        text = ((char)code).ToString();
        Volatile.Write(ref _codes[code], text);
        return text;
    }
}
