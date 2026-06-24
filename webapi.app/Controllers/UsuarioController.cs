using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using webapi.entities.Dtos.Requests;
using webapi.entities.Dtos.Requests.Usuario;
using webapi.entities.Dtos.Responses;
using webapi.services.Interfaces;
using webapi.services.Services;
using webapi.utils.Interfaces;

namespace webapi.app.Controllers
{
    [Route("api/v1/usuario")]
    [ApiController]
    public class UsuarioController(IUsuarioService usuarioService, IJwtService jwtService, IDobleFactorService dobleFactorService, IGraphEnviarCorreoUtil correoUtil) : ControllerBase
    {
        private readonly IUsuarioService _usuarioService = usuarioService;
        
        private readonly IJwtService _jwtService = jwtService;

        private readonly IDobleFactorService _dobleFactorService = dobleFactorService;

        private readonly IGraphEnviarCorreoUtil _correoUtil = correoUtil;

        [HttpPost("inicio-sesion")]
        public async Task<IActionResult> PostLogin([FromBody] AutorizacionRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new { Authorized = false, Message = "Datos inválidos" });
                var (usuario, sessionId, codigo) = await _usuarioService.ValidarCredencialesAsync(request);
                string codigoParaCorreo = codigo;
                string correoOculto = OcultarCorreo(usuario.Correo);
                string cuerpoCorreo = $@"
                    <h2>Verificación de identidad</h2>
                    <p>Tu código de acceso es:</p>
                    <h1 style='letter-spacing: 8px; color: #2c3e50;'>{codigoParaCorreo}</h1>
                    <p>Este código expira en <strong>10 minutos</strong>.</p>
                    <p>Si no solicitaste este acceso, ignora este mensaje.</p>";
                await _correoUtil.EnviarCorreoAsync(
                    usuario.Correo,
                    "Código de verificación - Inicio de sesión",
                    cuerpoCorreo
                );
                return Ok(new PreAutorizacionResponse
                {
                    SessionId = sessionId,
                    CorreoOculto = correoOculto
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Authorized = false, Message = ex.Message });
            }
        }

        [HttpPost("verificar-codigo")]
        public async Task<IActionResult> PostVerificarCodigo([FromBody] VerificarCodigoRequest request)
        {
            try
            {
                if (!_dobleFactorService.ValidarCodigo(request.SessionId, request.Codigo, out Guid idUsuario))
                    return Unauthorized(new { Authorized = false, Message = "Código incorrecto o expirado." });
                await _usuarioService.RegistrarUltimaSesionAsync(idUsuario);
                AutorizacionResponse response = await _usuarioService.ObtenerDatosUsuarioAsync(idUsuario);
                response.Token = _jwtService.GenerarToken(response.IdUsuario, response.IdRol);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Authorized = false, Message = ex.Message });
            }
        }

        [HttpPost("cierre-sesion")]
        [Authorize]
        public async Task<IActionResult> PostLogout()
        {
            try
            {
                string? token = HttpContext.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();
                if (!string.IsNullOrEmpty(token))
                {
                    await _jwtService.InvalidarTokenAsync(token);
                }
                HttpContext.Session.Clear();
                return Ok(new
                {
                    Authorized = true,
                    Message = "Sesión cerrada exitosamente"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Authorized = false,
                    Message = $"Error al cerrar sesión: {ex.Message}"
                });
            }
        }

        [HttpPost("validar-token")]
        public async Task<IActionResult> PostValidateToken([FromBody] ValidarTokenRequest request)
        {
            try
            {
                string respuesta = await _jwtService.ValidarTokenAsync(request.Token);
                return Ok(new
                {
                    Authorized = true,
                    Data = respuesta
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Authorized = false,
                    Message = $"Error validando token: {ex.Message}"
                });
            }
        }

        [HttpPost]
        [Authorize(Roles = "7d852caa-6d86-4baa-a696-a1372910d3ec")]
        public async Task<IActionResult> PostAdd(
            [FromBody] AddUsuarioRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString))
                {
                    await _usuarioService.AgregarAsync(request);
                    return Ok(new { answer = true, message = "Usuario agregado correctamente." });
                }
                else
                {
                    return Unauthorized(new { answer = false, message = "Usuario no autenticado" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpPut]
        [Authorize(Roles = "7d852caa-6d86-4baa-a696-a1372910d3ec")]
        public async Task<IActionResult> PutUpdate(
            [FromBody] UpdateUsuarioRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString))
                {
                    await _usuarioService.ModificarAsync(request);
                    return Ok(new { answer = true, message = "Usuario actualizado correctamente." });
                }
                else
                {
                    return Unauthorized(new { answer = false, message = "Usuario no autenticado" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpPatch]
        [Authorize]
        public async Task<IActionResult> PatchChangePassword(
            [FromBody] CambiarContraseniaRequest request
            )
        {
            try
            {
                if (request == null)
                {
                    return BadRequest("La solicitud no puede estar vacía");
                }
                Guid performendby;
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString) && Guid.TryParse(idUserString, out performendby))
                {
                    await _usuarioService.CambiarContraseniaAsync(request);
                    return Ok(new { answer = true, message = "Se cambió la contraseña correctamente." });
                }
                else
                {
                    return Unauthorized(new { answer = false, message = "Usuario no autenticado" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpPatch("{id}")]
        [Authorize(Roles = "7d852caa-6d86-4baa-a696-a1372910d3ec")]
        public async Task<IActionResult> PatchChangeStatus(
            Guid id
            )
        {
            try
            {
                Guid performendby;
                string? idUserString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idUserString) && Guid.TryParse(idUserString, out performendby))
                {
                    await _usuarioService.CambiarEstadoAsync(id);
                    return Ok(new { answer = true, message = "Se cambió el estado correctamente." });
                }
                else
                {
                    return Unauthorized(new { answer = false, message = "Usuario no autenticado" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    answer = false,
                    message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetFindById(
            Guid id
            )
        {
            try
            {
                UsuarioResponse? usuario = await _usuarioService.BuscarAsync(id);
                if (usuario == null)
                {
                    return NotFound($"Usuario {id} no encontrado.");
                }
                usuario.Marcas = await _usuarioService.BuscarMarcasAsync(id);
                usuario.Concesionarios = await _usuarioService.BuscarConcesionariosAsync(id);
                usuario.Areas = await _usuarioService.BuscarAreasAsync(id);
                return Ok(usuario);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet("menus")]
        [Authorize]
        public async Task<IActionResult> GetListMenu()
        {
            try
            {
                List<MenuResponse> menus = await _usuarioService.ListarMenuAsync();
                return Ok(menus);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetListPage(
            [FromQuery] ListUsuarioRequest request
            )
        {
            try
            {
                ListResponse<UsuarioResponse> respuesta = await _usuarioService.ListarAsync(request);
                return Ok(respuesta);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Answer = false,
                    Message = $"Error interno del servidor: {ex.Message}"
                });
            }
        }

        private static string OcultarCorreo(string correo)
        {
            int at = correo.IndexOf('@');
            if (at <= 1) return correo;
            return correo[0] + "***" + correo[at..];
        }
    }
}
