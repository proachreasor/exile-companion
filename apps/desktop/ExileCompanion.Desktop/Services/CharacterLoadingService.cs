using CommunityToolkit.Mvvm.ComponentModel;
using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using System.Diagnostics;
using System.IO;

namespace ExileCompanion.Desktop.Services;

public enum CharacterLoadingState
{
    Idle,
    LoadingCache,
    Refreshing,
    Fresh,
    Offline,
    Empty,
    CacheSaveFailed
}

/// <summary>
/// Coordinates the selected game's cache and repository on the UI synchronization context.
/// </summary>
public sealed partial class CharacterLoadingService : ObservableObject
{
    private readonly CharacterService _characters;
    private readonly ICharacterRepository _repository;
    private readonly ICharacterCache _cache;
    private CancellationTokenSource? _activeLoad;

    [ObservableProperty]
    private CharacterLoadingState _state = CharacterLoadingState.Idle;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    public CharacterLoadingService(CharacterService characters, ICharacterRepository repository, ICharacterCache cache)
    {
        _characters = characters;
        _repository = repository;
        _cache = cache;
    }

    public Task SelectGameAsync(GameId gameId, CancellationToken cancellationToken = default)
    {
        return LoadAsync(gameId, loadCache: true, cancellationToken);
    }

    public Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        return LoadAsync(_characters.CurrentGame, loadCache: false, cancellationToken);
    }

    public void Cancel() => _activeLoad?.Cancel();

    private async Task LoadAsync(GameId gameId, bool loadCache, CancellationToken cancellationToken)
    {
        _activeLoad?.Cancel();
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _activeLoad = operation;
        CancellationToken token = operation.Token;
        string? cacheError = null;

        try
        {
            token.ThrowIfCancellationRequested();
            if (loadCache)
            {
                _characters.ReplaceCharacters(gameId, []);
                SetStatus(CharacterLoadingState.LoadingCache, $"Loading cached characters for {gameId}...");
                try
                {
                    var cached = await _cache.LoadAsync(gameId, token);
                    token.ThrowIfCancellationRequested();
                    ValidateCharacters(gameId, cached);
                    _characters.ReplaceCharacters(gameId, cached);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    token.ThrowIfCancellationRequested();
                    cacheError = ex.Message;
                    Debug.WriteLine($"Failed to load character cache for {gameId}: {ex}");
                }
            }

            token.ThrowIfCancellationRequested();
            SetStatus(CharacterLoadingState.Refreshing, $"Refreshing characters for {gameId}..." +
                (cacheError is null ? "" : $" Cache read failed: {cacheError}"));

            IReadOnlyList<Character> fresh;
            try
            {
                fresh = await _repository.GetCharactersAsync(gameId, token);
                token.ThrowIfCancellationRequested();
                ValidateCharacters(gameId, fresh);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                token.ThrowIfCancellationRequested();
                Debug.WriteLine($"Failed to refresh characters for {gameId}: {ex}");
                string message = _characters.Characters.Count > 0
                    ? $"Showing existing characters offline. Refresh failed: {ex.Message}"
                    : $"No characters available. Refresh failed: {ex.Message}";
                if (cacheError is not null)
                    message += $" Cache read failed: {cacheError}";
                SetStatus(_characters.Characters.Count > 0 ? CharacterLoadingState.Offline : CharacterLoadingState.Empty, message);
                return;
            }

            _characters.ReplaceCharacters(gameId, fresh);
            try
            {
                await _cache.SaveAsync(gameId, fresh, token);
                token.ThrowIfCancellationRequested();
                SetStatus(CharacterLoadingState.Fresh, fresh.Count == 0
                    ? $"Refresh complete. No characters found for {gameId}."
                    : $"Fresh characters available for {gameId}.");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                token.ThrowIfCancellationRequested();
                Debug.WriteLine($"Failed to save character cache for {gameId}: {ex}");
                SetStatus(CharacterLoadingState.CacheSaveFailed, $"Characters refreshed, but cache save failed: {ex.Message}");
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            if (ReferenceEquals(_activeLoad, operation))
                SetStatus(_characters.Characters.Count > 0 ? CharacterLoadingState.Offline : CharacterLoadingState.Empty,
                    "Character loading canceled.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Character loading failed for {gameId}: {ex}");
            if (ReferenceEquals(_activeLoad, operation) && !token.IsCancellationRequested)
                SetStatus(_characters.Characters.Count > 0 ? CharacterLoadingState.Offline : CharacterLoadingState.Empty,
                    $"Character loading failed: {ex.Message}");
        }
        finally
        {
            if (ReferenceEquals(_activeLoad, operation))
                _activeLoad = null;
        }
    }

    private static void ValidateCharacters(GameId gameId, IReadOnlyList<Character> characters)
    {
        if (characters is null || characters.Any(character => character is null || character.GameId != gameId ||
            character.Id is null || character.Name is null || character.CharacterClass is null || character.League is null))
            throw new InvalidDataException($"Character data for {gameId} is invalid or belongs to another game.");
    }

    private void SetStatus(CharacterLoadingState state, string message)
    {
        State = state;
        StatusMessage = message;
    }
}
