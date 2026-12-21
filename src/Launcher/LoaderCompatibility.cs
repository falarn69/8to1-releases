using System.Collections.Frozen;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LauncherLab;

internal static partial class GameEngine
{
    // Exact Fabric Meta game IDs, including supported snapshots. No version-number guesses.
    private static volatile FrozenSet<string> FabricGames = BundledGames();
    private static readonly Lazy<Task> Refresh = new(RefreshFabricGames);
    internal static bool IsHistorical(string game) =>
        !string.IsNullOrEmpty(game) && Regex.IsMatch(game, @"\A(?:[ab]\d|c0\.|inf-|rd-)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static FrozenSet<string> BundledGames()
    {
        using var stream = typeof(GameEngine).Assembly.GetManifestResourceStream("FabricVersions.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .ToFrozenSet(StringComparer.Ordinal);
    }

    private sealed record FabricGame(string version);
    private static async Task RefreshFabricGames()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var games = await Http.GetFromJsonAsync<FabricGame[]>(
                "https://meta.fabricmc.net/v2/versions/game", timeout.Token).ConfigureAwait(false);
            if (games == null || !games.Any(g => g?.version == "1.21.1")) return;
            var ids = games.Select(g => g?.version).OfType<string>()
                .Where(id => id.Length is > 0 and <= 90 && !IsHistorical(id));
            // Keep previously supported installations usable if the response is incomplete.
            FabricGames = FabricGames.Concat(ids).ToFrozenSet(StringComparer.Ordinal);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or OperationCanceledException or IOException)
        {
            // The bundled list is available without a connection.
        }
    }

    internal static async Task<bool> SupportsAsync(string game, string kind, CancellationToken ct)
    {
        if (kind is "forge" or "neoforge" && !IsHistorical(game) && !Supports(game, kind))
            await RefreshLoaders().WaitAsync(ct).ConfigureAwait(false);
        if (kind == "fabric" && !IsHistorical(game) && !Supports(game, kind))
            await Refresh.Value.WaitAsync(ct).ConfigureAwait(false);
        return Supports(game, kind);
    }
}
