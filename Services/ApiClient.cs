using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using StockManagement.Desktop.Models;

namespace StockManagement.Desktop.Services;

public class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;

    public ApiClient()
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(SessionManager.BaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    private void ApplyAuth()
    {
        if (!string.IsNullOrWhiteSpace(SessionManager.AccessToken))
        {
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", SessionManager.AccessToken);
        }
        else
        {
            _http.DefaultRequestHeaders.Authorization = null;
        }
    }

    public async Task<AuthResponse> LoginAsync(string usernameOrEmail, string password)
    {
        var response = await _http.PostAsJsonAsync("api/v1/auth/login", new LoginRequest
        {
            UsernameOrEmail = usernameOrEmail,
            Password = password
        });

        var result = await ReadResponseAsync<AuthResponse>(response);
        if (result is null) throw new Exception("Login failed: empty response.");
        SessionManager.SetAuth(result);
        return result;
    }

    public async Task<T?> GetAsync<T>(string relativeUrl)
    {
        ApplyAuth();
        var response = await _http.GetAsync(relativeUrl);
        return await ReadResponseAsync<T>(response);
    }

    public async Task<T?> PostAsync<T>(string relativeUrl, object body)
    {
        ApplyAuth();
        var response = await _http.PostAsJsonAsync(relativeUrl, body);
        return await ReadResponseAsync<T>(response);
    }

    public async Task<T?> PutAsync<T>(string relativeUrl, object body)
    {
        ApplyAuth();
        var response = await _http.PutAsJsonAsync(relativeUrl, body);
        return await ReadResponseAsync<T>(response);
    }

    public async Task<bool> PatchAsync(string relativeUrl)
    {
        ApplyAuth();
        var request = new HttpRequestMessage(HttpMethod.Patch, relativeUrl);
        var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response);
        return true;
    }

    public async Task<bool> DeleteAsync(string relativeUrl)
    {
        ApplyAuth();
        var response = await _http.DeleteAsync(relativeUrl);
        await EnsureSuccessAsync(response);
        return true;
    }

    public async Task<T?> UploadFileAsync<T>(string relativeUrl, string filePath, string fieldName = "file")
    {
        ApplyAuth();
        using var form = new MultipartFormDataContent();
        await using var stream = File.OpenRead(filePath);
        var fileContent = new StreamContent(stream);
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        });
        form.Add(fileContent, fieldName, Path.GetFileName(filePath));
        var response = await _http.PostAsync(relativeUrl, form);
        return await ReadResponseAsync<T>(response);
    }

    private static async Task<T?> ReadResponseAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            try
            {
                var err = JsonSerializer.Deserialize<ApiResponse<object>>(content, JsonOptions);
                throw new Exception(!string.IsNullOrWhiteSpace(err?.Message)
                    ? err.Message
                    : $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}");
            }
            catch (JsonException)
            {
                throw new Exception($"HTTP {(int)response.StatusCode}: {content}");
            }
        }

        var apiResponse = JsonSerializer.Deserialize<ApiResponse<T>>(content, JsonOptions);
        if (apiResponse is not null && !apiResponse.Success)
        {
            throw new Exception(apiResponse.Message);
        }

        return apiResponse is not null ? apiResponse.Data : default;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            try
            {
                var err = JsonSerializer.Deserialize<ApiResponse<object>>(content, JsonOptions);
                throw new Exception(!string.IsNullOrWhiteSpace(err?.Message)
                    ? err.Message
                    : $"HTTP {(int)response.StatusCode}");
            }
            catch (JsonException)
            {
                throw new Exception($"HTTP {(int)response.StatusCode}: {content}");
            }
        }
    }
}
