using System.ComponentModel;
using System.Text;
using System.Text.Json;
using McpSonarQube.Models;
using McpSonarQube.Services;
using ModelContextProtocol.Server;

namespace McpSonarQube.Tools;

[McpServerToolType]
public class SonarQubeTools
{
    private readonly SonarQubeClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public SonarQubeTools(SonarQubeClient client)
    {
        _client = client;
    }

    [McpServerTool]
    [Description("Get the Quality Gate status for a SonarQube project. Returns whether the project passes or fails quality checks.")]
    public async Task<string> GetQualityGateStatus(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return "Error: No project key provided and no default project configured. Set SONARQUBE_PROJECT_KEY or provide a projectKey parameter.";
        }

        try
        {
            var result = await _client.GetQualityGateStatusAsync(key);
            if (result == null)
            {
                return "Error: Could not retrieve quality gate status.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Quality Gate Status for {key}");
            sb.AppendLine();
            sb.AppendLine($"**Status:** {result.Status.Status}");
            
            if (result.Status.Conditions?.Any() == true)
            {
                sb.AppendLine();
                sb.AppendLine("### Conditions:");
                foreach (var condition in result.Status.Conditions)
                {
                    var icon = condition.Status == "OK" ? "✅" : "❌";
                    sb.AppendLine($"- {icon} **{condition.MetricKey}**: {condition.ActualValue} ({condition.Comparator} {condition.ErrorThreshold}) - {condition.Status}");
                }
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Search for issues (bugs, vulnerabilities, code smells) in a SonarQube project.")]
    public async Task<string> GetIssues(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null,
        [Description("Filter by severity: INFO, MINOR, MAJOR, CRITICAL, BLOCKER")]
        string? severity = null,
        [Description("Filter by type: BUG, VULNERABILITY, CODE_SMELL")]
        string? type = null,
        [Description("Filter by status: OPEN, CONFIRMED, REOPENED, RESOLVED, CLOSED")]
        string? status = null,
        [Description("Filter by rule keys (comma-separated, e.g., 'csharpsquid:S1234,csharpsquid:S5678')")]
        string? rules = null,
        [Description("Page number (default: 1)")]
        int page = 1,
        [Description("Number of issues per page (default: 25, max: 100)")]
        int pageSize = 25)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return "Error: No project key provided and no default project configured.";
        }

        try
        {
            var result = await _client.GetIssuesAsync(key, severity, type, status, rules, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return "Error: Could not retrieve issues.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Issues for {key}");
            sb.AppendLine();
            sb.AppendLine($"**Total Issues:** {result.Total}");
            sb.AppendLine($"**Page:** {result.Page} (showing {result.Issues.Count} of {result.Total})");
            sb.AppendLine();

            if (result.Issues.Count == 0)
            {
                sb.AppendLine("No issues found matching the criteria.");
                return sb.ToString();
            }

            foreach (var issue in result.Issues)
            {
                var severityIcon = issue.Severity switch
                {
                    "BLOCKER" => "🔴",
                    "CRITICAL" => "🟠",
                    "MAJOR" => "🟡",
                    "MINOR" => "🟢",
                    "INFO" => "ℹ️",
                    _ => "⚪"
                };

                sb.AppendLine($"### {severityIcon} {issue.Type} - {issue.Severity ?? "N/A"}");
                sb.AppendLine($"**Message:** {issue.Message}");
                sb.AppendLine($"**Component:** {issue.Component}");
                if (issue.Line.HasValue)
                    sb.AppendLine($"**Line:** {issue.Line}");
                sb.AppendLine($"**Rule:** {issue.Rule}");
                sb.AppendLine($"**Status:** {issue.Status}");
                if (issue.Effort != null)
                    sb.AppendLine($"**Effort:** {issue.Effort}");
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get code metrics for a SonarQube project including coverage, duplications, complexity, and more.")]
    public async Task<string> GetMetrics(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null,
        [Description("Comma-separated list of metric keys. Default: coverage,bugs,vulnerabilities,code_smells,duplicated_lines_density,ncloc,complexity")]
        string? metrics = null)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return "Error: No project key provided and no default project configured.";
        }

        var metricKeys = string.IsNullOrEmpty(metrics)
            ? new[] { "coverage", "bugs", "vulnerabilities", "code_smells", "duplicated_lines_density", "ncloc", "complexity", "sqale_index", "reliability_rating", "security_rating", "sqale_rating" }
            : metrics.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        try
        {
            var result = await _client.GetMeasuresAsync(key, metricKeys);
            if (result == null)
            {
                return "Error: Could not retrieve metrics.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Metrics for {result.Component.Name} ({result.Component.Key})");
            sb.AppendLine();
            sb.AppendLine("| Metric | Value |");
            sb.AppendLine("|--------|-------|");

            foreach (var measure in result.Component.Measures)
            {
                var displayName = GetMetricDisplayName(measure.Metric);
                var displayValue = FormatMetricValue(measure.Metric, measure.Value);
                sb.AppendLine($"| {displayName} | {displayValue} |");
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Search for projects in SonarQube by name or key.")]
    public async Task<string> SearchProjects(
        [Description("Search query to filter projects by name or key")]
        string? query = null,
        [Description("Page number (default: 1)")]
        int page = 1,
        [Description("Number of projects per page (default: 25)")]
        int pageSize = 25)
    {
        try
        {
            var result = await _client.SearchProjectsAsync(query, page, pageSize);
            if (result == null)
            {
                return "Error: Could not retrieve projects.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("## SonarQube Projects");
            sb.AppendLine();
            sb.AppendLine($"**Total:** {result.Paging.Total}");
            sb.AppendLine($"**Page:** {result.Paging.PageIndex} of {(int)Math.Ceiling(result.Paging.Total / (double)result.Paging.PageSize)}");
            sb.AppendLine();

            if (result.Components.Count == 0)
            {
                sb.AppendLine("No projects found.");
                return sb.ToString();
            }

            sb.AppendLine("| Project Key | Name | Last Analysis |");
            sb.AppendLine("|-------------|------|---------------|");

            foreach (var project in result.Components)
            {
                var lastAnalysis = project.LastAnalysisDate ?? "Never";
                sb.AppendLine($"| {project.Key} | {project.Name} | {lastAnalysis} |");
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get security hotspots for a SonarQube project. Hotspots are security-sensitive pieces of code that require manual review.")]
    public async Task<string> GetSecurityHotspots(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null,
        [Description("Filter by status: TO_REVIEW, REVIEWED")]
        string? status = null,
        [Description("Page number (default: 1)")]
        int page = 1,
        [Description("Number of hotspots per page (default: 25)")]
        int pageSize = 25)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return "Error: No project key provided and no default project configured.";
        }

        try
        {
            var result = await _client.GetSecurityHotspotsAsync(key, status, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return "Error: Could not retrieve security hotspots.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Security Hotspots for {key}");
            sb.AppendLine();
            sb.AppendLine($"**Total:** {result.Paging.Total}");
            sb.AppendLine($"**Page:** {result.Paging.PageIndex} (showing {result.Hotspots.Count})");
            sb.AppendLine();

            if (result.Hotspots.Count == 0)
            {
                sb.AppendLine("No security hotspots found.");
                return sb.ToString();
            }

            foreach (var hotspot in result.Hotspots)
            {
                var probabilityIcon = hotspot.VulnerabilityProbability switch
                {
                    "HIGH" => "🔴",
                    "MEDIUM" => "🟠",
                    "LOW" => "🟢",
                    _ => "⚪"
                };

                sb.AppendLine($"### {probabilityIcon} {hotspot.SecurityCategory} ({hotspot.VulnerabilityProbability})");
                sb.AppendLine($"**Message:** {hotspot.Message}");
                sb.AppendLine($"**Component:** {hotspot.Component}");
                if (hotspot.Line.HasValue)
                    sb.AppendLine($"**Line:** {hotspot.Line}");
                sb.AppendLine($"**Status:** {hotspot.Status}");
                sb.AppendLine();
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get the SonarQube server status and version information.")]
    public async Task<string> GetServerStatus()
    {
        try
        {
            var status = await _client.GetSystemStatusAsync();
            if (status == null)
            {
                return "Error: Could not retrieve server status.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("## SonarQube Server Status");
            sb.AppendLine();
            sb.AppendLine($"**Version:** {status.Version}");
            sb.AppendLine($"**Status:** {status.Status}");
            sb.AppendLine($"**ID:** {status.Id}");

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get the source code of a file from SonarQube with optional line range.")]
    public async Task<string> GetSourceCode(
        [Description("The component key (file path in SonarQube format, e.g., 'project:src/main/java/Example.java')")]
        string componentKey,
        [Description("Starting line number (optional)")]
        int? fromLine = null,
        [Description("Ending line number (optional)")]
        int? toLine = null)
    {
        try
        {
            var source = await _client.GetSourceCodeAsync(componentKey, fromLine, toLine);
            if (string.IsNullOrEmpty(source))
            {
                return "Error: Could not retrieve source code or file is empty.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Source: {componentKey}");
            if (fromLine.HasValue || toLine.HasValue)
            {
                var fromStr = fromLine?.ToString() ?? "1";
                var toStr = toLine?.ToString() ?? "end";
                sb.AppendLine($"Lines: {fromStr} - {toStr}");
            }
            sb.AppendLine();
            sb.AppendLine("```");
            sb.AppendLine(source);
            sb.AppendLine("```");

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get coverage information for all files in a SonarQube project. Returns coverage percentage, uncovered lines, and lines to cover for each file.")]
    public async Task<string> GetFilesCoverage(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null,
        [Description("Sort by metric: coverage, uncovered_lines, lines_to_cover, line_coverage. Default: uncovered_lines")]
        string? sortBy = "uncovered_lines",
        [Description("Sort ascending (true) or descending (false). Default: false (worst coverage first)")]
        bool ascending = false,
        [Description("Page number (default: 1)")]
        int page = 1,
        [Description("Number of files per page (default: 50, max: 100)")]
        int pageSize = 50)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return "Error: No project key provided and no default project configured.";
        }

        var metricKeys = new[] { "coverage", "line_coverage", "branch_coverage", "uncovered_lines", "lines_to_cover", "uncovered_conditions", "conditions_to_cover" };
        var validSortMetrics = new[] { "coverage", "uncovered_lines", "lines_to_cover", "line_coverage", "branch_coverage" };
        var sortMetric = validSortMetrics.Contains(sortBy) ? sortBy : "uncovered_lines";

        try
        {
            var result = await _client.GetComponentTreeAsync(key, metricKeys, "FIL", sortMetric, ascending, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return "Error: Could not retrieve files coverage.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Files Coverage for {result.BaseComponent.Name}");
            sb.AppendLine();
            sb.AppendLine($"**Total Files:** {result.Paging.Total}");
            sb.AppendLine($"**Page:** {result.Paging.PageIndex} (showing {result.Components.Count} files)");
            sb.AppendLine($"**Sorted by:** {sortMetric} ({(ascending ? "ascending" : "descending")})");
            sb.AppendLine();

            if (result.Components.Count == 0)
            {
                sb.AppendLine("No files found with coverage data.");
                return sb.ToString();
            }

            sb.AppendLine("| File | Coverage | Uncovered Lines | Lines to Cover |");
            sb.AppendLine("|------|----------|-----------------|----------------|");

            foreach (var file in result.Components)
            {
                var coverage = GetMeasureValue(file.Measures, "coverage");
                var uncoveredLines = GetMeasureValue(file.Measures, "uncovered_lines");
                var linesToCover = GetMeasureValue(file.Measures, "lines_to_cover");

                var coverageDisplay = coverage != null ? $"{coverage}%" : "N/A";
                var path = file.Path ?? file.Name;

                sb.AppendLine($"| {path} | {coverageDisplay} | {uncoveredLines ?? "0"} | {linesToCover ?? "0"} |");
            }

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    [McpServerTool]
    [Description("Get line-by-line coverage information for a specific file. Shows which lines are covered, uncovered, or not coverable.")]
    public async Task<string> GetLineCoverage(
        [Description("The component key (file path in SonarQube format, e.g., 'project:src/main/java/Example.java')")]
        string componentKey,
        [Description("Starting line number (optional)")]
        int? fromLine = null,
        [Description("Ending line number (optional)")]
        int? toLine = null,
        [Description("Show only uncovered lines (default: false - shows all lines)")]
        bool onlyUncovered = false)
    {
        try
        {
            var result = await _client.GetSourceLinesAsync(componentKey, fromLine, toLine);
            if (result == null || result.Sources.Count == 0)
            {
                return "Error: Could not retrieve source lines or file is empty.";
            }

            var sb = new StringBuilder();
            sb.AppendLine($"## Line Coverage: {componentKey}");
            if (fromLine.HasValue || toLine.HasValue)
            {
                var fromStr = fromLine?.ToString() ?? "1";
                var toStr = toLine?.ToString() ?? "end";
                sb.AppendLine($"Lines: {fromStr} - {toStr}");
            }
            sb.AppendLine();

            var lines = result.Sources;
            var coverableLines = lines.Where(l => l.LineHits.HasValue).ToList();
            var coveredLines = coverableLines.Where(l => l.LineHits > 0).ToList();
            var uncoveredLines = coverableLines.Where(l => l.LineHits == 0).ToList();

            sb.AppendLine("### Summary");
            sb.AppendLine($"- **Total Lines:** {lines.Count}");
            sb.AppendLine($"- **Coverable Lines:** {coverableLines.Count}");
            sb.AppendLine($"- **Covered Lines:** {coveredLines.Count}");
            sb.AppendLine($"- **Uncovered Lines:** {uncoveredLines.Count}");
            if (coverableLines.Count > 0)
            {
                var coveragePercent = (double)coveredLines.Count / coverableLines.Count * 100;
                sb.AppendLine($"- **Line Coverage:** {coveragePercent:F1}%");
            }
            sb.AppendLine();

            var linesToShow = onlyUncovered ? uncoveredLines : lines;

            if (onlyUncovered && uncoveredLines.Count == 0)
            {
                sb.AppendLine("All coverable lines are covered!");
                return sb.ToString();
            }

            sb.AppendLine(onlyUncovered ? "### Uncovered Lines" : "### Source with Coverage");
            sb.AppendLine();
            sb.AppendLine("```");

            foreach (var line in linesToShow)
            {
                var coverageIndicator = line.LineHits switch
                {
                    null => "   ",      // Not coverable
                    0 => "!! ",         // Uncovered
                    > 0 => "++ ",       // Covered
                    _ => "   "
                };

                var lineNum = line.Line.ToString().PadLeft(4);
                sb.AppendLine($"{coverageIndicator}{lineNum} | {line.Code}");
            }

            sb.AppendLine("```");
            sb.AppendLine();
            sb.AppendLine("**Legend:** `++` = covered, `!!` = uncovered, `   ` = not coverable");

            return sb.ToString();
        }
        catch (HttpRequestException ex)
        {
            return $"Error connecting to SonarQube: {ex.Message}";
        }
    }

    private static string? GetMeasureValue(List<Measure> measures, string metricKey)
    {
        return measures.FirstOrDefault(m => m.Metric == metricKey)?.Value;
    }

    private static string GetMetricDisplayName(string metricKey) => metricKey switch
    {
        "coverage" => "Code Coverage",
        "bugs" => "Bugs",
        "vulnerabilities" => "Vulnerabilities",
        "code_smells" => "Code Smells",
        "duplicated_lines_density" => "Duplicated Lines (%)",
        "ncloc" => "Lines of Code",
        "complexity" => "Cyclomatic Complexity",
        "sqale_index" => "Technical Debt",
        "reliability_rating" => "Reliability Rating",
        "security_rating" => "Security Rating",
        "sqale_rating" => "Maintainability Rating",
        _ => metricKey
    };

    private static string FormatMetricValue(string metricKey, string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "N/A";

        return metricKey switch
        {
            "coverage" or "duplicated_lines_density" => $"{value}%",
            "reliability_rating" or "security_rating" or "sqale_rating" => GetRatingDisplay(value),
            "sqale_index" => FormatDuration(value),
            _ => value
        };
    }

    private static string GetRatingDisplay(string value)
    {
        return value switch
        {
            "1" or "1.0" => "A",
            "2" or "2.0" => "B",
            "3" or "3.0" => "C",
            "4" or "4.0" => "D",
            "5" or "5.0" => "E",
            _ => value
        };
    }

    private static string FormatDuration(string minutes)
    {
        if (!int.TryParse(minutes, out var totalMinutes))
            return minutes;

        if (totalMinutes < 60)
            return $"{totalMinutes}min";
        
        var hours = totalMinutes / 60;
        var mins = totalMinutes % 60;
        
        if (hours < 8)
            return mins > 0 ? $"{hours}h {mins}min" : $"{hours}h";
        
        var days = hours / 8;
        hours = hours % 8;
        
        if (days < 5)
            return hours > 0 ? $"{days}d {hours}h" : $"{days}d";
        
        return $"{days}d";
    }
}
