using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;

namespace Application.SampleEntities.Commands;

public record DeleteSampleEntityCommand : IRequest<ResponseDto>
{
    public string Id { get; set; } = null!;
}
internal class DeleteSampleEntityCommandHandler : IRequestHandler<DeleteSampleEntityCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    private readonly IEncryptionService _encryptionService;
    public DeleteSampleEntityCommandHandler(IApplicationDbContext context, IEncryptionService encryptionService)
    {
        _context = context;
        _encryptionService = encryptionService;
    }
    public async Task<ResponseDto> Handle(DeleteSampleEntityCommand request, CancellationToken cancellationToken)
    {
        var id = _encryptionService.GetDecryptedId(request.Id);
        var entity = await _context.SampleEntities.FirstOrDefaultAsync(m => m.Id == id, cancellationToken)
                     ?? throw new NotFoundException(nameof(SampleEntity), request.Id);
        _context.SampleEntities.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return new ResponseDto
        {
            DisplayMessage = "Record has been deleted successfully"
        };
    }
}