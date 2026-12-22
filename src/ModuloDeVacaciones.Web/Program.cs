using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ModuloDeVacaciones.Web;
using ModuloDeVacaciones.Web.Application.Interfaces;
using ModuloDeVacaciones.Web.Application.Services;
using ModuloDeVacaciones.Web.Infrastructure.Auth;
using ModuloDeVacaciones.Web.Infrastructure.Notifications;
using ModuloDeVacaciones.Web.Infrastructure.Persistence;
using ModuloDeVacaciones.Web.Infrastructure.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// Infrastructure & Platform Services
builder.Services.AddSingleton<IClockService, SystemClockService>();
builder.Services.AddScoped<BrowserInteropService>();
builder.Services.AddScoped<IVacationRepository, LocalStorageVacationRepository>();
builder.Services.AddScoped<IAuthService, LocalStorageAuthService>();
builder.Services.AddScoped<IEmailNotificationService, SimulatedTressEmailService>();

// Application Services
builder.Services.AddScoped<ICsvExportService, CsvExportService>();
builder.Services.AddScoped<IVacationWorkflowService, VacationWorkflowService>();

await builder.Build().RunAsync();
