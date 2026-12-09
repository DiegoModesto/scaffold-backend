using System.Text.Json;
using System.Text.Json.Serialization;

namespace SharedKernel.Json;

/// <summary>
/// Serializes any <see cref="IStronglyTypedId{TSelf,TValue}"/> as its bare underlying value, so a
/// typed id never leaks its wrapper shape (<c>{"value":"..."}</c>) into an HTTP contract.
/// </summary>
public sealed class StronglyTypedIdJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsValueType && FindContract(typeToConvert) is not null;

    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type contract = FindContract(typeToConvert)
            ?? throw new InvalidOperationException($"'{typeToConvert}' is not a strongly-typed id.");

        Type converterType = typeof(StronglyTypedIdJsonConverter<,>)
            .MakeGenericType(typeToConvert, contract.GetGenericArguments()[1]);

        return (JsonConverter?)Activator.CreateInstance(converterType);
    }

    private static Type? FindContract(Type type) =>
        Array.Find(
            type.GetInterfaces(),
            i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IStronglyTypedId<,>));
}

internal sealed class StronglyTypedIdJsonConverter<TId, TValue> : JsonConverter<TId>
    where TId : struct, IStronglyTypedId<TId, TValue>
    where TValue : struct
{
    public override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        TId.From(JsonSerializer.Deserialize<TValue>(ref reader, options));

    public override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.Value, options);
}
