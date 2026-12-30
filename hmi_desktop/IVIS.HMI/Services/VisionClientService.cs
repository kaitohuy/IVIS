using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using IVIS.HMI.Models;

namespace IVIS.HMI.Services;

public sealed class VisionClientService : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public VisionClientService(string baseUrl = "http://127.0.0.1:8000")
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
    {
        try
        {
            using var resp = await _http.GetAsync($"{_baseUrl}/health", ct);
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<InspectionResponseDto?> InspectImageAsync(
        string imagePath,
        RuleParamsDto parameters,
        CancellationToken ct = default)
    {
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException("Image file not found.", imagePath);
        }

        await using var stream = File.OpenRead(imagePath);
        using var form = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        form.Add(fileContent, "file", Path.GetFileName(imagePath));
        form.Add(new StringContent(JsonSerializer.Serialize(parameters)), "params_json");
        form.Add(new StringContent("true"), "include_image");

        using var resp = await _http.PostAsync($"{_baseUrl}/inspect", form, ct);
        resp.EnsureSuccessStatusCode();

        var json = await resp.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<InspectionResponseDto>(json);
    }

    public void Dispose()
    {
        _http.Dispose();
    }
}
