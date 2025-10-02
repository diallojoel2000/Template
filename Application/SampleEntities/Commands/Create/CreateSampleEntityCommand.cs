using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;


namespace Application.SampleEntities.Commands;

public record CreateSampleEntityCommand : IRequest<ResponseDto>
{
    public string Name { get; init; } = null!;
    public string Description { get; init; } = null!;
}
internal class CreateSampleRequestHandler : IRequestHandler<CreateSampleEntityCommand, ResponseDto>
{
    private readonly IApplicationDbContext _context;
    public CreateSampleRequestHandler(IApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<ResponseDto> Handle(CreateSampleEntityCommand request, CancellationToken cancellationToken)
    {
        var sample = new SampleEntity
        {
            Name = request.Name,
            Description = request.Description,
        };
        _context.SampleEntities.Add(sample);
        await _context.SaveChangesAsync(cancellationToken);
       
        return new ResponseDto
        {
            DisplayMessage = "Record has been added successfully"
        };
    }

}
