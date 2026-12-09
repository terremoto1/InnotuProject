using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GestionCitasClient;

/// <summary>Cliente de la API REST de GestionCitas. Es el único sitio donde viven las URLs.</summary>
public class ApiService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;

    public ApiService(HttpClient http)
    {
        _http = http;
    }

    // ── Núcleo ──

    private async Task<T?> SendAsync<T>(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        }

        using var response = await _http.SendAsync(request, ct);

        if (!response.IsSuccessStatusCode)
        {
            ApiError? error = null;
            try
            {
                error = await response.Content.ReadFromJsonAsync<ApiError>(Json, ct);
            }
            catch (JsonException)
            {
                // El cuerpo no era JSON (p. ej. un 429 sin contenido).
            }

            var mensaje = !string.IsNullOrWhiteSpace(error?.Error)
                ? error.Error
                : response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Inicia sesión para continuar.",
                    HttpStatusCode.Forbidden => "No tienes permiso para hacer esto.",
                    HttpStatusCode.TooManyRequests => "Demasiadas solicitudes. Espera unos minutos.",
                    _ => "No se pudo completar la acción. Inténtalo de nuevo."
                };
            throw new ApiException(response.StatusCode, mensaje);
        }

        // 204 sin contenido.
        if (response.StatusCode == HttpStatusCode.NoContent
            || response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        return await response.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    private static string Fecha(DateOnly f) => f.ToString("yyyy-MM-dd");

    // ── Trámites ──

    /// <param name="todos">true incluye los inactivos (solo admin).</param>
    public async Task<List<TramiteDto>> TramitesAsync(bool todos = false, CancellationToken ct = default)
        => await SendAsync<List<TramiteDto>>(HttpMethod.Get, "/api/tramites" + (todos ? "?todos=true" : ""), ct: ct) ?? new();

    public Task<TramiteDto?> CrearTramiteAsync(TramiteRequest tramite, CancellationToken ct = default)
        => SendAsync<TramiteDto>(HttpMethod.Post, "/api/tramites", tramite, ct);

    public Task<TramiteDto?> EditarTramiteAsync(int id, TramiteRequest tramite, CancellationToken ct = default)
        => SendAsync<TramiteDto>(HttpMethod.Put, $"/api/tramites/{id}", tramite, ct);

    public Task BorrarTramiteAsync(int id, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Delete, $"/api/tramites/{id}", ct: ct);

    // ── Horarios ──

    /// <summary>Franjas del día. Por defecto una franja con tramos de 15 minutos.</summary>
    public async Task<List<RangoDto>> RangosAsync(DateOnly fecha, CancellationToken ct = default)
        => await SendAsync<List<RangoDto>>(HttpMethod.Get, $"/api/horarios/{Fecha(fecha)}", ct: ct) ?? new();

    /// <summary>Solo admin. Una lista vacía cierra el día.</summary>
    public Task GuardarRangosAsync(DateOnly fecha, IEnumerable<RangoDto> rangos, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Put, $"/api/horarios/{Fecha(fecha)}", rangos.ToList(), ct);

    /// <summary>Días del mes (yyyy-MM-dd) con al menos un hueco libre.</summary>
    public async Task<List<string>> DiasAsync(int year, int month, int duracionMinutos = 1, CancellationToken ct = default)
        => await SendAsync<List<string>>(
               HttpMethod.Get,
               $"/api/horarios/disponibilidad?year={year}&month={month}&duracionMinutos={duracionMinutos}",
               ct: ct) ?? new();

    // ── Citas ──

    /// <summary>Todas las horas del día; Libre indica si la cita cabe con la duración del trámite.</summary>
    public async Task<List<SlotDto>> SlotsAsync(DateOnly fecha, int tramiteId, CancellationToken ct = default)
        => await SendAsync<List<SlotDto>>(
               HttpMethod.Get,
               $"/api/citas/disponibilidad?fecha={Fecha(fecha)}&tramiteId={tramiteId}",
               ct: ct) ?? new();

    public Task<ReservaResponse?> ReservarAsync(ReservaRequest cita, CancellationToken ct = default)
        => SendAsync<ReservaResponse>(HttpMethod.Post, "/api/citas", cita, ct);

    public async Task<List<CitaDto>> MisCitasAsync(CancellationToken ct = default)
        => await SendAsync<List<CitaDto>>(HttpMethod.Get, "/api/citas/mias", ct: ct) ?? new();

    /// <summary>Solo admin. Sin fecha devuelve todas las citas.</summary>
    public async Task<List<CitaDto>> CitasAsync(DateOnly? fecha = null, CancellationToken ct = default)
        => await SendAsync<List<CitaDto>>(
               HttpMethod.Get,
               "/api/citas" + (fecha.HasValue ? $"?fecha={Fecha(fecha.Value)}" : ""),
               ct: ct) ?? new();

    public Task CancelarAsync(int id, CancellationToken ct = default)
        => SendAsync<object>(HttpMethod.Delete, $"/api/citas/{id}", ct: ct);

    // ── Registro de eventos (admin) ──

    public async Task<List<EventoDto>> EventosAsync(string? tipo = null, CancellationToken ct = default)
        => await SendAsync<List<EventoDto>>(
               HttpMethod.Get,
               "/api/eventos" + (string.IsNullOrEmpty(tipo) ? "" : $"?tipo={Uri.EscapeDataString(tipo)}"),
               ct: ct) ?? new();

    public async Task<List<string>> TiposEventoAsync(CancellationToken ct = default)
        => await SendAsync<List<string>>(HttpMethod.Get, "/api/eventos/tipos", ct: ct) ?? new();
}
