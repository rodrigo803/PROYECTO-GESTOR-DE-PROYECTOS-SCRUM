namespace Gestor_proyectos_scrum.Services;

/// <summary>
/// HU-06: proyecto que el usuario eligió en el Dashboard para trabajar ("proyecto activo").
/// Vive en la sesión del navegador (ver Program.cs, AddSession/UseSession) y se restaura además
/// desde Usuarios.IdUltimoProyecto al iniciar sesión (ver AccesoController). Backlog, Sprints,
/// Planificación, Tareas y Mis Tareas lo usan en vez de pedir el proyecto en cada pantalla.
/// </summary>
public class ProyectoActivoService
{
    private const string ClaveSesion = "IdProyectoActivo";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public ProyectoActivoService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? IdProyecto => _httpContextAccessor.HttpContext?.Session.GetInt32(ClaveSesion);

    public void Establecer(int idProyecto) =>
        _httpContextAccessor.HttpContext?.Session.SetInt32(ClaveSesion, idProyecto);

    public void Limpiar() =>
        _httpContextAccessor.HttpContext?.Session.Remove(ClaveSesion);
}
