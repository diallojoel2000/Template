namespace Application.Common.Models.Nin;
public record SendOtpApiResponse
{
    public bool Status { get; init; }
    public string? Message { get; init; }
}
