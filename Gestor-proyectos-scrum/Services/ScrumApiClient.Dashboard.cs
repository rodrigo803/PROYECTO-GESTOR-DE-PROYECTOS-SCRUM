using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>HU-10: métodos de ScrumApiClient para consumir /api/dashboard.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<DashboardResumenViewModel>> ObtenerDashboardProyectoAsync(int idProyecto, int? idSprint = null)
    {
        var url = $"api/dashboard/proyectos/{idProyecto}";
        if (idSprint.HasValue && idSprint.Value > 0)
        {
            url += $"?idSprint={idSprint.Value}";
        }

        return EnviarAsync<DashboardResumenViewModel>(HttpMethod.Get, url);
    }
}
