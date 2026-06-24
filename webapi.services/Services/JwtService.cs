using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using webapi.entities.Dtos;
using webapi.repositories.Interfaces;
using webapi.services.Interfaces;

namespace webapi.services.Services
{
    public class JwtService(IConfiguration configuration, IListaNegraRepository listanegraRepository) : IJwtService
    {
        private readonly IConfiguration _configuration = configuration;

        private readonly IListaNegraRepository _listanegraRepository = listanegraRepository;

        public string GenerarToken(Guid idusuario, Guid idrol)
        {
            JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();
            byte[]? key = Encoding.ASCII.GetBytes(_configuration["Jwt:Secret"] ?? "default-secret-key-with-minimum-32-chars");
            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, idusuario.ToString()),
                new Claim(ClaimTypes.Role, idrol.ToString())
            };
            SecurityTokenDescriptor? tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddHours(2),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _configuration["Jwt:Issuer"],
                Audience = _configuration["Jwt:Audience"]
            };
            SecurityToken? token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public async Task<bool> InvalidarTokenAsync(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                if (!tokenHandler.CanReadToken(token))
                    return false;
                var jwtToken = tokenHandler.ReadJwtToken(token);
                var fechaExpiracion = jwtToken.ValidTo;
                if (fechaExpiracion > DateTime.UtcNow)
                {
                    await _listanegraRepository.AgregarAsync(new ListaNegraToken
                    {
                        Token = token,
                        FechaExpiracion = fechaExpiracion,
                        FechaCreacion = DateTime.UtcNow
                    });
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<string> ValidarTokenAsync(string? token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                {
                    throw new Exception("Token vacío");
                }
                if (await EsTokenListaNegra(token))
                {
                    throw new Exception("Está en la lista negra");
                }
                var tokenHandler = new JwtSecurityTokenHandler();
                byte[]? key = Encoding.ASCII.GetBytes(_configuration["Jwt:Secret"] ?? "default-secret-key-with-minimum-32-chars");
                ClaimsPrincipal? principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken); 
                string? idUsuarioStr = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                string? roleStr = principal.FindFirst(ClaimTypes.Role)?.Value;
                if (Guid.TryParse(idUsuarioStr, out Guid idUsuario) && Guid.TryParse(roleStr, out Guid idRol))
                {
                    return GenerarToken(idUsuario, idRol);
                }
                else
                {
                    throw new Exception("Usuario no está en sesión.");
                }
            }
            catch (SecurityTokenExpiredException)
            {
                throw new Exception("Token expirado");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error validando token: {ex.Message}");
            }
        }

        private async Task<bool> EsTokenListaNegra(string token)
        {
            return await _listanegraRepository.EsListaNegraAsync(token);
        }
    }
}
