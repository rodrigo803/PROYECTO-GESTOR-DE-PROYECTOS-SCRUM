using Dapper;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Services;

/// <summary>Chequeo de membresía de proyecto (tabla ProyectoMiembros), compartido por todos los
/// endpoints: PO, SM y Desarrollador solo ven y operan sobre los proyectos donde son miembros.</summary>
public static class MembresiaHelper
{
    public static async Task<bool> EsMiembroDeProyectoAsync(MySqlConnection conexion, int idProyecto, int idUsuario, MySqlTransaction? transaccion = null) =>
        await conexion.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM ProyectoMiembros WHERE IdProyecto = @IdProyecto AND IdUsuario = @IdUsuario;",
            new { IdProyecto = idProyecto, IdUsuario = idUsuario }, transaccion) > 0;
}
