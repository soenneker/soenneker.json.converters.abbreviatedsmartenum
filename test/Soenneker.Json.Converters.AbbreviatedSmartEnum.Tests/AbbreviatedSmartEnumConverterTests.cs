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
    public void Default()
    {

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
