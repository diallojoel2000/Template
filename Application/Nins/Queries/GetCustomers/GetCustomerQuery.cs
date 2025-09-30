using Application.Common.Interfaces;
using Application.Common.Mappings;
using Application.Common.Models;
using Application.Common.Services;
using Domain.Entities;

namespace Application.Nins.Queries;
public record GetCustomerQuery : IRequest<PaginatedList<CustomerVm>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? Search { get; set; }
}

internal class GetCustomerQueryHandler : IRequestHandler<GetCustomerQuery, PaginatedList<CustomerVm>>
{
    private readonly IApplicationDbContext _context;
    private readonly IMapper _mapper;
    public GetCustomerQueryHandler(IApplicationDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }
    public async Task<PaginatedList<CustomerVm>> Handle(GetCustomerQuery request, CancellationToken cancellationToken)
    {
        var search = HelperMethods.Search<Customer>(request.Search, "FirstName", "LastName", "Nin", "PhoneNumber");
        return await _context.Customers.Where(search).OrderBy(m=>m.FirstName).ProjectTo<CustomerVm>(_mapper.ConfigurationProvider).PaginatedListAsync(request.PageNumber, request.PageSize);
    }
    
}