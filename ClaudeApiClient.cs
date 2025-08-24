using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace AiTranslator;

public class ClaudeApiOptions
{
    public string ApiKey { get; set; } = "";
    public string BaseUrl { get; set; } = "https://api.anthropic.com";
    public string Version { get; set; } = "2023-06-01";
    public string Model { get; set; } = "claude-3-5-haiku-20241022";
    public int MaxTokens { get; set; } = 1000;
}

public record TextResourceElement(string Id, string Text);
public record TranslationRequest(string FromLanguage, string ToLanguage, List<TextResourceElement> Items);

public class ClaudeApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ClaudeApiOptions _options;
    private readonly ILogger<ClaudeApiClient>? _logger;

    public ClaudeApiClient(HttpClient httpClient, ClaudeApiOptions options, ILogger<ClaudeApiClient>? logger = null)
    {
        _httpClient = httpClient;
        _options = options;
        _logger = logger;
        
        ConfigureHttpClient();
    }

    public async Task<List<TextResourceElement>> TranslateItems(TranslationRequest request)
    {
        if (string.IsNullOrEmpty(request.FromLanguage) || string.IsNullOrEmpty(request.ToLanguage))
            throw new ArgumentException("Languages cannot be empty");
            
        if (request.Items.Count == 0)
            throw new ArgumentException("Items cannot be empty");

        string prompt = $"Translate this text from {request.FromLanguage} to {request.ToLanguage}. " +
                       "Return the object only, with the exact same structure and order";
        
        string serializedItems = JsonSerializer.Serialize(request.Items);
        string content = $"{prompt}\n\n{serializedItems}";
        
        var requestObject = new
        {
            model = _options.Model,
            max_tokens = _options.MaxTokens,
            messages = new[]
            {
                new { role = "user", content }
            }
        };

        try
        {
            string requestJson = JsonSerializer.Serialize(requestObject);
            var httpContent = new StringContent(requestJson, Encoding.UTF8, "application/json");

            _logger?.LogDebug("Sending request to Anthropic API");
            var response = await _httpClient.PostAsync("/v1/messages", httpContent);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger?.LogError("API request failed: {Error}", errorContent);
                throw new HttpRequestException($"API request failed: {errorContent}");
            }

            string responseString = await response.Content.ReadAsStringAsync();
            using var responseJson = JsonDocument.Parse(responseString);
            
            string contentText = responseJson.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString() ?? throw new InvalidOperationException("No content in response");

            var translatedItems = JsonSerializer.Deserialize<TextResourceElement[]>(contentText);
            return translatedItems?.ToList() ?? new List<TextResourceElement>();
        }
        catch (Exception ex) when (ex is not HttpRequestException)
        {
            _logger?.LogError(ex, "Error during translation");
            throw new InvalidOperationException("Translation failed", ex);
        }
    }

    private void ConfigureHttpClient()
    {
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", _options.Version);
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _options.ApiKey);
    }
}