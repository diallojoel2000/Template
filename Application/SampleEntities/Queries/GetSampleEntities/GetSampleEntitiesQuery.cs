using Application.Common.Interfaces;

namespace Application.SampleEntities.Queries;
public record GetSampleEntitiesQuery : IRequest<List<SampleEntityDto>>;
internal class GetSampleEntitiesQueryHandler : IRequestHandler<GetSampleEntitiesQuery, List<SampleEntityDto>>
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    public GetSampleEntitiesQueryHandler(IApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }
    public async Task<List<SampleEntityDto>> Handle(GetSampleEntitiesQuery request, CancellationToken cancellationToken)
    {
        return await _context.SampleEntities.ProjectTo<SampleEntityDto>(_mapper.ConfigurationProvider).ToListAsync(cancellationToken);
    }
}
