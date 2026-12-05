using Application.Common.Models;
using FluentValidation;

namespace Application.Users;

public class GetPagedUsersQueryValidator : AbstractValidator<GetPagedUsersQuery>
{
    public GetPagedUsersQueryValidator()
    {
        RuleFor(m => m.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(m => m.PageSize).InclusiveBetween(1, PaginatedList<UsersVm>.MaxPageSize);
        RuleFor(m => m.Search).MaximumLength(100);
    }
}
