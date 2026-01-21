using System.Text.Json.Serialization;

namespace McpSonarQube.Models;

public record ProjectStatus(
    [property: JsonPropertyName("projectStatus")] ProjectStatusDetails Status);

public record ProjectStatusDetails(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("conditions")] List<QualityGateCondition>? Conditions);

public record QualityGateCondition(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("metricKey")] string MetricKey,
    [property: JsonPropertyName("comparator")] string Comparator,
    [property: JsonPropertyName("errorThreshold")] string ErrorThreshold,
    [property: JsonPropertyName("actualValue")] string ActualValue);

public record IssuesResponse(
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("p")] int Page,
    [property: JsonPropertyName("ps")] int PageSize,
    [property: JsonPropertyName("paging")] Paging? Paging,
    [property: JsonPropertyName("issues")] List<Issue> Issues);

public record Paging(
    [property: JsonPropertyName("pageIndex")] int PageIndex,
    [property: JsonPropertyName("pageSize")] int PageSize,
    [property: JsonPropertyName("total")] int Total);

public record Issue(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("rule")] string Rule,
    [property: JsonPropertyName("severity")] string? Severity,
    [property: JsonPropertyName("component")] string Component,
    [property: JsonPropertyName("project")] string Project,
    [property: JsonPropertyName("line")] int? Line,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("creationDate")] string CreationDate,
    [property: JsonPropertyName("updateDate")] string? UpdateDate,
    [property: JsonPropertyName("effort")] string? Effort,
    [property: JsonPropertyName("debt")] string? Debt,
    [property: JsonPropertyName("author")] string? Author,
    [property: JsonPropertyName("tags")] List<string>? Tags,
    [property: JsonPropertyName("impacts")] List<Impact>? Impacts);

public record Impact(
    [property: JsonPropertyName("softwareQuality")] string SoftwareQuality,
    [property: JsonPropertyName("severity")] string Severity);

public record MeasuresResponse(
    [property: JsonPropertyName("component")] ComponentMeasures Component);

public record ComponentMeasures(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("measures")] List<Measure> Measures);

public record Measure(
    [property: JsonPropertyName("metric")] string Metric,
    [property: JsonPropertyName("value")] string? Value,
    [property: JsonPropertyName("bestValue")] bool? BestValue);

public record ProjectsResponse(
    [property: JsonPropertyName("paging")] Paging Paging,
    [property: JsonPropertyName("components")] List<ProjectComponent> Components);

public record ProjectComponent(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("qualifier")] string Qualifier,
    [property: JsonPropertyName("visibility")] string? Visibility,
    [property: JsonPropertyName("lastAnalysisDate")] string? LastAnalysisDate);

public record HotspotsResponse(
    [property: JsonPropertyName("paging")] Paging Paging,
    [property: JsonPropertyName("hotspots")] List<Hotspot> Hotspots);

public record Hotspot(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("component")] string Component,
    [property: JsonPropertyName("project")] string Project,
    [property: JsonPropertyName("securityCategory")] string SecurityCategory,
    [property: JsonPropertyName("vulnerabilityProbability")] string VulnerabilityProbability,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("line")] int? Line,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("creationDate")] string CreationDate,
    [property: JsonPropertyName("updateDate")] string? UpdateDate);

public record SystemHealthResponse(
    [property: JsonPropertyName("health")] string Health,
    [property: JsonPropertyName("causes")] List<string>? Causes);

public record SystemStatusResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("status")] string Status);

public record SourceResponse(
    [property: JsonPropertyName("sources")] List<SourceLine>? Sources);

public record SourceLine(
    [property: JsonPropertyName("line")] int Line,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("scmAuthor")] string? ScmAuthor,
    [property: JsonPropertyName("scmDate")] string? ScmDate);

// Models for component tree (files coverage)
public record ComponentTreeResponse(
    [property: JsonPropertyName("paging")] Paging Paging,
    [property: JsonPropertyName("baseComponent")] BaseComponent BaseComponent,
    [property: JsonPropertyName("components")] List<FileComponent> Components);

public record BaseComponent(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("qualifier")] string Qualifier,
    [property: JsonPropertyName("measures")] List<Measure>? Measures);

public record FileComponent(
    [property: JsonPropertyName("key")] string Key,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("path")] string? Path,
    [property: JsonPropertyName("qualifier")] string Qualifier,
    [property: JsonPropertyName("language")] string? Language,
    [property: JsonPropertyName("measures")] List<Measure> Measures);

// Models for source lines with coverage
public record SourceLinesResponse(
    [property: JsonPropertyName("sources")] List<SourceLineWithCoverage> Sources);

public record SourceLineWithCoverage(
    [property: JsonPropertyName("line")] int Line,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("scmAuthor")] string? ScmAuthor,
    [property: JsonPropertyName("scmDate")] string? ScmDate,
    [property: JsonPropertyName("scmRevision")] string? ScmRevision,
    [property: JsonPropertyName("lineHits")] int? LineHits,
    [property: JsonPropertyName("conditions")] int? Conditions,
    [property: JsonPropertyName("coveredConditions")] int? CoveredConditions,
    [property: JsonPropertyName("isNew")] bool? IsNew);
