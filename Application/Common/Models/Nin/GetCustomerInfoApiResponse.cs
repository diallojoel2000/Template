namespace Application.Common.Models.Nin;
public record GetCustomerInfoApiResponse : SendOtpApiResponse
{
    public CitizenInfo? Data { get; init; }
}
public record CitizenInfo
{
    public string FirstName { get; init; } = null!;
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = null!;
    public string MotherName { get; init; } = null!;
    public string Gender { get; init; } = null!;
    public string DateOfBirth { get; init; } = null!;
    public string PhoneNumber { get; init; } = null!;
    public string NationalityId { get; init; } = null!;
    public string IDType { get; init; } = null!;
    public string PermernentResidentialAddress { get; init; } = null!;
    public float Height { get; init; }
    public string Nin { get; init; } = null!;
    public string PersonalIdNumber { get; init; } = null!;
    public string Photo { get; init; } = null!;

}