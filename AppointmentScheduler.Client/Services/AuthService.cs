
using System.Net.Http.Json;
using System.Net.Http.Headers;

namespace AppointmentScheduler.Client.Services;

public class AuthService
{
    private readonly HttpClient _httpClient;

    public string? Token { get; private set; }
    public string? Role { get; private set; }
    public string? FullName { get; private set; }

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // Register a new client
    public async Task<string?> RegisterAsync(
        string fullName,
        string email,
        string password)
    {
        var request = new
        {
            FullName = fullName,
            Email = email,
            Password = password,
            Role = "Client"
        };

        var response = await _httpClient.PostAsJsonAsync(
            "api/auth/register", request);

        if (!response.IsSuccessStatusCode)
        {
            return await response.Content.ReadAsStringAsync();
        }

        return null;
    }

    // Log in an existing user
    public async Task<bool> LoginAsync(
        string email,
        string password)
    {
        var request = new
        {
            Email = email,
            Password = password
        };

        var response = await _httpClient.PostAsJsonAsync(
            "api/auth/login", request);

        if (!response.IsSuccessStatusCode)
            return false;

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponse>();

        if (result == null || string.IsNullOrWhiteSpace(result.Token))
            return false;

        Token = result.Token;
        Role = result.Role;
        FullName = result.FullName;

        _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", Token);

        return true;
    }

    // Log out the current user
    public void Logout()
    {
        Role = null;
        FullName = null;
        Token = null;
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    private class LoginResponse
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
    }
}
