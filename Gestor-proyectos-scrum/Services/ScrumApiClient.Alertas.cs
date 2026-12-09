using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>Fase 8: métodos de ScrumApiClient para /api/alertas.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<AlertasViewModel>> ObtenerAlertasAsync(int idProyecto) =>
        EnviarAsync<AlertasViewModel>(HttpMethod.Get, $"api/alertas/proyectos/{idProyecto}");

    public Task<ApiResult<EditarParametrosAlertaViewModel>> ObtenerParametrosAlertaAsync(int idProyecto) =>
        EnviarAsync<EditarParametrosAlertaViewModel>(HttpMethod.Get, $"api/alertas/proyectos/{idProyecto}/parametros");

    public Task<ApiResult<ApiMessageDto>> EditarParametrosAlertaAsync(int idProyecto, int diasAnticipacionVencimiento, int diasImpedimentoSinResolver) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/alertas/proyectos/{idProyecto}/parametros",
            new { DiasAnticipacionVencimiento = diasAnticipacionVencimiento, DiasImpedimentoSinResolver = diasImpedimentoSinResolver });
}
