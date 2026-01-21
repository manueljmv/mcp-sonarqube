namespace McpSonarQube.Configuration;

/// <summary>
/// Configuration options for connecting to SonarQube.
/// </summary>
public class SonarQubeOptions
{
    /// <summary>
    /// The base URL of the SonarQube server (e.g., "https://sonarqube.example.com").
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// The authentication token for SonarQube API access.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// The default project key to use when no project is specified.
    /// </summary>
    public string? DefaultProjectKey { get; set; }

    /// <summary>
    /// Validates the configuration options.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new InvalidOperationException(
                "SonarQube BaseUrl is required. Set the SONARQUBE_URL environment variable.");
        }

        if (string.IsNullOrWhiteSpace(Token))
        {
            throw new InvalidOperationException(
                "SonarQube Token is required. Set the SONARQUBE_TOKEN environment variable.");
        }
    }
}
