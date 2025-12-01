using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

// Log su stderr (come suggerito dalla doc MCP)
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

// Registriamo MCP server + trasporto stdio + tool definiti in questo assembly
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

var host = builder.Build();

Console.Error.WriteLine("MCP Weather Server avviato. In attesa di un client MCP...");

await host.RunAsync();


// ==== DEFINIZIONE TOOL ====

[McpServerToolType]
public static class WeatherTools
{
    [McpServerTool, Description("Get current weather for a location using wttr.in")]
    public static async Task<string> GetWeatherAsync(
        [Description("City or location name, e.g. 'Rome' or 'Venice, IT'")]
        string location)
    {
        using var http = new HttpClient();

        var url = $"https://wttr.in/{Uri.EscapeDataString(location)}?format=j1";
        var json = await http.GetStringAsync(url);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // current_condition[0]
        var current = root
            .GetProperty("current_condition")[0];

        string tempC = current.GetProperty("temp_C").GetString() ?? "?";
        string feelsC = current.GetProperty("FeelsLikeC").GetString() ?? "?";
        string desc = current.GetProperty("weatherDesc")[0].GetProperty("value").GetString() ?? "?";
        string humidity = current.GetProperty("humidity").GetString() ?? "?";
        string windKmph = current.GetProperty("windspeedKmph").GetString() ?? "?";

        return $"A {location} ci sono {tempC}°C (percepiti {feelsC}°C), {desc}, umidità {humidity}%, vento {windKmph} km/h.";
    }
}
