using FluentValidation;

namespace Application.Nins.Queries.SyncDetails;
public class SyncDetailQueryValidator : AbstractValidator<SyncDetailQuery>
{
    public SyncDetailQueryValidator()
    {
        RuleFor(x => x.Nin).NotEmpty();
        RuleFor(x => x.ValidationCode).NotEmpty();
        RuleFor(x => x.AccountNumber).NotEmpty().Length(10);
    }
}

