using Application.Common.Interfaces;
using FluentValidation;

namespace Application.Roles.Commands;

public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    private readonly IApplicationDbContext _context;
    public CreateRoleCommandValidator(IApplicationDbContext context)
    {
        _context = context;
        RuleFor(v => v.RoleName)
            .NotEmpty().WithMessage("Role name is required.")
            .MaximumLength(30).WithMessage("Role name must not exceed 30 characters.")
            .Must(BeUniqueTitle).WithMessage("Role name must be unique");
    }

    public bool BeUniqueTitle(string roleName)
    {
        return !_context.AppRoles.Any(l => l.Name == roleName);
    }
}
