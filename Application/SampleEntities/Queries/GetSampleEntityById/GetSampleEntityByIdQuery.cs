using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Domain.Entities;

namespace Application.SampleEntities.Queries;

public record GetSampleEntityByIdQuery : IRequest<SampleEntityDto>
{
    public string Id { get; init; } = null!;
}
internal class GetSampleEntityByIdQueryHandler : IRequestHandler<GetSampleEntityByIdQuery, SampleEntityDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IEncryptionService _encryptionService;
    private readonly IMapper _mapper;
    public GetSampleEntityByIdQueryHandler(IApplicationDbContext context, IEncryptionService encryptionService, IMapper mapper)
    {
        _context = context;
        _encryptionService = encryptionService;
        _mapper = mapper;
    }
    public async Task<SampleEntityDto> Handle(GetSampleEntityByIdQuery request, CancellationToken cancellationToken)
    {
        var id = _encryptionService.GetDecryptedId(request.Id);
        var entity = await _context.SampleEntities.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
                     ?? throw new NotFoundException(nameof(SampleEntity), request.Id);
        return _mapper.Map<SampleEntityDto>(entity);
    }
}

