using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NLog.Web;
using System.Text;
using System.Text.Json;
using webapi.entities.Dtos;
using webapi.entities.Models;
using webapi.repositories.Interfaces;
using webapi.repositories.Repositories;
using webapi.services.Interfaces;
using webapi.services.Services;
using webapi.utils.Interfaces;
using webapi.utils.Utils;

var builder = WebApplication.CreateBuilder(args);

var logger = NLog.LogManager.GetCurrentClassLogger();
logger.Info("=== APP INICIANDO ===");

builder.Host.UseNLog();

builder.Services.AddControllers()
    .AddJsonOptions(options => {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.NumberHandling =
            System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
    });
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDbContextFactory<DataBaseContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHttpContextAccessor();

var emailSettings = builder.Configuration.GetSection("CorreoConfiguracion").Get<CorreoConfiguracion>();
if (emailSettings == null)
{
    throw new InvalidOperationException("EmailSettings no está configurado en appsettings.json");
}

builder.Services.AddSingleton(emailSettings);
builder.Services.AddMemoryCache();

#region Utils

builder.Services.AddScoped<ContraseniaCodificarUtil>();
builder.Services.AddScoped<EtiquetaUtil>();
builder.Services.AddScoped<GraphEnviarCorreoUtil>();
builder.Services.AddScoped<SesionUtil>();

builder.Services.AddScoped<IContraseniaCodificarUtil, ContraseniaCodificarUtil>();
builder.Services.AddScoped<IEtiquetaUtil, EtiquetaUtil>();
builder.Services.AddScoped<IGraphEnviarCorreoUtil, GraphEnviarCorreoUtil>();
builder.Services.AddScoped<ISesionUtil, SesionUtil>();

#endregion

#region Repositories

builder.Services.AddScoped<AsesorRepository>();
builder.Services.AddScoped<AtencionRepository>();
builder.Services.AddScoped<EmpresaRepository>();
builder.Services.AddScoped<EncuestaRepository>();
builder.Services.AddScoped<FiltroRepository>();
builder.Services.AddScoped<KpiRepository>();
builder.Services.AddScoped<ListaNegraRepository>();
builder.Services.AddScoped<UsuarioRepository>();

builder.Services.AddScoped<IAsesorRepository, AsesorRepository>();
builder.Services.AddScoped<IAtencionRepository, AtencionRepository>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IEncuestaRepository, EncuestaRepository>();
builder.Services.AddScoped<IFiltroRepository, FiltroRepository>();
builder.Services.AddScoped<IKpiRepository, KpiRepository>();
builder.Services.AddScoped<IListaNegraRepository, ListaNegraRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

#endregion

#region Services

builder.Services.AddScoped<AtencionService>();
builder.Services.AddScoped<EncuestaService>();
builder.Services.AddScoped<FiltroService>();
builder.Services.AddScoped<GestionDocumentoService>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<KpiService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<DobleFactorService>();

builder.Services.AddScoped<IAtencionService, AtencionService>();
builder.Services.AddScoped<IEncuestaService, EncuestaService>();
builder.Services.AddScoped<IFiltroService, FiltroService>();
builder.Services.AddScoped<IGestionDocumentoService, GestionDocumentoService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IKpiService, KpiService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IDobleFactorService, DobleFactorService>();

#endregion

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"] ?? "")
                )
        };
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4201", "http://192.168.1.150:4201", "http://192.168.18.76:4201", "http://localhost:4200")
          .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

try
{
    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }
    app.UseCors("AllowAngularApp");

    app.Use(async (context, next) =>
    {
        if (context.Request.Method == "OPTIONS")
        {
            context.Response.StatusCode = 200;
            await context.Response.CompleteAsync();
            return;
        }
        await next();
    });
    app.Use(async (context, next) =>
    {
        try
        {
            await next();
        }
        catch (Exception ex)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 500;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    answer = false,
                    message = ex.Message,
                    detail = ex.InnerException?.Message,
                    trace = ex.StackTrace
                });
            }
        }
    });
    //app.UseHttpsRedirection();
    app.UseSession();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine($"Application failed to start: {ex}");
    throw;
}
