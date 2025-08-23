using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;
using AiTranslator;

Console.OutputEncoding = Encoding.UTF8;

var app = new TranslationApplication();
await app.RunAsync(args);

public class TranslationApplication
{
    public async Task RunAsync(string[] args)
    {
        try
        {
            var configuration = BuildConfiguration();
            var logger = CreateLogger();
            
            await RunTranslationAsync(configuration, logger);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Environment.Exit(1);
        }
    }
    
    private static IConfiguration BuildConfiguration()
    {
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddUserSecrets<TranslationApplication>()
            .Build();
    }
    
    private static ILogger<ClaudeApiClient> CreateLogger()
    {
        using var loggerFactory = LoggerFactory.Create(builder =>
            builder
                .AddConsole()
                .SetMinimumLevel(LogLevel.Information));
        
        return loggerFactory.CreateLogger<ClaudeApiClient>();
    }
    
    private static async Task RunTranslationAsync(IConfiguration configuration, ILogger<ClaudeApiClient> logger)
    {
        var options = new ClaudeApiOptions();
        configuration.GetSection("AnthropicApi").Bind(options);
        
        if (string.IsNullOrEmpty(options.ApiKey))
        {
            throw new InvalidOperationException("API Key is required.");
        }
        
        using var httpClient = new HttpClient();
        var client = new ClaudeApiClient(httpClient, options, logger);
        
        var itemsToTranslate = new List<TextResourceElement>
        {
            new("1", "Hello, world!"),
            new("2", "How are you today?"),
            new("3", "This is a test translation.")
        };
        
        var request = new TranslationRequest("en", "no", itemsToTranslate);
        
        Console.WriteLine("Starting translation...");
        
        var translatedItems = await client.TranslateItems(request);
        
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        
        var result = JsonSerializer.Serialize(translatedItems, jsonOptions);
        Console.WriteLine("\nTranslation result:");
        Console.WriteLine(result);
        Console.WriteLine("\nTranslation completed successfully!");
    }
}