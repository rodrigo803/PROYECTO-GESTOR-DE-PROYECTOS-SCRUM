using Gestor_proyectos_scrum.Models;

namespace Gestor_proyectos_scrum.Services;

/// <summary>Fase 7 (Parte A): métodos de ScrumApiClient para microtareas.</summary>
public partial class ScrumApiClient
{
    public Task<ApiResult<MicrotareasTareaItem>> ObtenerMicrotareasAsync(int idTarea) =>
        EnviarAsync<MicrotareasTareaItem>(HttpMethod.Get, $"api/tareas/{idTarea}/microtareas");

    public Task<ApiResult<ApiMessageDto>> CrearMicrotareaAsync(int idTarea, string descripcion, DateTime fecha, decimal horas) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/tareas/{idTarea}/microtareas",
            new { Descripcion = descripcion, Fecha = fecha, Horas = horas });

    public Task<ApiResult<ApiMessageDto>> EditarMicrotareaAsync(int id, string descripcion, DateTime fecha, decimal horas) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Put, $"api/microtareas/{id}",
            new { Descripcion = descripcion, Fecha = fecha, Horas = horas });

    public Task<ApiResult<ApiMessageDto>> CompletarMicrotareaAsync(int id) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Post, $"api/microtareas/{id}/completar");

    public Task<ApiResult<ApiMessageDto>> EliminarMicrotareaAsync(int id) =>
        EnviarAsync<ApiMessageDto>(HttpMethod.Delete, $"api/microtareas/{id}");
}
