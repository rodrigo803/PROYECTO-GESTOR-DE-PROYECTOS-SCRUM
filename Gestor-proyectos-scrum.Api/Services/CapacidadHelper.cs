using Dapper;
using Gestor_proyectos_scrum.Api.Models;
using MySqlConnector;

namespace Gestor_proyectos_scrum.Api.Services;

/// <summary>
/// Fase 3: capacidad automática de Sprint de un proyecto, calculada como la suma de
/// CapacidadPuntosSprint de sus miembros Desarrollador. La usan SprintsEndpoints (al crear
/// un Sprint) y ProyectosEndpoints (proyección de entrega y pantalla de capacidad).
/// </summary>
public static class CapacidadHelper
{
    public static async Task<CapacidadProyectoDto> ObtenerCapacidadAsync(
        MySqlConnection conexion, int idProyecto, MySqlTransaction? transaccion = null)
    {
        var duracionSprintDias = await conexion.ExecuteScalarAsync<int>(
            "SELECT DuracionSprintDias FROM Proyectos WHERE IdProyecto = @IdProyecto;",
            new { IdProyecto = idProyecto }, transaccion);

        var desarrolladores = (await conexion.QueryAsync<CapacidadDesarrolladorDto>(@"
            SELECT pm.IdUsuario, CONCAT(u.Nombre, ' ', u.Apellidos) AS NombreCompleto, pm.CapacidadPuntosSprint
            FROM ProyectoMiembros pm
            JOIN Usuarios u ON u.IdUsuario = pm.IdUsuario
            WHERE pm.IdProyecto = @IdProyecto AND pm.RolProyecto = 'Desarrollador'
            ORDER BY u.Nombre, u.Apellidos;",
            new { IdProyecto = idProyecto }, transaccion)).ToList();

        return new CapacidadProyectoDto
        {
            DuracionSprintDias = duracionSprintDias,
            CapacidadTotal = desarrolladores.Sum(d => d.CapacidadPuntosSprint),
            Desarrolladores = desarrolladores
        };
    }
}
