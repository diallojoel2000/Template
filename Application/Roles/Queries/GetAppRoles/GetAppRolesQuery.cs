using Application.Common.Interfaces;

namespace Application.Roles.Queries.GetRoles;
public record GetAppRolesQuery : IRequest<List<AppRoleVm>>;

public class GetRolesQueryHandler : IRequestHandler<GetAppRolesQuery, List<AppRoleVm>>
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    public GetRolesQueryHandler(IApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }
    public async Task<List<AppRoleVm>> Handle(GetAppRolesQuery request, CancellationToken cancellationToken)
    {
        return await _context.AppRoles.ProjectTo<AppRoleVm>(_mapper.ConfigurationProvider).ToListAsync(cancellationToken);
    }
}