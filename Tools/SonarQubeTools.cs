using System.ComponentModel;
using McpSonarQube.Models;
using McpSonarQube.Services;
using ModelContextProtocol.Server;
using ToonFormat;

namespace McpSonarQube.Tools;

[McpServerToolType]
public class SonarQubeTools
{
    private readonly SonarQubeClient _client;
    private static readonly EncodeOptions ToonOptions = new()
    {
        Indent = 2,
        Delimiter = Constants.Delimiters.Comma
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
            return Toon.Encode(new { error = "No project key provided and no default project configured. Set SONARQUBE_PROJECT_KEY or provide a projectKey parameter." }, ToonOptions);
        }

        try
        {
            var result = await _client.GetQualityGateStatusAsync(key);
            if (result == null)
            {
                return Toon.Encode(new { error = "Could not retrieve quality gate status." }, ToonOptions);
            }

            var conditions = result.Status.Conditions?.Select(c => new
            {
                metric = c.MetricKey,
                status = c.Status,
                actual = c.ActualValue,
                threshold = c.ErrorThreshold,
                comparator = c.Comparator
            }).ToList();

            return Toon.Encode(new
            {
                project = key,
                status = result.Status.Status,
                conditions = conditions
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
            return Toon.Encode(new { error = "No project key provided and no default project configured." }, ToonOptions);
        }

        try
        {
            var result = await _client.GetIssuesAsync(key, severity, type, status, rules, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return Toon.Encode(new { error = "Could not retrieve issues." }, ToonOptions);
            }

            var issues = result.Issues.Select(i => new
            {
                key = i.Key,
                type = i.Type,
                severity = i.Severity,
                status = i.Status,
                rule = i.Rule,
                message = i.Message,
                component = i.Component,
                line = i.Line,
                effort = i.Effort,
                debt = i.Debt,
                author = i.Author,
                //tags = i.Tags,
                impactQuality = i.Impacts?.FirstOrDefault()?.SoftwareQuality ?? null,
                impactSeverity = i.Impacts?.FirstOrDefault()?.Severity ?? null
                /*
                impacts = i.Impacts?.Select(imp => new
                {
                    quality = imp.SoftwareQuality,
                    severity = imp.Severity
                }
                ).ToList()
                */
            }).ToList();

            return Toon.Encode(new
            {
                project = key,
                total = result.Total,
                page = result.Page,
                pageSize = result.PageSize,
                showing = issues.Count,
                issues = issues
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
            return Toon.Encode(new { error = "No project key provided and no default project configured." }, ToonOptions);
        }

        var metricKeys = string.IsNullOrEmpty(metrics)
            ? new[] { "coverage", "bugs", "vulnerabilities", "code_smells", "duplicated_lines_density", "ncloc", "complexity", "sqale_index", "reliability_rating", "security_rating", "sqale_rating" }
            : metrics.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        try
        {
            var result = await _client.GetMeasuresAsync(key, metricKeys);
            if (result == null)
            {
                return Toon.Encode(new { error = "Could not retrieve metrics." }, ToonOptions);
            }

            var metricsData = result.Component.Measures.Select(m => new
            {
                metric = m.Metric,
                name = GetMetricDisplayName(m.Metric),
                value = FormatMetricValue(m.Metric, m.Value),
                raw = m.Value,
                bestValue = m.BestValue
            }).ToArray();

            return Toon.Encode(new
            {
                project = result.Component.Name,
                key = result.Component.Key,
                metrics = metricsData
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
                return Toon.Encode(new { error = "Could not retrieve projects." }, ToonOptions);
            }

            var projects = result.Components.Select(p => new
            {
                key = p.Key,
                name = p.Name,
                qualifier = p.Qualifier,
                visibility = p.Visibility,
                lastAnalysisDate = p.LastAnalysisDate
            }).ToList();

            return Toon.Encode(new
            {
                total = result.Paging.Total,
                page = result.Paging.PageIndex,
                pageSize = result.Paging.PageSize,
                totalPages = (int)Math.Ceiling(result.Paging.Total / (double)result.Paging.PageSize),
                projects = projects
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
            return Toon.Encode(new { error = "No project key provided and no default project configured." }, ToonOptions);
        }

        try
        {
            var result = await _client.GetSecurityHotspotsAsync(key, status, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return Toon.Encode(new { error = "Could not retrieve security hotspots." }, ToonOptions);
            }

            var hotspots = result.Hotspots.Select(h => new
            {
                key = h.Key,
                securityCategory = h.SecurityCategory,
                vulnerabilityProbability = h.VulnerabilityProbability,
                message = h.Message,
                component = h.Component,
                line = h.Line,
                status = h.Status,
                project = h.Project,
                creationDate = h.CreationDate,
                updateDate = h.UpdateDate
            }).ToList();

            return Toon.Encode(new
            {
                project = key,
                total = result.Paging.Total,
                page = result.Paging.PageIndex,
                showing = hotspots.Count,
                hotspots = hotspots
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
                return Toon.Encode(new { error = "Could not retrieve server status." }, ToonOptions);
            }

            return Toon.Encode(new
            {
                version = status.Version,
                status = status.Status,
                id = status.Id
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
                return Toon.Encode(new { error = "Could not retrieve source code or file is empty." }, ToonOptions);
            }

            return Toon.Encode(new
            {
                component = componentKey,
                fromLine = fromLine,
                toLine = toLine,
                source = source
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
        }
    }

    [McpServerTool]
    [Description("Get coverage information for all files in a SonarQube project. Returns coverage percentage, uncovered lines, and lines to cover for each file.")]
    public async Task<string> GetFilesCoverage(
        [Description("The project key in SonarQube. If not provided, uses the default project from configuration.")]
        string? projectKey = null,
        [Description("Sort ascending (true) or descending (false). Default: false (alphabetical order A-Z)")]
        bool ascending = false,
        [Description("Page number (default: 1)")]
        int page = 1,
        [Description("Number of files per page (default: 50, max: 100)")]
        int pageSize = 50)
    {
        var key = projectKey ?? _client.DefaultProjectKey;
        if (string.IsNullOrEmpty(key))
        {
            return Toon.Encode(new { error = "No project key provided and no default project configured." }, ToonOptions);
        }

        var metricKeys = new[] { "coverage", "line_coverage", "branch_coverage", "uncovered_lines", "lines_to_cover", "uncovered_conditions", "conditions_to_cover" };
        
        try
        {
            var result = await _client.GetComponentTreeAsync(key, metricKeys, "FIL", "name", ascending, page, Math.Min(pageSize, 100));
            if (result == null)
            {
                return Toon.Encode(new { error = "Could not retrieve files coverage." }, ToonOptions);
            }

            var files = result.Components.Select(f => new
            {
                key = f.Key,
                name = f.Name,
                path = f.Path,
                language = f.Language,
                coverage = GetMeasureValue(f.Measures, "coverage"),
                lineCoverage = GetMeasureValue(f.Measures, "line_coverage"),
                branchCoverage = GetMeasureValue(f.Measures, "branch_coverage"),
                uncoveredLines = GetMeasureValue(f.Measures, "uncovered_lines"),
                linesToCover = GetMeasureValue(f.Measures, "lines_to_cover"),
                uncoveredConditions = GetMeasureValue(f.Measures, "uncovered_conditions"),
                conditionsToCover = GetMeasureValue(f.Measures, "conditions_to_cover")
            }).ToList();

            return Toon.Encode(new
            {
                project = result.BaseComponent.Name,
                total = result.Paging.Total,
                page = result.Paging.PageIndex,
                pageSize = result.Paging.PageSize,
                sortedBy = "name",
                sortDirection = ascending ? "ascending" : "descending",
                showing = files.Count,
                files = files
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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
        [Description("Show only uncovered lines (default: true - shows only uncovered lines)")]
        bool onlyUncovered = true)
    {
        try
        {
            var result = await _client.GetSourceLinesAsync(componentKey, fromLine, toLine);
            if (result == null || result.Sources.Count == 0)
            {
                return Toon.Encode(new { error = "Could not retrieve source lines or file is empty." }, ToonOptions);
            }

            var lines = result.Sources;
            var coverableLines = lines.Where(l => l.LineHits.HasValue).ToList();
            var coveredLines = coverableLines.Where(l => l.LineHits > 0).ToList();
            var uncoveredLines = coverableLines.Where(l => l.LineHits == 0).ToList();

            var filteredLines = lines.Where(l => onlyUncovered? l.LineHits == 0 : l.LineHits >= 0).Select(l => new
            {
                line = l.Line,
                code = RemoveHtmlTags(l.Code),
                hits = l.LineHits,
                status = l.LineHits switch
                {
                    null => "not_coverable",
                    0 => "uncovered",
                    > 0 => "covered",
                    _ => "unknown"
                },
                conditions = l.Conditions,
                coveredConditions = l.CoveredConditions,
                isNew = l.IsNew
            }).ToList();

            /*
            var filteredLines = onlyUncovered
                ? linesData.Where(l => l.status == "uncovered").ToList()
                : linesData;
            */

            return Toon.Encode(new
            {
                component = componentKey,
                fromLine = fromLine,
                toLine = toLine,
                onlyUncovered = onlyUncovered,
                summary = new
                {
                    totalLines = lines.Count,
                    coverableLines = coverableLines.Count,
                    coveredLines = coveredLines.Count,
                    uncoveredLines = uncoveredLines.Count,
                    lineCoverage = coverableLines.Count > 0 ? (double)coveredLines.Count / coverableLines.Count * 100 : 0
                },
                lines = filteredLines
            }, ToonOptions);
        }
        catch (HttpRequestException ex)
        {
            return Toon.Encode(new { error = $"Error connecting to SonarQube: {ex.Message}" }, ToonOptions);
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

    private static string RemoveHtmlTags(string? html)
    {
        if (string.IsNullOrEmpty(html))
            return string.Empty;

        return System.Text.RegularExpressions.Regex.Replace(html, @"<[^>]*>", string.Empty);
    }
}
