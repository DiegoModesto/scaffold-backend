using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedKernel;

namespace Infra.Database.Conventions;

public sealed class StronglyTypedIdConverter<TId, TValue>()
    : ValueConverter<TId, TValue>(id => id.Value, value => Create(value))
    where TId : struct, IStronglyTypedId<TId, TValue>
    where TValue : struct
{
    // Static abstract members cannot appear inside an expression tree, so the converter calls
    // through a plain static method.
    private static TId Create(TValue value) => TId.From(value);
}
