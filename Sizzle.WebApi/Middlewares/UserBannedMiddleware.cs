using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;
using Sizzle.WebApi.ActionAttributes;

namespace Sizzle.WebApi.Middlewares;

public sealed class UserBannedMiddleware(RequestDelegate next)
{
    private const string BanReasonParameterKey = "reason";

    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> userManager)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<AllowBannedAttribute>() != null)
        {
            await next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdValue, out var userId))
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                var isBanned = user is { IsBannedForever: true }
                    || (user?.BannedUntilUtc.HasValue == true && user.BannedUntilUtc.Value > DateTime.UtcNow);
                if (isBanned)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new[]
                    {
                        new Error
                        {
                            Key = ErrorKey.Forbidden,
                            Message = "User is banned",
                            Parameters = new Dictionary<string, string>
                            {
                                [BanReasonParameterKey] = user?.BanReason ?? string.Empty
                            }
                        }
                    });
                    return;
                }
            }
        }

        await next(context);
    }
}
