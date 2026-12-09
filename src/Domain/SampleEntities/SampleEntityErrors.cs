using SharedKernel;

namespace Domain.SampleEntities;

public static class SampleEntityErrors
{
    public static readonly Error NameRequired =
        Error.Validation("SampleEntity.NameRequired", "Name is required.");

    public static readonly Error NameTooLong =
        Error.Validation(
            "SampleEntity.NameTooLong",
            $"Name must be at most {SampleEntityName.MaxLength} characters.");

    public static Error NotFound(SampleEntityId id) =>
        Error.NotFound("SampleEntity.NotFound", $"Sample entity with id '{id}' was not found.");
}
