using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Models;
using Application.Common.Models.Nin;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;
public class NinService: INinService
{
    private readonly NinDetail _ninDetail;
    private readonly IHttpRequestService _httpRequestService;
    public NinService(IOptions<NinDetail> ninDetail, IHttpRequestService httpRequestService)
    {
        _ninDetail = ninDetail.Value;
        _httpRequestService = httpRequestService;
    }
    public async Task SendOtp(string nin)
    {
        var request = new ApiRequest
        {
            Url = _ninDetail.OtpUrl,
            Method = HttpMethod.Post,
            Data = new 
            { 
                NIN = nin,
                Token = _ninDetail.Token,
            }
        };

        var response = await _httpRequestService.SendAsync<SendOtpApiResponse>(request);
        if (!response.Status)
        {
            throw new ValidationException($"Unable to send OTP: {response.Message}");
        }
        
    }
    public async Task<CitizenInfo> GetDetails(string nin, string validationCode)
    {
        var request = new ApiRequest
        {
            Url = _ninDetail.CitizenInfoUrl,
            Method = HttpMethod.Post,
            Data = new
            {
                NIN = nin,
                OTP = validationCode,
                Token = _ninDetail.Token,
            }
        };

        var response = await _httpRequestService.SendAsync<GetCustomerInfoApiResponse>(request);
        if (!response.Status || response.Data == null)
        {
            throw new ValidationException($"Unable to fetch customer information: {response.Message}");
        }

        return response.Data;
    }
}
