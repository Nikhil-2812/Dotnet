using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Users;

namespace team_6_dotnet.Extensions;

/// <summary>
/// JWT authentication registration for Program.cs after the host branch is merged.
///
/// Required packages:
/// - Microsoft.AspNetCore.Authentication.JwtBearer
/// - System.IdentityModel.Tokens.Jwt
/// - BCrypt.Net-Next
///
/// Program.cs:
///   builder.Configuration.AddApplicationAuthenticationConfiguration();
///   builder.Services.AddApplicationAuthentication(builder.Configuration);
///   ...
///   app.UseHttpsRedirection();
///   app.UseRouting();
///   app.UseAuthentication();
///   app.UseAuthorization();
///
/// Users module must register IAuthenticationUserStore against ApplicationDbContext
/// (AddScoped, after this method, so it replaces the placeholder store).
///
/// After Roles is merged, register:
///   services.AddScoped&lt;IAuthenticationRoleLookup, YourAdapter&gt;();
/// where the adapter calls IUserRoleService.GetRolesForUserAsync and returns active role names.
/// </summary>
public static class AuthenticationExtensions
{
    public static IConfigurationBuilder AddApplicationAuthenticationConfiguration(this IConfigurationBuilder configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration.AddJsonFile("appsettings.Authentication.json", optional: true, reloadOnChange: true);
    }

    public static IServiceCollection AddApplicationAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        bool requireStrongSigningKey = false)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException("The Jwt configuration section is missing.");

        if (string.IsNullOrWhiteSpace(jwtOptions.Key)
            || string.IsNullOrWhiteSpace(jwtOptions.Issuer)
            || string.IsNullOrWhiteSpace(jwtOptions.Audience))
        {
            throw new InvalidOperationException("Jwt Key, Issuer, and Audience must be configured.");
        }

        if (requireStrongSigningKey && Encoding.UTF8.GetByteCount(jwtOptions.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must contain at least 32 UTF-8 bytes outside Development. Configure it through a trusted external secret provider.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key));

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.TryAddScoped<ITokenRevocationStore, InMemoryTokenRevocationStore>();
        services.TryAddScoped<IAuthenticationUserStore, UnavailableAuthenticationUserStore>();
        services.TryAddScoped<IAuthenticationRoleLookup, EmptyAuthenticationRoleLookup>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = true;
                options.SaveToken = false;
                options.MapInboundClaims = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue(AccessTokenCookie.Name, out var token)
                            && !string.IsNullOrWhiteSpace(token))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var tokenId = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
                        if (!string.IsNullOrWhiteSpace(tokenId))
                        {
                            var revocationStore = context.HttpContext.RequestServices
                                .GetRequiredService<ITokenRevocationStore>();
                            if (await revocationStore
                                .IsRevokedAsync(tokenId, context.HttpContext.RequestAborted)
                                .ConfigureAwait(false))
                            {
                                context.Fail("The access token has been revoked.");
                                return;
                            }
                        }

                        var userIdValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                        if (!int.TryParse(userIdValue, out var userId) || userId <= 0)
                        {
                            context.Fail("The authenticated user could not be identified.");
                            return;
                        }

                        try
                        {
                            var userService = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
                            var user = await userService
                                .GetUserByIdAsync(userId, context.HttpContext.RequestAborted)
                                .ConfigureAwait(false);
                            if (user is null || !user.IsActive)
                            {
                                context.Fail("The user account is unavailable.");
                            }
                        }
                        catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            var logger = context.HttpContext.RequestServices
                                .GetRequiredService<ILoggerFactory>()
                                .CreateLogger("JwtAccountValidation");
                            logger.LogError(ex, "Failed to validate the active state for user {UserId}.", userId);
                            context.Fail("The user account could not be validated.");
                        }
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        if (!context.Response.HasStarted)
                        {
                            if (context.Request.Path.StartsWithSegments("/api"))
                            {
                                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            }
                            else
                            {
                                context.Response.Redirect("/Account/Login");
                            }
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }
}
