using McpSonarQube.Configuration;
using McpSonarQube.Services;
using McpSonarQube.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

// Parse command line arguments
var cliOptions = ParseCommandLineArgs(args);

// Show help if requested
if (cliOptions.ShowHelp)
{
    ShowHelp();
    return;
}

var builder = Host.CreateApplicationBuilder(args);

// Configure logging to stderr (required for MCP stdio transport)
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

// Configure SonarQube options from command line args (priority) or environment variables (fallback)
builder.Services.Configure<SonarQubeOptions>(options =>
{
    options.BaseUrl = cliOptions.Url ?? Environment.GetEnvironmentVariable("SONARQUBE_URL") ?? string.Empty;
    options.Token = cliOptions.Token ?? Environment.GetEnvironmentVariable("SONARQUBE_TOKEN") ?? string.Empty;
    options.DefaultProjectKey = cliOptions.ProjectKey ?? Environment.GetEnvironmentVariable("SONARQUBE_PROJECT_KEY");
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
    BaseUrl = cliOptions.Url ?? Environment.GetEnvironmentVariable("SONARQUBE_URL") ?? string.Empty,
    Token = cliOptions.Token ?? Environment.GetEnvironmentVariable("SONARQUBE_TOKEN") ?? string.Empty
};

try
{
    sonarOptions.Validate();
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Configuration Error: {ex.Message}");
    Console.Error.WriteLine();
    ShowHelp();
    Environment.Exit(1);
}

await app.RunAsync();

// Command line argument parsing
static CommandLineOptions ParseCommandLineArgs(string[] args)
{
    var options = new CommandLineOptions();

    for (int i = 0; i < args.Length; i++)
    {
        var arg = args[i];

        if (arg is "-h" or "--help")
        {
            options.ShowHelp = true;
            return options;
        }

        if (arg is "-u" or "--url")
        {
            if (i + 1 < args.Length)
                options.Url = args[++i];
        }
        else if (arg.StartsWith("--url="))
        {
            options.Url = arg["--url=".Length..];
        }
        else if (arg is "-t" or "--token")
        {
            if (i + 1 < args.Length)
                options.Token = args[++i];
        }
        else if (arg.StartsWith("--token="))
        {
            options.Token = arg["--token=".Length..];
        }
        else if (arg is "-p" or "--project")
        {
            if (i + 1 < args.Length)
                options.ProjectKey = args[++i];
        }
        else if (arg.StartsWith("--project="))
        {
            options.ProjectKey = arg["--project=".Length..];
        }
    }

    return options;
}

static void ShowHelp()
{
    Console.Error.WriteLine("mcp-sonarqube - MCP Server for SonarQube");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Usage: mcp-sonarqube [options]");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Options:");
    Console.Error.WriteLine("  -u, --url <url>        SonarQube server URL");
    Console.Error.WriteLine("  -t, --token <token>    SonarQube authentication token");
    Console.Error.WriteLine("  -p, --project <key>    Default project key (optional)");
    Console.Error.WriteLine("  -h, --help             Show this help message");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Environment variables (used as fallback):");
    Console.Error.WriteLine("  SONARQUBE_URL          SonarQube server URL");
    Console.Error.WriteLine("  SONARQUBE_TOKEN        SonarQube authentication token");
    Console.Error.WriteLine("  SONARQUBE_PROJECT_KEY  Default project key");
    Console.Error.WriteLine();
    Console.Error.WriteLine("Examples:");
    Console.Error.WriteLine("  mcp-sonarqube --url https://sonar.example.com --token squ_xxx");
    Console.Error.WriteLine("  mcp-sonarqube -u https://sonar.example.com -t squ_xxx -p my-project");
}

record CommandLineOptions
{
    public string? Url { get; set; }
    public string? Token { get; set; }
    public string? ProjectKey { get; set; }
    public bool ShowHelp { get; set; }
}
