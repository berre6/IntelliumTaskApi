
using IntelliumTaskApi.Data;
using Microsoft.EntityFrameworkCore;

namespace IntelliumTaskApi.Middleware;

public class CurrentUserMiddleware
{
    private readonly RequestDelegate _next;

    public CurrentUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        // İstekten kullanıcı ID'sini oku.
        var userIdHeader = context.Request.Headers["X-User-Id"].FirstOrDefault();

        // Header yoksa veya geçerli bir tam sayı değilse isteği reddet.
        if (!int.TryParse(userIdHeader, out int userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "X-User-Id header is missing or invalid."
            });

            return;
        }

        // Kullanıcıyı veritabanında bul.
        var currentUser = await dbContext.Users
            .FirstOrDefaultAsync(user => user.Id == userId);

        // Kullanıcı bulunamazsa isteği reddet.
        if (currentUser is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "User not found."
            });

            return;
        }

        // Bulunan kullanıcıyı sonraki katmanlara aktar.
        context.Items["CurrentUser"] = currentUser;

        // İsteği sonraki middleware'e ve Controller'a ilet.
        await _next(context);
    }
}
