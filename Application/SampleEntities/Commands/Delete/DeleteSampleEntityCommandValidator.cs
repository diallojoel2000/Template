using Application.Common.Interfaces;
using FluentValidation;

namespace Application.SampleEntities.Commands;
public class DeleteSampleEntityCommandValidator : AbstractValidator<DeleteSampleEntityCommand>
{
    public DeleteSampleEntityCommandValidator(IEncryptionService encryptionService)
    {
        RuleFor(m => m.Id).NotEmpty().Must(encryptionService.IsValidId);
    }
}
