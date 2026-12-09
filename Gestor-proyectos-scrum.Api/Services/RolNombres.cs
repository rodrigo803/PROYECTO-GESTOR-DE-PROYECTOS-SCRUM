namespace Gestor_proyectos_scrum.Api.Services;

/// <summary>Nombres de rol exactamente como están en la tabla Roles, para no repetir el texto
/// en cada RequireRoles() de los endpoints.</summary>
public static class RolNombres
{
    public const string Administrador = "Administrador";
    public const string ProductOwner = "Product Owner";
    public const string ScrumMaster = "Scrum Master";
    public const string Desarrollador = "Desarrollador";
}
