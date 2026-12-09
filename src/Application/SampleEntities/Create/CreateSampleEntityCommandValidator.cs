using Domain.SampleEntities;
using FluentValidation;

namespace Application.SampleEntities.Create;

internal sealed class CreateSampleEntityCommandValidator : AbstractValidator<CreateSampleEntityCommand>
{
    public CreateSampleEntityCommandValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty()
            .MaximumLength(SampleEntityName.MaxLength);

        RuleFor(c => c.Description)
            .MaximumLength(SampleEntity.DescriptionMaxLength);
    }
}
