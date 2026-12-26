using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace LauncherLab;

// Only the short user code goes to the UI. The device credential never leaves this service.
public sealed class DeviceLogin
{
    [JsonIgnore, DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public required string UserCode
    {
        get; init;
    }
    public required Uri VerificationUri
    {
        get; init;
    }
    public required DateTimeOffset ExpiresAt
    {
        get; init;
    }
}

public sealed class MinecraftSession
{
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string? token;

    internal MinecraftSession(string username, Guid uuid, string xuid, string clientId,
        string accessToken, DateTimeOffset expiresAt)
    {
        Username = username;
        Uuid = uuid.ToString("N");
        Xuid = xuid;
        ClientId = clientId;
        token = accessToken;
        ExpiresAt = expiresAt;
    }

    public string Username
    {
        get;
    }
    public string Uuid
    {
        get;
    }
    public string Xuid
    {
        get;
    }
    public string ClientId
    {
        get;
    }
    public DateTimeOffset ExpiresAt
    {
        get;
    }
    public bool IsValid => Volatile.Read(ref token) != null && DateTimeOffset.UtcNow.AddSeconds(60) < ExpiresAt;

    [JsonIgnore, DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public string AccessToken => IsValid && Volatile.Read(ref token) is string value
        ? value : throw new InvalidOperationException("Сеанс завершён. Войдите в Microsoft ещё раз.");

    internal void Forget() => Interlocked.Exchange(ref token, null);
}

/// <summary>
/// Microsoft consumer device flow for an approved 8to1 public client. Registration:
/// https://aka.ms/mce-reviewappid . Never request a client secret or offline_access.
/// Each session lives only in this process. No password, refresh token or disk cache.
/// </summary>
public sealed class AccountService
{
    private const string Microsoft = "https://login.microsoftonline.com/consumers/oauth2/v2.0/";
    private const string Xbox = "https://user.auth.xboxlive.com/user/authenticate";
    private const string Xsts = "https://xsts.auth.xboxlive.com/xsts/authorize";
    private const string Minecraft = "https://api.minecraftservices.com/";
    private const string Login = Minecraft + "authentication/login_with_xbox";
    private const string Licences = Minecraft + "entitlements/mcstore";
    private const string Profile = Minecraft + "minecraft/profile";
    private const string InvalidReply = "Сервис входа прислал неполный ответ. Повторите вход позже.";

    // Redirects must never carry any login request to another origin.
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 1024 * 1024
    };
    private readonly object gate = new();
    private CancellationTokenSource? active;
    private MinecraftSession? session;
    public string ClientId
    {
        get;
    }
    public bool IsConfigured => ClientId.Length != 0;
    public MinecraftSession? Current
    {
        get
        {
            lock (gate)
                return session is { IsValid: true } ? session : null;
        }
    }

    public AccountService(string? clientId = null)
    {
        var metadata = typeof(AccountService).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "MinecraftClientId")?.Value;
        ClientId = "";
        foreach (var value in new[] { clientId, metadata, Environment.GetEnvironmentVariable("EIGHTTOONE_CLIENT_ID") })
        {
            if (!Guid.TryParse(value, out var guid) || guid == Guid.Empty)
                continue;
            ClientId = guid.ToString("D");
            break;
        }
    }

    public void SignOut()
    {
        lock (gate)
        {
            session?.Forget();
            session = null;
            active?.Cancel();
        }
    }

    public async Task<MinecraftSession> SignInAsync(
        Action<DeviceLogin> present, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(present);
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsConfigured)
            throw new InvalidOperationException("Для входа нужен зарегистрированный Microsoft Client ID лаунчера 8to1.");

        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        lock (gate)
        {
            if (active != null)
                throw new InvalidOperationException("Вход в Microsoft уже выполняется.");
            active = attempt;
        }
        try
        {
            var ct = attempt.Token;
            var access = await AuthorizeMicrosoftAsync(present, ct);
            var verified = await VerifyMinecraftAsync(access, ct);
            lock (gate)
            {
                ct.ThrowIfCancellationRequested();
                session?.Forget();
                session = verified;
                return verified;
            }
        }
        catch (OperationCanceledException) when (!attempt.IsCancellationRequested)
        {
            throw new InvalidOperationException("Сервис входа не ответил вовремя. Повторите попытку.");
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("Не удалось связаться с сервисом входа. Проверьте подключение к интернету.");
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(InvalidReply);
        }
        finally
        {
            lock (gate)
                active = null;
        }
    }

    private async Task<string> AuthorizeMicrosoftAsync(Action<DeviceLogin> present, CancellationToken ct)
    {
        const string expired = "Срок действия кода истёк. Запросите новый код.";
        var device = await RequestAsync(Microsoft + "devicecode?mkt=ru-RU", ct,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = ClientId,
                ["scope"] = "XboxLive.signin"
            }));

        var uri = Text(device, "verification_uri");
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var link) || link.Scheme != "https"
            || !link.IsDefaultPort || link.UserInfo.Length != 0 || link.Query.Length != 0 || link.Fragment.Length != 0
            || link.Host is not ("www.microsoft.com" or "microsoft.com")
            || link.AbsolutePath.TrimEnd('/') is not ("/devicelogin" or "/link"))
            throw new InvalidOperationException(InvalidReply);

        string code = Text(device, "user_code"), credential = Text(device, "device_code");
        if (code.Length > 32 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'))
            throw new InvalidOperationException(InvalidReply);
        int lifetime = Duration(device, "expires_in", 3600);
        int interval = device.TryGetProperty("interval", out _) ? Duration(device, "interval", lifetime) : 5;
        using var window = CancellationTokenSource.CreateLinkedTokenSource(ct);
        window.CancelAfter(TimeSpan.FromSeconds(lifetime));
        ct.ThrowIfCancellationRequested();
        // Keep the initiating WPF SynchronizationContext through this callback.
        present(new DeviceLogin { UserCode = code, VerificationUri = link, ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(lifetime) });
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(interval), window.Token);
                var response = await RequestAsync(Microsoft + "token", window.Token,
                    new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["client_id"] = ClientId,
                        ["device_code"] = credential,
                        ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code"
                    }));
                switch (OptionalText(response, "error"))
                {
                    case "authorization_pending":
                        continue;
                    case "slow_down":
                        interval += 5;
                        continue;
                    case "authorization_declined" or "access_denied":
                        throw new InvalidOperationException("Вход отклонён в Microsoft.");
                    case "expired_token" or "bad_verification_code":
                        throw new InvalidOperationException(expired);
                    case "":
                        return Text(response, "access_token");
                    default:
                        throw new InvalidOperationException("Microsoft не подтвердил вход. Проверьте регистрацию приложения.");
                }
            }
        }
        catch (OperationCanceledException) when (window.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new InvalidOperationException(expired);
        }
    }

    private async Task<MinecraftSession> VerifyMinecraftAsync(string access, CancellationToken ct)
    {
        var xbox = await RequestAsync(Xbox, ct, Body(new
        {
            Properties = new
            {
                AuthMethod = "RPS",
                SiteName = "user.auth.xboxlive.com",
                RpsTicket = "d=" + access
            },
            RelyingParty = "http://auth.xboxlive.com",
            TokenType = "JWT"
        }));
        var xsts = await RequestAsync(Xsts, ct, Body(new
        {
            Properties = new
            {
                SandboxId = "RETAIL",
                UserTokens = new[] { Text(xbox, "Token") }
            },
            RelyingParty = "rp://api.minecraftservices.com/",
            TokenType = "JWT"
        }));
        if (!xsts.TryGetProperty("DisplayClaims", out var claims) || claims.ValueKind != JsonValueKind.Object
            || !claims.TryGetProperty("xui", out var users) || users.ValueKind != JsonValueKind.Array
            || users.GetArrayLength() != 1)
            throw new InvalidOperationException(InvalidReply);

        var hash = Text(users[0], "uhs");
        string xid = OptionalText(users[0], "xid");
        if (xid.Length > 20 || !xid.All(char.IsAsciiDigit))
            xid = "";
        var issued = DateTimeOffset.UtcNow;
        var minecraft = await RequestAsync(Login, ct, Body(new
        {
            identityToken = "XBL3.0 x=" + hash + ";" + Text(xsts, "Token")
        }));
        string token = Text(minecraft, "access_token");
        var expires = issued.AddSeconds(Duration(minecraft, "expires_in", 604800));
        if (expires <= issued.AddSeconds(60) || token.Any(char.IsWhiteSpace))
            throw new InvalidOperationException(InvalidReply);

        // Check the Java entitlement, not Bedrock, cosmetic items, or merely an Xbox identity.
        var licences = await RequestAsync(Licences, ct, bearer: token);
        if (!licences.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException(InvalidReply);
        if (!items.EnumerateArray().Any(i => OptionalText(i, "name") is "game_minecraft" or "product_minecraft"))
            throw new InvalidOperationException("Minecraft не подтвердил право на Java Edition. Проверьте аккаунт и подписку в официальном лаунчере.");

        var profile = await RequestAsync(Profile, ct, bearer: token);
        var name = Text(profile, "name");
        if (!Guid.TryParse(Text(profile, "id"), out var uuid) || uuid == Guid.Empty
            || name.Length > 16 || !name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            throw new InvalidOperationException(InvalidReply);
        return new MinecraftSession(name, uuid, xid, ClientId, token, expires);
    }

    private static StringContent Body(object value) =>
        new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");

    private static string OptionalText(JsonElement obj, string key) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String
        ? v.GetString() ?? "" : "";

    private static string Text(JsonElement obj, string key) =>
        OptionalText(obj, key) is { Length: > 0 } value ? value : throw new InvalidOperationException(InvalidReply);

    private static int Duration(JsonElement obj, string key, int max) =>
        obj.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number &&
        v.TryGetInt32(out int n) && n > 0 && n <= max ? n : throw new InvalidOperationException(InvalidReply);

    private static async Task<JsonElement> RequestAsync(string url, CancellationToken ct,
        HttpContent? body = null, string? bearer = null)
    {
        using var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, url) { Content = body };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd("8to1-Launcher/0.12.8");
        if (url is Xbox or Xsts)
            request.Headers.Add("x-xbl-contract-version", "1");
        if (bearer != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var response = await Client.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new InvalidOperationException("Слишком много попыток. Подождите несколько минут.");
        if (!response.IsSuccessStatusCode)
        {
            if (url == Login && response.StatusCode == HttpStatusCode.Forbidden)
                throw new InvalidOperationException("Minecraft отклонил запрос 8to1. Проверьте допуск Client ID к Minecraft Java API.");
            if (url == Profile && response.StatusCode == HttpStatusCode.NotFound)
                throw new InvalidOperationException("Профиль Java Edition не найден. Создайте его в официальном лаунчере.");
            if (url is Xbox or Xsts)
            {
                using var details = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
                string code = details.RootElement.ValueKind == JsonValueKind.Object
                    && details.RootElement.TryGetProperty("XErr", out var err) ? err.ToString() : "";
                throw new InvalidOperationException(code switch
                {
                    "2148916233" => "Сначала создайте профиль Xbox для этого аккаунта Microsoft.",
                    "2148916235" => "Служба Xbox недоступна для региона аккаунта.",
                    "2148916236" or "2148916237" or "2148916238" =>
                        "Для входа требуется подтверждение взрослого. Попросите родителя проверить настройки семьи Microsoft.",
                    _ => "Xbox не подтвердил вход. Проверьте состояние профиля Xbox."
                });
            }
            if (url != Microsoft + "token" || response.StatusCode != HttpStatusCode.BadRequest)
                throw new InvalidOperationException(url.StartsWith(Microsoft, StringComparison.Ordinal)
                    ? "Microsoft отклонил запрос. Проверьте Client ID и разрешение входа для публичных приложений."
                    : $"Сервис Minecraft не подтвердил вход (HTTP {(int)response.StatusCode}).");
        }

        using var data = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
        if (data.RootElement.ValueKind != JsonValueKind.Object ||
            (!response.IsSuccessStatusCode && OptionalText(data.RootElement, "error") == ""))
            throw new InvalidOperationException(InvalidReply);
        return data.RootElement.Clone();
    }
}

