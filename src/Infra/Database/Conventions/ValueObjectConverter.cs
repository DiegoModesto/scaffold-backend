using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedKernel;

namespace Infra.Database.Conventions;

/// <summary>
/// Rehydrates a value object through its private single-argument constructor. Reading from the
/// database deliberately skips <c>Create</c>: the row was valid when written, and re-validating
/// on read would make existing rows unreadable the day a rule is tightened.
/// </summary>
public sealed class ValueObjectConverter<TValueObject, TValue>()
    : ValueConverter<TValueObject, TValue>(vo => vo.Value, value => Rehydrate(value))
    where TValueObject : class, IValueObject<TValue>
    where TValue : notnull
{
    private static readonly Func<TValue, TValueObject> Factory = BuildFactory();

    private static TValueObject Rehydrate(TValue value) => Factory(value);

    private static Func<TValue, TValueObject> BuildFactory()
    {
        // Deliberate accessibility bypass: the constructor is private so that application code can
        // only obtain an instance through the validating Create. Persistence is the one caller
        // allowed to skip it (see the class remarks).
#pragma warning disable S3011
        ConstructorInfo ctor = typeof(TValueObject).GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                [typeof(TValue)])
            ?? throw new InvalidOperationException(
                $"Value object '{typeof(TValueObject).Name}' needs a constructor taking a single '{typeof(TValue).Name}'.");
#pragma warning restore S3011

        ParameterExpression parameter = Expression.Parameter(typeof(TValue), "value");
        return Expression.Lambda<Func<TValue, TValueObject>>(Expression.New(ctor, parameter), parameter).Compile();
    }
}
