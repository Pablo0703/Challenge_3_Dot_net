using Application.Interfaces;
using Application.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// CONFIGURAÇÃO DO CONTEXTO ORACLE
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseOracle(builder.Configuration.GetConnectionString("OracleConnection")));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseOracle(builder.Configuration.GetConnectionString("OracleConnection"))
           .EnableSensitiveDataLogging()
           .EnableDetailedErrors()
);


// INJEÇÃO DE DEPENDÊNCIAS - SERVICES
builder.Services.AddScoped<InterfaceEndereco, ServiceEndereco>();
builder.Services.AddScoped<InterfaceNotaFiscal, ServiceNotaFiscal>();
builder.Services.AddScoped<InterfaceStatusMoto, ServiceStatusMoto>();
builder.Services.AddScoped<InterfaceStatusOperacao, ServiceStatusOperacao>();
builder.Services.AddScoped<InterfaceTipoMoto, ServiceTipoMoto>();
builder.Services.AddScoped<InterfaceFilial, ServiceFilial>();
builder.Services.AddScoped<InterfacePatio, ServicePatio>();
builder.Services.AddScoped<InterfaceZonaPatio, ServiceZonaPatio>();
builder.Services.AddScoped<InterfaceMoto, ServiceMoto>();
builder.Services.AddScoped<InterfaceMotociclista, ServiceMotociclista>();
builder.Services.AddScoped<InterfaceLocalizacaoMoto, ServiceLocalizacaoMoto>();
builder.Services.AddScoped<InterfaceHistoricoLocalizacao, ServiceHistoricoLocalizacao>();

// CONTROLLERS E SWAGGER
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// CONFIGURAÇÃO AVANÇADA DO SWAGGER
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Challenge API - Gestão de Pátio",
        Version = "v1",
        Description = "API RESTful para gestão de Motos, Pátios e Zonas de Pátio com boas práticas REST (CRUD, Paginação, HATEOAS).",
        Contact = new OpenApiContact
        {
            Name = "Grupo Challenge 2025",
            Email = "contato@mottu.com.br"
        }
    });

    // Ativa anotações (SwaggerOperation, SwaggerResponse, etc.)
    c.EnableAnnotations();

    // Ativa exemplos de payloads
    c.ExampleFilters();

    // Inclui comentários XML (necessário ativar no .csproj)
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

// Registra exemplos vindos do assembly
builder.Services.AddSwaggerExamplesFromAssemblyOf<Program>();

// CONFIGURAÇÃO DE RATE LIMITING
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter(policyName: "rateLimitePolicy", opt =>
    {
        opt.PermitLimit = 5; // Máx. 5 requisições
        opt.Window = TimeSpan.FromSeconds(20); // A cada 20 segundos
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 2; // até 2 na fila
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// CONFIGURAÇÃO DE COMPRESSÃO DE RESPOSTA
builder.Services.AddResponseCompression(options =>
{
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});

builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Fastest;
});

var app = builder.Build();

// ATIVA SWAGGER
if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Challenge API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseAuthorization();
app.UseRateLimiter();
app.UseResponseCompression();

app.MapControllers();
app.Run();
