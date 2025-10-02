using FluentValidation;

namespace Application.SampleEntities.Commands;

public class CreateSampleEntityCommandValidator: AbstractValidator<CreateSampleEntityCommand>
{
    public CreateSampleEntityCommandValidator()
    {
        RuleFor(m => m.Name).NotEmpty();
        RuleFor(m=>m.Description).NotEmpty();
    }
    
}
