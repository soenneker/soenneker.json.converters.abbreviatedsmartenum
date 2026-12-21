using System.Text.Json;
using System.Threading.Tasks;
using Soenneker.SmartEnum.Abbreviated;
using Soenneker.Tests.HostedUnit;
using System.Threading;

namespace Soenneker.Json.Converters.AbbreviatedSmartEnum.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class AbbreviatedSmartEnumConverterTests : HostedUnitTest
{
    public AbbreviatedSmartEnumConverterTests(Host host) : base(host)
    {
    }

    [Test]
    public void Segmented_codes_decode_at_each_boundary()
    {
        var converter = new SmartEnumAbbreviationConverter<Status>();
        foreach (string json in new[] { "\"AL\"", "\"\\u0041L\"", "\"\\u0041\\u004c\"" })
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            for (int split = 1; split < bytes.Length; split++)
            {
                var start = new CodeSegment(System.MemoryExtensions.AsMemory(bytes, 0, split));
                var end = start.Append(System.MemoryExtensions.AsMemory(bytes, split));
                var sequence = new System.Buffers.ReadOnlySequence<byte>(start, 0, end, end.Memory.Length);
                var reader = new Utf8JsonReader(sequence);
                if (!reader.Read() || converter.Read(ref reader, typeof(Status), JsonSerializerOptions.Default) != Status.Upper)
                    throw new System.InvalidOperationException();
            }
        }
    }

    [Test]
    public void Two_letter_codes_preserve_case_and_escapes()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new SmartEnumAbbreviationConverter<Status>());
        var result = JsonSerializer.Deserialize<Status[]>("[\"AL\",\"al\",\"\\u0041L\",\"a\\u006c\",\"AL\"]", options);
        if (result is not { Length: 5 } || result[0] != Status.Upper || result[1] != Status.Lower ||
            result[2] != Status.Upper || result[3] != Status.Lower || result[4] != Status.Upper)
            throw new System.InvalidOperationException();
    }

    [Test]
    public void Latin1_codes_resolve_in_raw_and_escaped_json()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new SmartEnumAbbreviationConverter<Status>());
        var result = JsonSerializer.Deserialize<Status[]>("[\"\u00a3\",\"\\u00a3\",\"\u00c9\",\"\\u00c9\"]", options);
        if (result is not { Length: 4 } || result[0] != Status.Pound || result[1] != Status.Pound ||
            result[2] != Status.Accent || result[3] != Status.Accent)
            throw new System.InvalidOperationException();
    }

    [Test]
    public async ValueTask Serializes_and_resolves_abbreviation(CancellationToken cancellationToken)
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new SmartEnumAbbreviationConverter<Status>());

        string json = JsonSerializer.Serialize(Status.Active, options);
        Status? result = JsonSerializer.Deserialize<Status>(json, options);

        await Assert.That(json).IsEqualTo("\"A\"");
        await Assert.That(result).IsSameReferenceAs(Status.Active);
    }

    private sealed class Status : AbbreviatedSmartEnum<Status>
    {
        public static readonly Status Active = new("Active", 1, "A");
        public static readonly Status Disabled = new("Disabled", 2, "D");

        public static readonly Status Upper = new("Upper", 3, "AL");
        public static readonly Status Lower = new("Lower", 4, "al");

        public static readonly Status Pound = new("Pound", 5, "\u00a3");
        public static readonly Status Accent = new("Accent", 6, "\u00c9");

        private Status(string name, int value, string abbreviation) : base(name, value, abbreviation)
        {
        }
    }

    [Test]
    public void Alternating_and_escaped_codes_resolve_independently()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new SmartEnumAbbreviationConverter<Status>());
        var result = JsonSerializer.Deserialize<Status[]>("[\"A\",\"D\",\"\\u0041\",\"D\"]", options);
        if (result is not { Length: 4 } || result[0] != Status.Active || result[1] != Status.Disabled ||
            result[2] != Status.Active || result[3] != Status.Disabled)
            throw new System.InvalidOperationException();
    }
}
