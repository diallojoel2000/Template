using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;


namespace Application.Roles.Commands;
public record CreateRoleCommand:IRequest<ResponseDto>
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
        _context.AppRoles.Add(new AppRole { Name = request.RoleName});
        await _context.SaveChangesAsync(cancellationToken);

        return new ResponseDto
        {
            DisplayMessage = "Role was created successfully"
        };
    }
}