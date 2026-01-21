using McpSonarQube.Configuration;
using McpSonarQube.Services;
using McpSonarQube.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

// Configure logging to stderr (required for MCP stdio transport)
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

// Configure SonarQube options from environment variables
builder.Services.Configure<SonarQubeOptions>(options =>
{
    options.BaseUrl = Environment.GetEnvironmentVariable("SONARQUBE_URL") ?? string.Empty;
    options.Token = Environment.GetEnvironmentVariable("SONARQUBE_TOKEN") ?? string.Empty;
    options.DefaultProjectKey = Environment.GetEnvironmentVariable("SONARQUBE_PROJECT_KEY");
});

// Register SonarQube HTTP client
builder.Services.AddHttpClient<SonarQubeClient>();

// Register the tools class for dependency injection
builder.Services.AddSingleton<SonarQubeTools>();

// Configure MCP server with stdio transport
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<SonarQubeTools>();

var app = builder.Build();

// Validate configuration at startup
var sonarOptions = new SonarQubeOptions
{
    BaseUrl = Environment.GetEnvironmentVariable("SONARQUBE_URL") ?? string.Empty,
    Token = Environment.GetEnvironmentVariable("SONARQUBE_TOKEN") ?? string.Empty
};

try
{
    sonarOptions.Validate();
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Configuration Error: {ex.Message}");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Required environment variables:");
    Console.Error.WriteLine("  SONARQUBE_URL    - The base URL of your SonarQube server");
    Console.Error.WriteLine("  SONARQUBE_TOKEN  - Your SonarQube authentication token");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Optional environment variables:");
    Console.Error.WriteLine("  SONARQUBE_PROJECT_KEY - Default project key to use");
    Environment.Exit(1);
}

await app.RunAsync();
