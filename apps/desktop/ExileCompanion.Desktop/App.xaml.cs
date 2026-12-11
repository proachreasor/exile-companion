using ExileCompanion.Desktop.Models;
using ExileCompanion.Desktop.Repositories;
using ExileCompanion.Desktop.Services;
using ExileCompanion.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;

namespace ExileCompanion.Desktop
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;
        private readonly CancellationTokenSource _shutdown = new();
        private ISettingsService? _settingsService;
        private AppSettings _settings = AppSettings.Default;

        // WPF requires an async void startup override; all asynchronous failures are observed below.
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _settingsService = new JsonSettingsService();
            _settings = await _settingsService.LoadAsync(_shutdown.Token);

            var services = new ServiceCollection();
            services.AddSingleton(_settingsService);

            services.AddHttpClient("CharacterApi", client =>
            {
                client.BaseAddress = new Uri(_settings.ApiBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(15);
            });

            services.AddHttpClient<PassiveTreeService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("ExileCompanion/1.0");
            });

            // Shared application data
            services.AddSingleton<CharacterService>();
            services.AddSingleton<ICharacterCache, JsonCharacterCache>();
            services.AddSingleton<CharacterLoadingService>();
            services.AddSingleton<FavoritesService>();

            // ViewModels
            services.AddSingleton<DashboardViewModel>();
            services.AddSingleton<CharactersViewModel>();
            services.AddSingleton<CharacterDetailViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<PassiveTreeViewModel>();
            services.AddSingleton<MainViewModel>();

            // Main application window
            services.AddSingleton<MainWindow>();

            // Register the repository BEFORE building the provider
            services.AddSingleton<ICharacterRepository>(provider =>
            {
                if (_settings.DataSource == DataSourceMode.Live)
                {
                    var factory = provider.GetRequiredService<IHttpClientFactory>();
                    var httpClient = factory.CreateClient("CharacterApi");

                    return new RestCharacterRepository(httpClient);
                }

                string filePath = Path.Combine(
                    AppContext.BaseDirectory,
                    "character-fixtures.json");
                string detailsPath = Path.Combine(AppContext.BaseDirectory, "poe2-character-details.json");

                return new LocalCharacterRepository(filePath, detailsPath);
            });

            // Build the container after all registrations
            _serviceProvider = services.BuildServiceProvider();

            var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
            var detailViewModel = _serviceProvider.GetRequiredService<CharacterDetailViewModel>();
            detailViewModel.FavoritesReady = false;
            bool gameChanged = mainViewModel.SelectedGame != _settings.SelectedGame;
            mainViewModel.SelectedGame = _settings.SelectedGame;
            mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            mainWindow.Show();

            try
            {
                // Changing the selection already starts a load, so only load explicitly when it did not change.
                await Task.WhenAll(
                    gameChanged
                        ? Task.CompletedTask
                        : mainViewModel.LoadSelectedGameAsync(_shutdown.Token),
                    LoadFavoritesAsync(mainViewModel, detailViewModel));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Startup loading failed: {ex}");
                mainViewModel.FavoritesLoadingError = $"Startup loading failed: {ex.Message}";
            }
        }

        private async void OnMainViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(MainViewModel.SelectedGame) || sender is not MainViewModel viewModel)
                return;

            try
            {
                // Reload first so values saved from the settings page are not overwritten.
                var current = await _settingsService!.LoadAsync(_shutdown.Token);
                await _settingsService.SaveAsync(
                    current with { SelectedGame = viewModel.SelectedGame },
                    _shutdown.Token);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Saving settings failed: {ex}");
            }
        }

        private async Task LoadFavoritesAsync(MainViewModel mainViewModel, CharacterDetailViewModel detailViewModel)
        {
            try
            {
                var provider = _serviceProvider!;
                var favorites = provider.GetRequiredService<FavoritesService>();
                var repository = provider.GetRequiredService<ICharacterRepository>();
                await favorites.LoadAsync(repository);
                detailViewModel.FavoritesReady = true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Favorites initialization failed: {ex}");
                mainViewModel.FavoritesLoadingError = $"Favorites unavailable: {ex.Message}";
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _shutdown.Cancel();
            _serviceProvider?.GetRequiredService<CharacterLoadingService>().Cancel();
            _serviceProvider?.Dispose();
            _shutdown.Dispose();
            base.OnExit(e);
        }


    }

}
