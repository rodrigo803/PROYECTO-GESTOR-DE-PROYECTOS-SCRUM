using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>Fase 6 (Parte B): métodos de ScrumApiClient para consumir /api/avance.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<List<SprintOpcion>>> ObtenerSprintsConAvanceAsync(int idProyecto) =>
        EnviarAsync<List<SprintOpcion>>(HttpMethod.Get, $"api/avance/proyectos/{idProyecto}/sprints");

    public Task<ApiResult<AvanceSprintItem>> ObtenerAvanceSprintAsync(int idSprint) =>
        EnviarAsync<AvanceSprintItem>(HttpMethod.Get, $"api/avance/sprints/{idSprint}");
}
