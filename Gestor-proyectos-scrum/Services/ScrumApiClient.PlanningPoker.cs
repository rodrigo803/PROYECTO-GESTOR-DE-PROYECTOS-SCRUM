using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>Fase 5b: métodos de ScrumApiClient para consumir /api/planning-poker.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<List<SesionPokerItem>>> ObtenerSesionesPokerAsync(int idProyecto, string? estado = null, int? idHistoria = null, int? idReunion = null)
    {
        var query = new List<string> { $"idProyecto={idProyecto}" };
        if (!string.IsNullOrWhiteSpace(estado)) query.Add($"estado={Uri.EscapeDataString(estado.Trim())}");
        if (idHistoria.HasValue && idHistoria > 0) query.Add($"idHistoria={idHistoria}");
        if (idReunion.HasValue && idReunion > 0) query.Add($"idReunion={idReunion}");

        return EnviarAsync<List<SesionPokerItem>>(HttpMethod.Get, "api/planning-poker?" + string.Join("&", query));
    }

    public Task<ApiResult<List<HistoriaElegiblePokerItem>>> ObtenerHistoriasElegiblesPokerAsync(int idProyecto) =>
        EnviarAsync<List<HistoriaElegiblePokerItem>>(HttpMethod.Get, $"api/planning-poker/historias-elegibles?idProyecto={idProyecto}");

    public Task<ApiResult<SesionPokerDetalleApiDto>> ObtenerSesionPokerDetalleAsync(int id) =>
        EnviarAsync<SesionPokerDetalleApiDto>(HttpMethod.Get, $"api/planning-poker/{id}");

    public Task<ApiResult<ApiMessageDto>> AbrirSesionPokerAsync(int idHistoria, int? idReunion) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, "api/planning-poker", new { IdHistoria = idHistoria, IdReunion = idReunion });

    public Task<ApiResult<ApiMessageDto>> VotarPokerAsync(int id, string valor) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/planning-poker/{id}/votar", new { Valor = valor });

    public Task<ApiResult<ApiMessageDto>> RevelarPokerAsync(int id) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/planning-poker/{id}/revelar");

    public Task<ApiResult<ApiMessageDto>> NuevaRondaPokerAsync(int id) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/planning-poker/{id}/nueva-ronda");

    public Task<ApiResult<ApiMessageDto>> CerrarSesionPokerAsync(int id, int estimacionFinal, string nota) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/planning-poker/{id}/cerrar", new { EstimacionFinal = estimacionFinal, Nota = nota });
}
