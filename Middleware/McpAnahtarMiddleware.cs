using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Middleware;

public class McpAnahtarMiddleware(RequestDelegate next)
{
    public const string Sema = "McpAnahtar";

    public async Task InvokeAsync(HttpContext context, IConfiguration config, UserManager<ApplicationUser> users)
    {
        if (context.Request.Path.StartsWithSegments("/mcp"))
        {
            var beklenen = config["Mcp:ApiKey"];
            var baslik = context.Request.Headers.Authorization.ToString();
            const string onek = "Bearer ";
            if (!string.IsNullOrWhiteSpace(beklenen) && baslik.StartsWith(onek, StringComparison.OrdinalIgnoreCase))
            {
                var gelen = baslik[onek.Length..].Trim();
                if (SabitZamanEsit(gelen, beklenen))
                {
                    var email = config["Mcp:KullaniciEmail"] ?? config["Seed:UyeEmail"];
                    var kullanici = string.IsNullOrWhiteSpace(email) ? null : await users.FindByEmailAsync(email);
                    if (kullanici is not null)
                    {
                        var roller = await users.GetRolesAsync(kullanici);
                        var kimlik = new ClaimsIdentity(Sema);
                        kimlik.AddClaim(new Claim(ClaimTypes.NameIdentifier, kullanici.Id));
                        kimlik.AddClaim(new Claim(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? kullanici.Id));
                        kimlik.AddClaim(new Claim(ClaimTypes.Email, kullanici.Email ?? string.Empty));
                        foreach (var rol in roller)
                        {
                            kimlik.AddClaim(new Claim(ClaimTypes.Role, rol));
                        }

                        context.User = new ClaimsPrincipal(kimlik);
                    }
                }
            }

            if (context.User.Identity?.IsAuthenticated != true)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";
                await context.Response.WriteAsJsonAsync(new { mesaj = "MCP ucu için geçerli yetkilendirme gerekir." });
                return;
            }
        }

        await next(context);
    }

    private static bool SabitZamanEsit(string sol, string sag)
    {
        var solBytes = Encoding.UTF8.GetBytes(sol);
        var sagBytes = Encoding.UTF8.GetBytes(sag);
        return CryptographicOperations.FixedTimeEquals(solBytes, sagBytes);
    }
}
