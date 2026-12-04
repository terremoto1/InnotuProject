using System.Net.Http.Json;
using GestionCitasData.Models;
using Microsoft.Extensions.Options;
namespace GestionCitas.Helper;

public class ExternalApi
{
    public string Name { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string HeaderName { get; set; } = "X-Api-Key";
    /// <summary>Si es true, cada cita nueva se envía por POST a {BaseUrl}/citas.</summary>
    public bool NotificarCitas { get; set; }
}
public class ExternalApiOptions { public List<ExternalApi> Apis { get; set; } = new(); }

public interface IExternalApiClient
{
    Task<T?> GetAsync<T>(string api, string path, CancellationToken ct = default);
    Task<bool> PostAsync(string api, string path, object body, CancellationToken ct = default);
    Task NotificarCitaAsync(Cita cita, CancellationToken ct = default);
}

/// <summary>Consumo de APIs de otras aplicaciones. Se configuran en appsettings.json → ExternalApis.</summary>
public class ExternalApiClient : IExternalApiClient
{
    private readonly IHttpClientFactory _factory;
    private readonly ExternalApiOptions _opts;
    private readonly ILogger<ExternalApiClient> _log;

    public ExternalApiClient(IHttpClientFactory f, IOptions<ExternalApiOptions> o, ILogger<ExternalApiClient> l)
    { _factory = f; _opts = o.Value; _log = l; }

    private HttpClient? Crear(string api)
    {
        var cfg = _opts.Apis.FirstOrDefault(a => a.Name == api && !string.IsNullOrWhiteSpace(a.BaseUrl));
        if (cfg is null) return null;
        var c = _factory.CreateClient();
        c.BaseAddress = new Uri(cfg.BaseUrl.TrimEnd('/') + "/");
        c.Timeout = TimeSpan.FromSeconds(10);
        if (!string.IsNullOrEmpty(cfg.ApiKey)) c.DefaultRequestHeaders.Add(cfg.HeaderName, cfg.ApiKey);
        return c;
    }

    public async Task<T?> GetAsync<T>(string api, string path, CancellationToken ct = default)
    {
        var c = Crear(api); if (c is null) return default;
        try { return await c.GetFromJsonAsync<T>(path.TrimStart('/'), ct); }
        catch (Exception ex) { _log.LogWarning(ex, "Fallo GET {Api}/{Path}", api, path); return default; }
    }

    public async Task<bool> PostAsync(string api, string path, object body, CancellationToken ct = default)
    {
        var c = Crear(api); if (c is null) return false;
        try { return (await c.PostAsJsonAsync(path.TrimStart('/'), body, ct)).IsSuccessStatusCode; }
        catch (Exception ex) { _log.LogWarning(ex, "Fallo POST {Api}/{Path}", api, path); return false; }
    }

    public async Task NotificarCitaAsync(Cita cita, CancellationToken ct = default)
    {
        var payload = new { cita.Id, Fecha = cita.Fecha.ToString("yyyy-MM-dd"), Hora = cita.Hora.ToString("HH:mm"), cita.TramiteId, cita.Nombre, cita.Email };
        foreach (var a in _opts.Apis.Where(a => a.NotificarCitas))
            await PostAsync(a.Name, "citas", payload, ct); // un fallo aquí nunca bloquea la reserva
    }
}
