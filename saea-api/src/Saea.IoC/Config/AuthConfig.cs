using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Domain.Common.Exceptions;
using Saea.IoC.Auth;
using Saea.IoC.Middleware;

namespace Saea.IoC.Config;

public static class AuthConfig
{
    public static IServiceCollection AddAuthConfig(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwt) =>
            {
                var settings = jwt.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return ExceptionHandlingMiddleware.WriteAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                            "Sua sessão expirou ou você não está autenticado. Faça login novamente.", ErrorCodes.Unauthenticated, []);
                    },
                    OnForbidden = context => ExceptionHandlingMiddleware.WriteAsync(context.HttpContext, StatusCodes.Status403Forbidden,
                        "Você não tem permissão para acessar este recurso.", ErrorCodes.Forbidden, [])
                };
            });

        services.AddAuthorization();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }

    public static IApplicationBuilder UseAuthConfig(this IApplicationBuilder app)
        => app.UseAuthentication().UseAuthorization();
}
