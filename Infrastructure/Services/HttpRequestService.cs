using System.Text;
using System.Text.Encodings.Web;
using Application.Common.Interfaces;
using Application.Common.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Infrastructure.Services;

public class HttpRequestService : IHttpRequestService
{
    public IHttpClientFactory _httpClient { get; set; }
    private readonly ILogger<HttpRequestService> _logger;
    private readonly IConfiguration _configuration;
    HtmlEncoder _htmlEncoder;

    public HttpRequestService(IHttpClientFactory httpClient, ILogger<HttpRequestService> logger, IConfiguration configuration, HtmlEncoder htmlEncoder)
    {
        _httpClient = httpClient;
        _logger = logger;
        _configuration = configuration;
        _htmlEncoder = htmlEncoder;
    }
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public async Task<T> SendAsync<T>(ApiRequest apiRequest, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(apiRequest.Url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Url must be an absolute http or https address.", nameof(apiRequest));
        }

        var client = _httpClient.CreateClient();

        using var message = new HttpRequestMessage();
        message.Headers.Add("Accept", "application/json");
        message.RequestUri = uri;

        if (apiRequest.Data != null)
        {
            message.Content = new StringContent(JsonConvert.SerializeObject(apiRequest.Data), Encoding.UTF8, "application/json");
        }
        if (!string.IsNullOrEmpty(apiRequest.AccessToken))
        {
            message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiRequest.AccessToken);
        }
        foreach (var header in apiRequest.Headers)
        {
            message.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        message.Method = apiRequest.Method;

        // Body, token and custom headers can hold secrets, so only the target is logged.
        _logger.LogInformation("Api Request: {Method} {Host}{Path}", apiRequest.Method, uri.Host, uri.AbsolutePath);
        using var response = await client.SendAsync(message, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync(cancellationToken);

            _logger.LogInformation("Api Response: {@apiResponse}", _htmlEncoder.Encode(json));
            var apiResponseDto = JsonConvert.DeserializeObject<T>(json);
            return apiResponseDto;
        }
        else
        {
            _logger.LogError("Api Error: {StatusCode} {ReasonPhrase} for {Host}{Path}", (int)response.StatusCode, response.ReasonPhrase, uri.Host, uri.AbsolutePath);
            throw new Exception(response.ReasonPhrase);
        }
    }
}
