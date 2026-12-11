using ExileCompanion.Desktop.Models;

namespace ExileCompanion.Desktop.Services;

/// <summary>
/// Loads and persists <see cref="AppSettings"/>.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Loads saved settings, or defaults when none are saved or the file is unreadable.
    /// </summary>
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the supplied settings.
    /// </summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
