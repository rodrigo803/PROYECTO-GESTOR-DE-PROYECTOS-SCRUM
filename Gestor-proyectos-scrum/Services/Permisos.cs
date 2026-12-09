namespace Gestor_proyectos_scrum.Services;

/// <summary>
/// Matriz de permisos por rol, en un solo lugar. La usan los sidebars (qué enlaces
/// mostrar), las vistas (qué botones mostrar) y los controllers (qué pueden abrir o
/// ejecutar), vía los "Roles = Permisos.X" de [Authorize] y los métodos de UsuarioActual.
/// Los campos son const string porque [Authorize(Roles = ...)] exige una constante de
/// compilación; son listas separadas por coma, el formato que ASP.NET Core espera ahí.
/// </summary>
public static class Permisos
{
    public const string Administrador = "Administrador";
    public const string ProductOwner = "Product Owner";
    public const string ScrumMaster = "Scrum Master";
    public const string Desarrollador = "Desarrollador";

    /// <summary>Roles que usan la vista administrativa (_Layout). Desarrollador usa solo _LayoutCliente.</summary>
    public const string VistaAdministrativa = Administrador + "," + ProductOwner + "," + ScrumMaster;
    public const string VistaCliente = Desarrollador;

    // Usuarios: solo Administrador (ver y gestionar). Es la única gestión que le queda al Admin;
    // el resto de los módulos los gestionan PO/SM (ver el detalle de cada permiso más abajo).
    public const string UsuariosAcceso = Administrador;

    // Proyectos: el Product Owner los crea y edita; SM solo ve los suyos. El Administrador no entra aquí.
    public const string ProyectosVer = ProductOwner + "," + ScrumMaster;
    public const string ProyectosGestionar = ProductOwner;

    // Fase 3: capacidad de Sprint (CapacidadPuntosSprint por desarrollador) y DuracionSprintDias del
    // proyecto las puede editar también el Scrum Master, a diferencia de ProyectosGestionar (solo PO).
    public const string ProyectosCapacidad = ProductOwner + "," + ScrumMaster;

    // Product Backlog: el Product Owner gestiona; SM solo ve.
    public const string BacklogVer = ProductOwner + "," + ScrumMaster;
    public const string BacklogGestionar = ProductOwner;

    // Sprints: el Scrum Master gestiona; PO solo ve.
    public const string SprintsVer = ProductOwner + "," + ScrumMaster;
    public const string SprintsGestionar = ScrumMaster;

    // Planificación: PO y SM planifican (comprometer/quitar/regresar/replanificar);
    // aceptar/rechazar historias solo el Product Owner.
    public const string PlanificacionVer = ProductOwner + "," + ScrumMaster;
    public const string PlanificacionPlanificar = ProductOwner + "," + ScrumMaster;
    public const string PlanificacionAprobar = ProductOwner;

    // Tareas: el Scrum Master gestiona y asigna; PO solo ve.
    public const string TareasVer = ProductOwner + "," + ScrumMaster;
    public const string TareasGestionar = ScrumMaster;

    // Tablero, Retrospectiva: PO y SM (sin distinción ver/gestionar).
    // Los controllers de Tablero/Retrospectiva son de Proyecto Final y todavía no existen.
    public const string TableroAcceso = ProductOwner + "," + ScrumMaster;
    public const string RetrospectivasAcceso = ProductOwner + "," + ScrumMaster;

    // Fase 4a: Impedimentos (HU-09). El Scrum Master prioriza, asigna responsable, marca "llevar a
    // reunión" y resuelve; el Product Owner solo ve la lista. Reportar un impedimento nuevo lo puede
    // hacer cualquier miembro del proyecto (PO, SM o Desarrollador), por eso ImpedimentosReportar
    // es aparte y no sigue el patrón Ver/Gestionar de los demás módulos.
    public const string ImpedimentosVer = ProductOwner + "," + ScrumMaster;
    public const string ImpedimentosGestionar = ScrumMaster;
    public const string ImpedimentosReportar = ProductOwner + "," + ScrumMaster + "," + Desarrollador;

    // Entrega final: vista cliente del Desarrollador ("Mis Impedimentos"); comentar no es por rol,
    // se valida por relación (reportó / responsable / Scrum Master) en la API.
    public const string ImpedimentosVerPropios = Desarrollador;

    // Fase 5a: Reuniones (HU-08). PO y SM crean/editan/cancelan y registran asistencia; el
    // Desarrollador solo ve sus reuniones (vista cliente). Dentro de una reunión de Refinamiento,
    // solo el Product Owner aprueba o rechaza los criterios de aceptación Pendientes.
    public const string ReunionesVer = ProductOwner + "," + ScrumMaster + "," + Desarrollador;
    public const string ReunionesGestionar = ProductOwner + "," + ScrumMaster;
    public const string CriteriosAprobar = ProductOwner;

    // Entrega final: Planning Poker. El Scrum Master abre la sesión y modera (revelar, nueva
    // ronda, cerrar con la estimación final y una nota obligatoria); solo los Desarrolladores
    // votan; el Product Owner únicamente ve, no vota ni modera.
    public const string PlanningPokerVer = ProductOwner + "," + ScrumMaster + "," + Desarrollador;
    public const string PlanningPokerModerar = ScrumMaster;
    public const string PlanningPokerVotar = Desarrollador;

    // Dashboard (elegir el proyecto activo): todo el que tiene proyectos propios. El Administrador
    // no tiene proyectos (solo gestiona Usuarios), así que no entra aquí.
    public const string DashboardAcceso = ProductOwner + "," + ScrumMaster;

    // Fase 6 (Parte B): Avance del Sprint, solo lectura para PO y SM.
    public const string AvanceVer = ProductOwner + "," + ScrumMaster;

    // Fase 8: Alertas del Dashboard. Las ve PO, SM y Desarrollador (cada uno las suyas);
    // solo PO o SM editan los días de anticipación/impedimento sin resolver del proyecto.
    public const string AlertasVer = ProductOwner + "," + ScrumMaster + "," + Desarrollador;
    public const string AlertasGestionar = ProductOwner + "," + ScrumMaster;

    /// <summary>Para los enlaces del sidebar: true si el rol es de la vista administrativa.</summary>
    public static bool EsVistaAdministrativa(string rol) => rol is Administrador or ProductOwner or ScrumMaster;

    /// <summary>Para los enlaces del sidebar: true si el rol es el de la vista cliente (Desarrollador).</summary>
    public static bool EsVistaCliente(string rol) => rol == Desarrollador;

    public static bool TieneUnoDeLosRoles(string rol, string rolesSeparadosPorComa) =>
        rolesSeparadosPorComa.Split(',').Contains(rol);
}
