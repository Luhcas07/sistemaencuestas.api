using Azure.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using webapi.entities.Dtos;
using webapi.utils.Interfaces;

namespace webapi.utils.Utils
{
    public class GraphEnviarCorreoUtil : IGraphEnviarCorreoUtil
    {
        private readonly CorreoConfiguracion _configuracion;
        private readonly GraphServiceClient _graphClient;
        private readonly ILogger<GraphEnviarCorreoUtil> _logger;

        public GraphEnviarCorreoUtil(
            CorreoConfiguracion configuracion,
            ILogger<GraphEnviarCorreoUtil> logger)
        {
            _configuracion = configuracion;
            _logger = logger;

            _logger.LogInformation("Inicializando GraphSendEmail...");
            _logger.LogInformation("Usando UserEmail: {UserEmail}", _configuracion.CorreoUsuario);
            try
            {
                var credential = new ClientSecretCredential(
                    _configuracion.IdEmpresa,
                    _configuracion.IdCliente,
                    _configuracion.ClienteSecreto
                );
                _graphClient = new GraphServiceClient(credential, _configuracion.Alcances);
                _logger.LogInformation("GraphServiceClient inicializado exitosamente");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al inicializar GraphServiceClient");
                throw;
            }
        }

        public async Task EnviarCorreoAsync(string para, string asunto, string cuerpo, bool esHtml = true)
        {
            try
            {
                _logger.LogInformation("Enviando correo a: {To}", para);
                _logger.LogInformation("Asunto: {Subject}", asunto);
                _logger.LogDebug("Cuerpo del correo: {BodyLength} caracteres", cuerpo.Length);

                var message = new Message
                {
                    Subject = asunto,
                    Body = new ItemBody
                    {
                        ContentType = esHtml ? BodyType.Html : BodyType.Text,
                        Content = cuerpo
                    },
                    ToRecipients = new List<Recipient>
                    {
                        new Recipient
                        {
                            EmailAddress = new EmailAddress { Address = para }
                        }
                    }
                };

                var requestBody = new Microsoft.Graph.Users.Item.SendMail.SendMailPostRequestBody
                {
                    Message = message,
                    SaveToSentItems = true
                };

                _logger.LogInformation("Enviando correo desde: {UserEmail}", _configuracion.CorreoUsuario);

                await _graphClient.Users[_configuracion.CorreoUsuario]
                    .SendMail
                    .PostAsync(requestBody);

                _logger.LogInformation("✅ Correo enviado exitosamente a {To}", para);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error al enviar correo a {To}", para);
                if (ex.Message.Contains("401") || ex.Message.Contains("Unauthorized"))
                {
                    _logger.LogError("Error de autenticación. Verifica las credenciales en appsettings.json");
                }
                else if (ex.Message.Contains("404"))
                {
                    _logger.LogError("Usuario {UserEmail} no encontrado en Azure AD", _configuracion.CorreoUsuario);
                }

                throw;
            }
        }
    }
}
