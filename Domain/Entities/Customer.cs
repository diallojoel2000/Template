using Domain.Common;

namespace Domain.Entities;
public class Customer : BaseAuditableEntity
{
    public string Nin { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Gender { get; set; } = null!;
    public DateTime DateOfBirth { get; set; }
    public string PhoneNumber { get; set; } = null!;
    public string NationalityId { get; set; } = null!;
    public string IDType { get; set; } = null!;
    public string PermernentResidentialAddress { get; set; } = null!;
    public byte[] Photo { get; set; } = null!;
}
