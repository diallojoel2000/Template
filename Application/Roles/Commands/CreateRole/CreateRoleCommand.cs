using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;


namespace Application.Roles.Commands;

public record CreateRoleCommand : IRequest<ResponseDto>
{
    public string RoleName { get; set; } = null!;
}
internal class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    public CreateRoleCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<ResponseDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        _context.AppRoles.Add(new AppRole { Name = request.RoleName });
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (!cancellationToken.IsCancellationRequested)
        {
            // The unique index rejects a duplicate created between validation and save.
            return new ResponseDto
            {
                IsSuccess = false,
                DisplayMessage = "Role name must be unique",
                ErrorMessage = new List<string> { "Role name must be unique" }
            };
        }

        return new ResponseDto
        {
            DisplayMessage = "Role was created successfully"
        };
    }
}