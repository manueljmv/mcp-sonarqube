# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build and Run

```bash
# Build the project
dotnet build

# Run the MCP server with command line arguments
dotnet run -- --url https://sonarqube.example.com --token your-token

# Or with short flags
dotnet run -- -u https://sonarqube.example.com -t your-token -p my-project

# Or using environment variables (fallback)
SONARQUBE_URL=https://sonarqube.example.com SONARQUBE_TOKEN=your-token dotnet run

# Show help
dotnet run -- --help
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

## Configuration

Configuration can be provided via command line arguments (priority) or environment variables (fallback).

### Command Line Arguments

| Argument | Short | Description |
|----------|-------|-------------|
| `--url <url>` | `-u` | Base URL of the SonarQube server |
| `--token <token>` | `-t` | Authentication token (Bearer) |
| `--project <key>` | `-p` | Default project key for tools |
| `--help` | `-h` | Show help message |

### Environment Variables

| Variable | Required | Description |
|----------|----------|-------------|
| `SONARQUBE_URL` | Yes* | Base URL of the SonarQube server |
| `SONARQUBE_TOKEN` | Yes* | Authentication token (Bearer) |
| `SONARQUBE_PROJECT_KEY` | No | Default project key for tools |

*Required if not provided via command line arguments.

## Available Tools

The MCP server exposes the following tools to AI assistants:

### Quality & Analysis
- **GetQualityGateStatus** - Check if a project passes or fails quality gate conditions. Returns status and all condition details (coverage thresholds, bug counts, etc.).
- **GetMetrics** - Retrieve code metrics including coverage, bugs, vulnerabilities, code smells, duplications, complexity, technical debt, and quality ratings.
- **GetServerStatus** - Get SonarQube server version and operational status.

### Issues & Security
- **GetIssues** - Search and filter issues (bugs, vulnerabilities, code smells) by severity, type, status, and rules. Returns detailed issue information including location, effort, and remediation details.
- **GetSecurityHotspots** - List security-sensitive code that requires manual review. Filter by review status (TO_REVIEW, REVIEWED) and vulnerability probability.

### Code Coverage
- **GetFilesCoverage** - Get coverage metrics for all files in a project. Supports sorting by coverage percentage or uncovered lines to identify files needing test attention.
- **GetLineCoverage** - View line-by-line coverage for a specific file. Shows which lines are covered, uncovered, or not coverable. Can filter to show only uncovered lines.

### Source Code
- **GetSourceCode** - Retrieve raw source code for any file in SonarQube. Supports line range filtering to fetch specific code sections.

### Project Management
- **SearchProjects** - Search and list available projects by name or key. Shows last analysis dates and project metadata.

All tools support optional `projectKey` parameter that defaults to `SONARQUBE_PROJECT_KEY` environment variable when not specified.

## Architecture

This is an MCP (Model Context Protocol) server that exposes SonarQube functionality as tools for AI assistants.

### Key Components

- **Program.cs** - Entry point. Configures the MCP server with stdio transport, registers services via DI, and validates configuration at startup.

- **SonarQubeClient** (`Services/`) - HTTP client wrapper for SonarQube Web API. Uses `IOptions<SonarQubeOptions>` for configuration and Bearer token authentication. All API methods return strongly-typed response models.

- **SonarQubeTools** (`Tools/`) - MCP tool definitions. Each public method decorated with `[McpServerTool]` becomes an available tool. Tools delegate to `SonarQubeClient` and encode responses with `Toon.DotNet` (TOON format) rather than JSON or Markdown, to reduce token usage in tool results.

- **SonarQubeModels** (`Models/`) - Record types mapping SonarQube API JSON responses. Uses `System.Text.Json` with `JsonPropertyName` attributes.

- **SonarQubeOptions** (`Configuration/`) - Options bound via `IOptions<SonarQubeOptions>`, populated in `Program.cs` from CLI args (priority) or environment variables (fallback), then validated at startup.

### Adding New Tools

1. Add the API method to `SonarQubeClient.cs`
2. Add corresponding response models to `SonarQubeModels.cs` if needed
3. Add the tool method to `SonarQubeTools.cs` with `[McpServerTool]` and `[Description]` attributes
4. Use `[Description]` on parameters to document their purpose

### MCP Integration

The server uses stdio transport (`WithStdioServerTransport()`) - all logging goes to stderr, tool responses go to stdout. Tools are registered via `WithTools<SonarQubeTools>()` which scans for `[McpServerTool]` methods.
