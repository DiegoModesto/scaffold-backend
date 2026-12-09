using System.Text.Json;
using SharedKernel;
using SharedKernel.Json;
using Shouldly;

namespace Domain.UnitTests.SharedKernel;

public class StronglyTypedIdJsonConverterTests
{
    private static JsonSerializerOptions Options() =>
        new() { Converters = { new StronglyTypedIdJsonConverterFactory() } };

    [Fact]
    public void Serialize_Should_WriteBareGuid_NotAnObject()
    {
        var id = TenantId.From(Guid.Parse("11111111-1111-1111-1111-111111111111"));

        string json = JsonSerializer.Serialize(id, Options());

        json.ShouldBe("\"11111111-1111-1111-1111-111111111111\"");
    }

    [Fact]
    public void Deserialize_Should_ReadBareGuid()
    {
        const string json = "\"22222222-2222-2222-2222-222222222222\"";

        var id = JsonSerializer.Deserialize<TenantId>(json, Options());

        id.Value.ShouldBe(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    }

    [Fact]
    public void RoundTrip_Should_PreserveNullableValue()
    {
        TenantId? original = TenantId.New();

        string json = JsonSerializer.Serialize(original, Options());
        var restored = JsonSerializer.Deserialize<TenantId?>(json, Options());

        restored.ShouldBe(original);
    }

    [Fact]
    public void TryParse_Should_SupportRouteBinding()
    {
        TenantId.TryParse("33333333-3333-3333-3333-333333333333", null, out TenantId id).ShouldBeTrue();
        id.Value.ShouldBe(Guid.Parse("33333333-3333-3333-3333-333333333333"));

        TenantId.TryParse("not-a-guid", null, out _).ShouldBeFalse();
    }
}
