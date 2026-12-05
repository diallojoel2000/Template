using Application.Common.Models;
using FluentValidation;

namespace Application.SampleEntities.Queries;

public class GetSampleEntitiesPagedQueryValidator : AbstractValidator<GetSampleEntitiesPagedQuery>
{
    public GetSampleEntitiesPagedQueryValidator()
    {
        RuleFor(m => m.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(m => m.PageSize).InclusiveBetween(1, PaginatedList<SampleEntityDto>.MaxPageSize);
    }
}
