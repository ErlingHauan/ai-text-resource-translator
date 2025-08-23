using System.Text;
using System.Text.Json;

namespace ClaudeApi;

public class ClaudeApiClient
{
    private readonly HttpClient client;

    public ClaudeApiClient(string apiKey)
    {
        client = new HttpClient();
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
    }

    public async Task<JsonDocument> TranslateTextResource(JsonDocument textResource, string fromLanguage, string toLanguage)
    {
        string prompt = $"Translate this text from {fromLanguage} to {toLanguage}. Return the object only, with the exact same structure and order";
        string serializedTextResource = JsonSerializer.Serialize(textResource, (JsonSerializerOptions?)null);
        string combinedString = $"{prompt}\n\n{serializedTextResource}";
        
        var requestObject = createRequestObject(combinedString);
        string requestJson = JsonSerializer.Serialize(requestObject);
        StringContent httpContent = new(requestJson, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await client.PostAsync("https://api.anthropic.com/v1/messages", httpContent);
        string responseString = await response.Content.ReadAsStringAsync();

        JsonDocument responseJson = JsonDocument.Parse(responseString);
        string contentText = responseJson.RootElement.GetProperty("content")[0].GetProperty("text").GetString() ?? "no content";
        
        JsonDocument actualContent = JsonDocument.Parse(contentText);
        return actualContent;
    }

    private object createRequestObject(string content)
    {
        return new
        {
            model = "claude-sonnet-4-20250514",
            max_tokens = 1000,
            messages = new[]
            {
                new
                {
                    role = "user",
                    content
                }
            }
        };
    }
}