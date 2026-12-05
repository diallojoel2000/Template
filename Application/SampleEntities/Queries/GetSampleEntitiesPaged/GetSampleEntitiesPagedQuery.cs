using Application.Common.Interfaces;
using Application.Common.Mappings;
using Application.Common.Models;

namespace Application.SampleEntities.Queries;

public record GetSampleEntitiesPagedQuery : IRequest<PaginatedList<SampleEntityDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
internal class GetSampleEntitiesPagedQueryHandler : IRequestHandler<GetSampleEntitiesPagedQuery, PaginatedList<SampleEntityDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    public GetSampleEntitiesPagedQueryHandler(IApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }
    public async Task<PaginatedList<SampleEntityDto>> Handle(GetSampleEntitiesPagedQuery request, CancellationToken cancellationToken)
    {
        return await _context.SampleEntities.ProjectTo<SampleEntityDto>(_mapper.Config).PaginatedListAsync(request.PageNumber, request.PageSize, cancellationToken);
    }
}
