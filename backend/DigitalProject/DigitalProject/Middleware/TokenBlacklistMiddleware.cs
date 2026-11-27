using DigitalProject.Security;

namespace DigitalProject.Middleware
{
    public class TokenBlacklistMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ITokenBlacklistService _blacklistService;

        public TokenBlacklistMiddleware(
            RequestDelegate next,
            ITokenBlacklistService blacklistService)
        {
            _next = next;
            _blacklistService = blacklistService;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // 正式流程 Token 放在 HttpOnly Cookie（access_token），Swagger 測試才用 Authorization Header，
            // 兩個來源都要檢查，否則登出後舊 Token 仍可使用
            string? token = null;

            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
            if (authHeader != null && authHeader.StartsWith("Bearer "))
                token = authHeader.Substring("Bearer ".Length).Trim();

            if (string.IsNullOrEmpty(token))
                token = context.Request.Cookies["access_token"];

            if (!string.IsNullOrEmpty(token) && _blacklistService.IsBlacklisted(token))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error = "token_revoked" });
                return;
            }

            await _next(context);
        }
    }
}