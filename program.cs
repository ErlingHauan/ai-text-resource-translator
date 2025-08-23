using System.Text;
using System.Text.Json;
using ClaudeApi;
using Microsoft.Extensions.Configuration;

Console.OutputEncoding = Encoding.UTF8;

var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
string anthropicApiKey = config["ANTHROPIC_API_KEY"] ?? throw new
     InvalidOperationException("API key not found in configuration");

var objectToTranslate = new[]
{
    new
    {
        id = "1",
        text = "First Text"
    },
    new
    {
        id = "2",
        text = "Second Text"
    }
};

var options = new JsonSerializerOptions 
{ 
    WriteIndented = true,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

var client = new ClaudeApiClient(anthropicApiKey);
var jsonDocument = JsonDocument.Parse(JsonSerializer.Serialize(objectToTranslate));
var translatedObject = await client.TranslateTextResource(jsonDocument, "en", "no");

Console.WriteLine(JsonSerializer.Serialize(translatedObject, options));