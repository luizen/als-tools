namespace AlsTools.Core.Config;

/// <summary>
/// Database options, to be configured via appsettings.json file
/// </summary>
public class DbOptions
{
    /// <summary>
    /// The folder where the database data files will be created
    /// </summary>
    public string DataLocation { get; set; } = string.Empty;

    /// <summary>
    /// The database server URL to connect to
    /// </summary>
    public string ServerUrl { get; set; } = string.Empty;

    /// <summary>
    /// The root document store name, where data will be saved to
    /// </summary>
    public string DocumentStoreName { get; set; } = string.Empty;

    /// <summary>
    /// Path to the RavenDB license file (relative paths are resolved against the application's base directory).
    /// Optional: when empty or the file does not exist, the embedded server starts without a license.
    /// </summary>
    public string LicensePath { get; set; } = string.Empty;

    /// <summary>
    /// Whether the RavenDB EULA is accepted. Required for the license to be activated.
    /// </summary>
    public bool EulaAccepted { get; set; }
}
