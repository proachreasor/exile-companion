# Exile Companion

Exile Companion is a companion app for Path of Exile 1 and Path of Exile 2. The repository contains a Windows desktop app and a TypeScript web/API workspace. Character data is currently provided by local fixtures.

## Applications

- **Desktop** (`apps/desktop`): a WPF app with a character dashboard, searchable and sortable character list, character details, and persistent favorites. It loads bundled fixtures by default; a REST-backed repository is also included. The sidebar also has a Stash placeholder, a PoE2 passive-tree viewer and a Settings page.
- **Web** (`apps/web`): a React app served by Vite.
- **API** (`apps/api`): an Express API with health and character endpoints for both games. Its current providers serve the shared mock character data.

The web app proxies `/api` requests to the API during development. The API listens on port `3001` by default, and the web app is available at <http://localhost:5173>.

## Requirements

- Node.js 20.19+ or 22.12+
- npm 10 or later
- Windows and the .NET 10 SDK to build or run the WPF desktop app

## Web and API

Install workspace dependencies from the repository root:

```sh
npm install
```

Start the web app and API together:

```sh
npm run dev
```

To start only the API:

```sh
npm run dev:api
```

The API health check is at <http://localhost:3001/api/health>. Character endpoints include:

- `GET /api/games/poe1/characters`
- `GET /api/games/poe1/characters/:characterId`
- `GET /api/games/poe2/characters`
- `GET /api/games/poe2/characters/:characterId`

## Desktop

Run the app from the repository root:

```sh
dotnet run --project apps/desktop/ExileCompanion.Desktop/ExileCompanion.Desktop.csproj
```

The desktop app caches character results per game in `%LOCALAPPDATA%\ExileCompanion\Cache`. It displays cached data while refreshing and retains it if the configured repository is unavailable. The bundled fixture repository remains the default. The cache is shared between providers, so after changing providers it can temporarily display results from the previous provider. A cache write failure is reported without discarding the retrieved characters. Legacy favorites migration still requires the configured repository to be available.

In fixture mode, PoE2 character details include synthetic equipment, skills, socketed supports and passive hashes. These are sample data, not a live account or verified character build. The separate desktop fixture uses a subset of the documented GGG character-detail response format; missing detail fields remain unavailable. The REST repository is unchanged and does not currently fetch these details.

### Passive tree

Select PoE2 and open Trees to download the latest published [GGG passive-tree export](https://github.com/grindinggear/poe2-skilltree-export). Drag to pan, scroll to zoom, and click a node for its details. Refresh downloads the export again. Internet access is required; the loaded tree remains available for the current session if a refresh fails. Ascendancies appear as separate clusters at their exported positions, without lines connecting them to the main tree. This is a schematic view with simplified connections, not an in-game replica; character allocations, artwork, PoE1 and atlas trees are not yet supported.

### Settings

The Settings page edits the data source (`Fixture` or `Live`), the API URL (default `http://localhost:3001/`) and the league (default `Standard`). `Live` uses the REST repository, so the API must be running. Settings are saved to `%LOCALAPPDATA%\ExileCompanion\settings.json` and are read once at startup, so restart the app after saving. The selected game is also saved there whenever you switch games. A missing, invalid or corrupt file falls back to the defaults.

### Desktop tests

Run the desktop tests with:

```sh
dotnet test apps/desktop/ExileCompanion.Desktop.Tests/ExileCompanion.Desktop.Tests.csproj
```

## Validate the web and API

Run these commands from the repository root:

```sh
npm run typecheck
npm test
npm run build
```

The npm workspaces are `apps/web`, `apps/api`, `packages/contracts`, and `packages/character-data`. The contracts and shared sample characters are maintained in the `packages` directory.
