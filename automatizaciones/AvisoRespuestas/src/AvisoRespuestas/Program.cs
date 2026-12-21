using AvisoRespuestas;
using AvisoRespuestas.Gmail;
using AvisoRespuestas.Notificadores;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

// Permite instalarlo como servicio de Windows (en Linux/macOS corre como programa normal).
builder.Services.AddWindowsService(o => o.ServiceName = "AvisoRespuestas");

builder.Services.Configure<AvisoOptions>(builder.Configuration.GetSection("Aviso"));
builder.Services.Configure<GmailOptions>(builder.Configuration.GetSection("Gmail"));
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection("Telegram"));
builder.Services.Configure<WhatsAppOptions>(builder.Configuration.GetSection("WhatsApp"));

builder.Services.AddSingleton<IGmailLector, GmailLector>();
builder.Services.AddSingleton(sp => new EstadoProcesados(sp.GetRequiredService<IOptions<AvisoOptions>>().Value.ArchivoEstado));
builder.Services.AddSingleton<Procesador>();

// Notificadores: se activan los que tengan datos cargados (user-secrets o variables de entorno).
var telegram = builder.Configuration.GetSection("Telegram").Get<TelegramOptions>() ?? new();
var whatsapp = builder.Configuration.GetSection("WhatsApp").Get<WhatsAppOptions>() ?? new();
if (telegram.Configurado)
    builder.Services.AddHttpClient<TelegramNotificador>().Services.AddSingleton<INotificador>(sp => sp.GetRequiredService<TelegramNotificador>());
if (whatsapp.Configurado)
    builder.Services.AddHttpClient<WhatsAppNotificador>().Services.AddSingleton<INotificador>(sp => sp.GetRequiredService<WhatsAppNotificador>());
if (!telegram.Configurado && !whatsapp.Configurado)
    builder.Services.AddSingleton<INotificador, ConsolaNotificador>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
var log = host.Services.GetRequiredService<ILogger<Program>>();
log.LogInformation("Avisos por: {Canales}",
    string.Join(", ", host.Services.GetServices<INotificador>().Select(n => n.Nombre)));
host.Run();
