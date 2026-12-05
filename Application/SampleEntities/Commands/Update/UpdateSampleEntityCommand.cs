using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;

namespace Application.SampleEntities.Commands;

public record UpdateSampleEntityCommand : IRequest<ResponseDto>
{
    public string Id { get; init; } = null!;
    public string Name { get; init; } = null!;
    public string Description { get; init; } = null!;
}

internal class UpdateSampleEntityRequestHandler : IRequestHandler<UpdateSampleEntityCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IEncryptionService _encryptionService;
    public UpdateSampleEntityRequestHandler(IApplicationDbContext context, IEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
    }
    public async Task<ResponseDto> Handle(UpdateSampleEntityCommand request, CancellationToken cancellationToken)
    {
        var id = _encryptionService.GetDecryptedId(request.Id);
        var entity = await _context.SampleEntities.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
                     ?? throw new NotFoundException(nameof(SampleEntity), request.Id);

        entity.Name = request.Name;
        entity.Description = request.Description;
        await _context.SaveChangesAsync(cancellationToken);
        return new ResponseDto
        {
            DisplayMessage = "Record has been updated successfully"
        };
    }
}