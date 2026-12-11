namespace ExileCompanion.Desktop.Models;

/// <summary>
/// Identifies where character data is loaded from.
/// </summary>
public enum DataSourceMode
{
    /// <summary>
    /// Bundled fixture data, used offline and for testing.
    /// </summary>
    Fixture,

    /// <summary>
    /// Real data served through the REST API.
    /// </summary>
    Live,
}

/// <summary>
/// User-configurable application settings that persist between sessions.
/// </summary>
/// <param name="ApiBaseUrl">The base URL of the character API.</param>
/// <param name="DataSource">Whether to use fixture or live data.</param>
/// <param name="SelectedGame">The game selected at startup.</param>
/// <param name="League">The league used for character and stash data.</param>
public sealed record AppSettings(
    string ApiBaseUrl,
    DataSourceMode DataSource,
    GameId SelectedGame,
    string League)
{
    /// <summary>
    /// Gets the settings used when no saved settings exist.
    /// </summary>
    public static AppSettings Default { get; } = new(
        "http://localhost:3001/",
        DataSourceMode.Fixture,
        GameId.Poe1,
        "Standard");
}
