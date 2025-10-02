using Application.Common.Interfaces;
using FluentValidation;


namespace Application.SampleEntities.Commands;
public class UpdateSampleEntityCommandValidator :AbstractValidator<UpdateSampleEntityCommand>
{
    public UpdateSampleEntityCommandValidator(IEncryptionService encryptionService)
    {
        RuleFor(m => m.Id).NotEmpty().Must(encryptionService.IsValidId);
        RuleFor(m => m.Name).NotEmpty();
        RuleFor(m => m.Description).NotEmpty();
    }
}
