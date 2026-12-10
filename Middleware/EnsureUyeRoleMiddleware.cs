using Microsoft.AspNetCore.Identity;
using VetKlinik.Models;

namespace VetKlinik.Middleware;

public class EnsureUyeRoleMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && !context.User.IsInRole(Roller.Admin)
            && !context.User.IsInRole(Roller.Veteriner)
            && !context.User.IsInRole(Roller.Uye))
        {
            var user = await users.GetUserAsync(context.User);
            if (user is not null
                && !await users.IsInRoleAsync(user, Roller.Admin)
                && !await users.IsInRoleAsync(user, Roller.Veteriner)
                && !await users.IsInRoleAsync(user, Roller.Uye))
            {
                await users.AddToRoleAsync(user, Roller.Uye);
                await signIn.RefreshSignInAsync(user);
            }
        }

        await next(context);
    }
}
