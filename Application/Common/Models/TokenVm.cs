namespace Application.Common.Models;
public record TokenVm
{
    public string Token { get; init; } = null!;
    public string RefreshToken { get; init; } = null!;
}
