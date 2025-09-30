using Application.Common.Models.Nin;

namespace Application.Common.Interfaces;
public interface INinService
{
    Task SendOtp(string nin);
    Task<CitizenInfo> GetDetails(string nin, string validationCode);
}
