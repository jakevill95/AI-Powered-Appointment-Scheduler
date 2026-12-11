
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AppointmentScheduler.API.Services;

public class GroqService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public GroqService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<string> GenerateResponseAsync(string prompt)
    {
        var apiKey = _configuration["Groq:ApiKey"];

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Groq API key is not configured.");
        }

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", apiKey);

        var request = new
        {
            model = "openai/gpt-oss-20b",
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "You are a helpful AI assistant for a clinic appointment scheduling system. Generate accurate, professional, and concise responses based only on the information provided."
                },
                new
                {
                    role = "user",
                    content = prompt
                }
            },
            temperature = 0.5,
            max_completion_tokens = 500
        };

        var response = await _httpClient.PostAsJsonAsync(
            "https://api.groq.com/openai/v1/chat/completions",
            request);

        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Groq API error ({(int)response.StatusCode}): {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);

        return document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? "No AI response was generated.";
    }
    public async Task<string> GenerateConfirmationEmailAsync(
    string clientName,
    string providerName,
    string appointmentType,
    DateTime appointmentDate,
    string startTime,
    string endTime)
{
    var prompt = $"""
        Draft a professional appointment confirmation email.

        Client name: {clientName}
        Provider: {providerName}
        Appointment type: {appointmentType}
        Appointment date: {appointmentDate:MMMM dd, yyyy}
        Start time: {startTime}
        End time: {endTime}

        Include:
        - A suitable email subject.
        - A polite greeting using the client's name.
        - The appointment details.
        - A short confirmation message.
        - A polite closing.

        Do not invent phone numbers, email addresses,
        clinic addresses, or contact information.
        Only include contact details if they are explicitly provided.
        Do not invent the clinic's name.
        Keep the email professional, friendly, and concise.
        Do not claim that the email has already been sent.
        """
        ;

    return await GenerateResponseAsync(prompt);
}
}
