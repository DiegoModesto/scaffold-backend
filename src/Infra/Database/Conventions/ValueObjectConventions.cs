using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infra.Database.Conventions;

/// <summary>
/// Registers a <c>ValueConverter</c> for every <see cref="IStronglyTypedId{TSelf,TValue}"/> and
/// <see cref="IValueObject{TValue}"/> found in the given assemblies, so entity configurations never
/// repeat <c>HasConversion</c>. A converted property keeps its column name (no snake_case
/// <c>email_value</c> surprise) and works on every provider, EF InMemory included.
/// </summary>
/// <remarks>
/// Query rule: a converted property is opaque to the LINQ translator. Compare it whole
/// (<c>u.Email == email</c>) or cast it to its primitive (<c>((string)u.Email).Contains(s)</c>);
/// never reach into <c>.Value</c> inside <c>Where</c> / <c>OrderBy</c>.
/// </remarks>
public static class ValueObjectConventions
{
    public static ModelConfigurationBuilder MapValueObjects(
        this ModelConfigurationBuilder builder,
        params Assembly[] assemblies)
    {
        IEnumerable<Type> candidates = assemblies
            .Distinct()
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (Type type in candidates)
        {
            if (FindContract(type, typeof(IStronglyTypedId<,>)) is { } id)
            {
                Type converter = typeof(StronglyTypedIdConverter<,>)
                    .MakeGenericType(type, id.GetGenericArguments()[1]);
                builder.Properties(type).HaveConversion(converter);
            }
            else if (FindContract(type, typeof(IValueObject<>)) is { } vo)
            {
                Type converter = typeof(ValueObjectConverter<,>)
                    .MakeGenericType(type, vo.GetGenericArguments()[0]);
                builder.Properties(type).HaveConversion(converter);
            }
        }

        return builder;
    }

    private static Type? FindContract(Type type, Type openGeneric) =>
        Array.Find(
            type.GetInterfaces(),
            i => i.IsGenericType && i.GetGenericTypeDefinition() == openGeneric);
}
