# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build and Run

```bash
# Build the project
dotnet build

# Run the MCP server (requires environment variables)
SONARQUBE_URL=https://sonarqube.example.com SONARQUBE_TOKEN=your-token dotnet run
```

## Publish (Standalone Deployment)

Publish profiles are available for standalone deployment on Windows and Linux (x64):

```bash
# Publish for Windows x64 (standalone)
dotnet publish -p:PublishProfile=win-x64
# Output: bin/Release/net9.0/win-x64/publish/mcp-sonarqube.exe

# Publish for Linux x64 (standalone)
dotnet publish -p:PublishProfile=linux-x64
# Output: bin/Release/net9.0/linux-x64/publish/mcp-sonarqube

# Or publish to a specific directory
dotnet publish -p:PublishProfile=win-x64 -o ./publish/windows
dotnet publish -p:PublishProfile=linux-x64 -o ./publish/linux
```

Both profiles generate self-contained single-file executables that include the .NET runtime and don't require .NET to be installed on the target system.

## Environment Variables

| Variable | Required | Description |
|----------|----------|-------------|
| `SONARQUBE_URL` | Yes | Base URL of the SonarQube server |
| `SONARQUBE_TOKEN` | Yes | Authentication token (Bearer) |
| `SONARQUBE_PROJECT_KEY` | No | Default project key for tools |

## Architecture

This is an MCP (Model Context Protocol) server that exposes SonarQube functionality as tools for AI assistants.

### Key Components

- **Program.cs** - Entry point. Configures the MCP server with stdio transport, registers services via DI, and validates configuration at startup.

- **SonarQubeClient** (`Services/`) - HTTP client wrapper for SonarQube Web API. Uses `IOptions<SonarQubeOptions>` for configuration and Bearer token authentication. All API methods return strongly-typed response models.

- **SonarQubeTools** (`Tools/`) - MCP tool definitions. Each public method decorated with `[McpServerTool]` becomes an available tool. Tools delegate to `SonarQubeClient` and format responses as Markdown.

- **SonarQubeModels** (`Models/`) - Record types mapping SonarQube API JSON responses. Uses `System.Text.Json` with `JsonPropertyName` attributes.

### Adding New Tools

1. Add the API method to `SonarQubeClient.cs`
2. Add corresponding response models to `SonarQubeModels.cs` if needed
3. Add the tool method to `SonarQubeTools.cs` with `[McpServerTool]` and `[Description]` attributes
4. Use `[Description]` on parameters to document their purpose

### MCP Integration

The server uses stdio transport (`WithStdioServerTransport()`) - all logging goes to stderr, tool responses go to stdout. Tools are registered via `WithTools<SonarQubeTools>()` which scans for `[McpServerTool]` methods.
