using Application.Common.Interfaces;
using Application.Common.Mappings;
using Domain.Entities;


namespace Application.Nins.Queries;
public class CustomerVm:IMapFrom<Customer>
{
    public string Id { get; set; } = null!;
    public string Nin { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Gender { get; set; } = null!;
    public string DateOfBirth { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string NationalityId { get; set; } = null!;
    public string IDType { get; set; } = null!;
    public string PermernentResidentialAddress { get; set; } = null!;
    public string Photo { get; set; } = null!;

    public void Mapping(Profile profile, IEncryptionService encryptionService)
    {
        profile.CreateMap<Customer, CustomerVm>()
            .ForMember(m => m.Id, opt => opt.MapFrom(s => encryptionService.EncryptAes(s.Id.ToString())))
               .ForMember(m => m.DateOfBirth, opt => opt.MapFrom(s => s.DateOfBirth.ToString("dd-MMM-yyyy")))
               .ForMember(m => m.Photo, opt => opt.MapFrom(s => Convert.ToBase64String(s.Photo)));

    }
}
