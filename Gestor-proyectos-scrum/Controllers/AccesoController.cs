using System.Security.Claims;
using Gestor_proyectos_scrum.Services;
using System.Linq;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gestor_proyectos_scrum.Controllers;

/// <summary>
/// Controlador MVC para HU-01: Acceso (login). Valida credenciales contra la Api
/// (POST /api/acceso/login, que verifica con BCrypt) y, si son correctas, abre la cookie
/// de autenticación del navegador con los claims NameIdentifier, Name y Role.
/// </summary>
public class AccesoController : Controller
{
    private readonly ScrumApiClient _apiClient;
    private readonly ProyectoActivoService _proyectoActivo;

    public AccesoController(ScrumApiClient apiClient, ProyectoActivoService proyectoActivo)
    {
        _apiClient = apiClient;
        _proyectoActivo = proyectoActivo;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToInicio(User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty);
        }

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Entrar(string correo, string contrasena, string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            TempData["Error"] = "Debes indicar correo y contraseña.";
            return RedirectToAction(nameof(Index), new { returnUrl });
        }

        var resultado = await _apiClient.IniciarSesionAsync(correo.Trim(), contrasena);
        if (!resultado.Exito || resultado.Datos is null)
        {
            TempData["Error"] = resultado.Error ?? "Credenciales incorrectas.";
            return RedirectToAction(nameof(Index), new { returnUrl });
        }

        var usuario = resultado.Datos;
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new Claim(ClaimTypes.Name, usuario.NombreCompleto),
            new Claim(ClaimTypes.Role, usuario.RolNombre)
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        if (usuario.IdUltimoProyecto.HasValue)
        {
            _proyectoActivo.Establecer(usuario.IdUltimoProyecto.Value);
        }
        else
        {
            _proyectoActivo.Limpiar();
        }

        var returnUrlValido = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            && (usuario.RolNombre != Permisos.Desarrollador || EsRutaDeVistaCliente(returnUrl));

        if (returnUrlValido)
        {
            return LocalRedirect(returnUrl!);
        }

        return RedirectToInicio(usuario.RolNombre);
    }

    // Entrega final: rutas que un Desarrollador puede ver (vista cliente propia o pantallas
    // compartidas con PO/SM que ya filtran por rol, como Reuniones y Planning Poker). Cualquier
    // otra ruta (incluida "/", que cae en Home/Index administrativo) se considera administrativa
    // y se ignora como ReturnUrl para no terminar en Acceso denegado.
    private static readonly string[] RutasDeVistaCliente =
    {
        "/home/iniciocliente",
        "/impedimentos/cliente", "/impedimentos/detallecliente",
        "/planificacion/cliente",
        "/backlog/cliente",
        "/proyectos/cliente", "/proyectos/detallecliente",
        "/reuniones",
        "/planningpoker",
        "/tareas/cliente", "/tareas/detallecliente",
        "/acceso"
    };

    private static bool EsRutaDeVistaCliente(string returnUrl)
    {
        var ruta = returnUrl.Split('?')[0].TrimEnd('/').ToLowerInvariant();
        return ruta.Length > 0 && RutasDeVistaCliente.Any(p => ruta == p || ruta.StartsWith(p + "/"));
    }

    /// <summary>La vista depende del rol: Administrador va directo a Usuarios (es lo único que
    /// gestiona), Desarrollador a su inicio cliente, y PO/SM al Dashboard (Home/Index).</summary>
    private IActionResult RedirectToInicio(string rol)
    {
        if (rol == Permisos.Administrador)
        {
            return RedirectToAction("Index", "Usuarios");
        }

        return Permisos.EsVistaCliente(rol)
            ? RedirectToAction("InicioCliente", "Home")
            : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        _proyectoActivo.Limpiar();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Denegado()
    {
        return View();
    }
}
