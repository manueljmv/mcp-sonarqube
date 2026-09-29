using System.Net.Http.Headers;
using System.Text.Json;
using System.Web;
using McpSonarQube.Configuration;
using McpSonarQube.Models;
using Microsoft.Extensions.Options;

namespace McpSonarQube.Services;

public class SonarQubeClient
{
    private readonly HttpClient _httpClient;
    private readonly SonarQubeOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SonarQubeClient(HttpClient httpClient, IOptions<SonarQubeOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        
        _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _options.Token);
    }

    public string? DefaultProjectKey => _options.DefaultProjectKey;

    public async Task<ProjectStatus?> GetQualityGateStatusAsync(string projectKey, CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync(
            $"api/qualitygates/project_status?projectKey={HttpUtility.UrlEncode(projectKey)}", ct);
        response.EnsureSuccessStatusCode();
        
        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<ProjectStatus>(content, JsonOptions);
    }

    public async Task<IssuesResponse?> GetIssuesAsync(
        string projectKey,
        string? severity = null,
        string? type = null,
        string? status = null,
        string? rules = null,
        int page = 1,
        int pageSize = 100,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"componentKeys={HttpUtility.UrlEncode(projectKey)}",
            $"p={page}",
            $"ps={pageSize}"
        };

        if (!string.IsNullOrEmpty(severity))
            queryParams.Add($"severities={HttpUtility.UrlEncode(severity)}");
        if (!string.IsNullOrEmpty(type))
            queryParams.Add($"types={HttpUtility.UrlEncode(type)}");
        if (!string.IsNullOrEmpty(status))
            queryParams.Add($"statuses={HttpUtility.UrlEncode(status)}");
        if (!string.IsNullOrEmpty(rules))
            queryParams.Add($"rules={HttpUtility.UrlEncode(rules)}");

        var response = await _httpClient.GetAsync(
            $"api/issues/search?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<IssuesResponse>(content, JsonOptions);
    }

    public async Task<MeasuresResponse?> GetMeasuresAsync(
        string projectKey,
        string[] metricKeys,
        CancellationToken ct = default)
    {
        var metrics = string.Join(",", metricKeys);
        var response = await _httpClient.GetAsync(
            $"api/measures/component?component={HttpUtility.UrlEncode(projectKey)}&metricKeys={HttpUtility.UrlEncode(metrics)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<MeasuresResponse>(content, JsonOptions);
    }

    public async Task<ProjectsResponse?> SearchProjectsAsync(
        string? query = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"p={page}",
            $"ps={pageSize}"
        };

        if (!string.IsNullOrEmpty(query))
            queryParams.Add($"q={HttpUtility.UrlEncode(query)}");

        var response = await _httpClient.GetAsync(
            $"api/projects/search?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<ProjectsResponse>(content, JsonOptions);
    }

    public async Task<HotspotsResponse?> GetSecurityHotspotsAsync(
        string projectKey,
        string? status = null,
        int page = 1,
        int pageSize = 100,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"projectKey={HttpUtility.UrlEncode(projectKey)}",
            $"p={page}",
            $"ps={pageSize}"
        };

        if (!string.IsNullOrEmpty(status))
            queryParams.Add($"status={HttpUtility.UrlEncode(status)}");

        var response = await _httpClient.GetAsync(
            $"api/hotspots/search?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<HotspotsResponse>(content, JsonOptions);
    }

    public async Task<SystemStatusResponse?> GetSystemStatusAsync(CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync("api/system/status", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<SystemStatusResponse>(content, JsonOptions);
    }

    public async Task<SystemHealthResponse?> GetSystemHealthAsync(CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync("api/system/health", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<SystemHealthResponse>(content, JsonOptions);
    }

    public async Task<string?> GetSourceCodeAsync(
        string componentKey,
        int? from = null,
        int? to = null,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"key={HttpUtility.UrlEncode(componentKey)}"
        };

        if (from.HasValue)
            queryParams.Add($"from={from.Value}");
        if (to.HasValue)
            queryParams.Add($"to={to.Value}");

        var response = await _httpClient.GetAsync(
            $"api/sources/raw?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync(ct);
    }

    public async Task<ComponentTreeResponse?> GetComponentTreeAsync(
        string projectKey,
        string[] metricKeys,
        string? qualifiers = "FIL",
        string? sort = null,
        bool ascending = true,
        int page = 1,
        int pageSize = 100,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"component={HttpUtility.UrlEncode(projectKey)}",
            $"metricKeys={HttpUtility.UrlEncode(string.Join(",", metricKeys))}",
            $"p={page}",
            $"ps={pageSize}"
        };

        if (!string.IsNullOrEmpty(qualifiers))
            queryParams.Add($"qualifiers={HttpUtility.UrlEncode(qualifiers)}");
        
        if (!string.IsNullOrEmpty(sort))
        {
            queryParams.Add($"s={HttpUtility.UrlEncode(sort)}");
            queryParams.Add($"asc={ascending.ToString().ToLower()}");
        }

        var response = await _httpClient.GetAsync(
            $"api/measures/component_tree?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<ComponentTreeResponse>(content, JsonOptions);
    }

    public async Task<SourceLinesResponse?> GetSourceLinesAsync(
        string componentKey,
        int? from = null,
        int? to = null,
        CancellationToken ct = default)
    {
        var queryParams = new List<string>
        {
            $"key={HttpUtility.UrlEncode(componentKey)}"
        };

        if (from.HasValue && from.Value > 0)
            queryParams.Add($"from={from.Value}");
        if (to.HasValue && to.Value > 0)
            queryParams.Add($"to={to.Value}");

        var response = await _httpClient.GetAsync(
            $"api/sources/lines?{string.Join("&", queryParams)}", ct);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(ct);
        return JsonSerializer.Deserialize<SourceLinesResponse>(content, JsonOptions);
    }
}
