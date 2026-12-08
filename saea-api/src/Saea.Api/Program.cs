using Saea.IoC;
using Saea.IoC.Config;

var builder = WebApplication.CreateBuilder(args);

builder.Services.RegisterServices(builder.Configuration);

var app = builder.Build();

await app.ApplyMigrationsAsync();

app.UseExceptionHandlingConfig();

if (app.Environment.IsDevelopment())
    app.UseOpenApiConfig();

app.UseCors(CorsConfig.PolicyName);
app.UseAuthConfig();

app.MapControllers();
app.UseHealthCheckConfig();

app.Run();

public partial class Program;
