using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>Fase 5a: métodos de ScrumApiClient para consumir /api/reuniones.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<List<ReunionItem>>> ObtenerReunionesAsync(int idProyecto, string? estado = null, string? tipo = null)
    {
        var query = new List<string> { $"idProyecto={idProyecto}" };
        if (!string.IsNullOrWhiteSpace(estado)) query.Add($"estado={Uri.EscapeDataString(estado.Trim())}");
        if (!string.IsNullOrWhiteSpace(tipo)) query.Add($"tipo={Uri.EscapeDataString(tipo.Trim())}");

        return EnviarAsync<List<ReunionItem>>(HttpMethod.Get, "api/reuniones?" + string.Join("&", query));
    }

    public Task<ApiResult<ReunionDetalleApiDto>> ObtenerReunionDetalleAsync(int id) =>
        EnviarAsync<ReunionDetalleApiDto>(HttpMethod.Get, $"api/reuniones/{id}");

    public Task<ApiResult<ApiMessageDto>> CrearReunionAsync(object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, "api/reuniones", payload);

    public Task<ApiResult<ApiMessageDto>> EditarReunionAsync(int id, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/reuniones/{id}", payload);

    public Task<ApiResult<ApiMessageDto>> CancelarReunionAsync(int id) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{id}/cancelar");

    public Task<ApiResult<ApiMessageDto>> RealizarReunionAsync(int id, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{id}/realizar", payload);

    public Task<ApiResult<List<CriterioPendienteItem>>> ObtenerCriteriosPendientesAsync(int idReunion) =>
        EnviarAsync<List<CriterioPendienteItem>>(HttpMethod.Get, $"api/reuniones/{idReunion}/criterios-pendientes");

    public Task<ApiResult<ApiMessageDto>> AprobarCriterioAsync(int idReunion, int idCriterio, string? comentario) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/criterios/{idCriterio}/aprobar", new { Comentario = comentario });

    public Task<ApiResult<ApiMessageDto>> RechazarCriterioAsync(int idReunion, int idCriterio, string comentario) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/criterios/{idCriterio}/rechazar", new { Comentario = comentario });

    // ---------- Entrega final: Daily Scrum, Sprint Review y Acuerdos ----------

    public Task<ApiResult<ApiMessageDto>> RegistrarEvidenciaDiariaAsync(int idReunion, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/evidencia-diaria", payload);

    public Task<ApiResult<ApiMessageDto>> RetroalimentarHistoriaAsync(int idReunion, int idHistoria, string resultado, string? comentario) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/historias/{idHistoria}/retroalimentar",
            new { Resultado = resultado, Comentario = comentario });

    public Task<ApiResult<ApiMessageDto>> CrearAcuerdoAsync(int idReunion, object payload) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/acuerdos", payload);

    public Task<ApiResult<ApiMessageDto>> CumplirAcuerdoAsync(int idReunion, int idAcuerdo) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/reuniones/{idReunion}/acuerdos/{idAcuerdo}/cumplir");
}
