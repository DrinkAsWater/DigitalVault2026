// Controllers/AuthController.cs
using DigitalProject.Exceptions;
using DigitalProject.Interface.Auth;
using DigitalProject.Request;
using DigitalProject.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace DigitalProject.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : BaseController
    {
        private const string AccessTokenCookie = "access_token";
        private const string RefreshTokenCookie = "refresh_token";

        private readonly IAuthService _authService;
        private readonly ITokenBlacklistService _blacklistService;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;

        public AuthController(
            IAuthService authService,
            ITokenBlacklistService blacklistService,
            IWebHostEnvironment env,
            IConfiguration config)
        {
            _authService = authService;
            _blacklistService = blacklistService;
            _env = env;
            _config = config;
        }

        // POST /api/auth/register
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);
            return Ok(result);
        }

        // POST /api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);
            SetTokenCookies(result.Token, result.RefreshToken);

            // Body 只回傳使用者資訊，不含 Token
            return Ok(new
            {
                result.Id,
                result.Email,
                result.DisplayName,
                result.Role,
                result.AvatarUrl
            });
        }

        // POST /api/auth/refresh
        // refresh_token 是 HttpOnly Cookie，前端 JS 讀不到，所以一律由後端從 Cookie 取。
        // Body 只保留給 Swagger / 手動測試用（可以不送 body）。
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh(
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request)
        {
            var refreshToken = Request.Cookies[RefreshTokenCookie];
            if (string.IsNullOrWhiteSpace(refreshToken))
                refreshToken = request?.RefreshToken;

            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new AppException("缺少 Refresh Token，請重新登入", 401);

            var oldLoginToken = Request.Cookies[AccessTokenCookie]
                                ?? request?.OldLoginToken
                                ?? string.Empty;

            // 失敗時 Service 丟 UnauthorizedAccessException → GlobalExceptionMiddleware 轉 401
            var result = await _authService.RefreshAsync(new RefreshTokenRequest
            {
                RefreshToken = refreshToken,
                OldLoginToken = oldLoginToken
            });

            SetTokenCookies(result.Token, result.RefreshToken);

            return Ok(new
            {
                result.Id,
                result.Email,
                result.DisplayName,
                result.Role
            });
        }

        // POST /api/auth/logout
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            // 1. 從 Cookie 取得 Token 加入黑名單
            var token = Request.Cookies[AccessTokenCookie];
            if (!string.IsNullOrEmpty(token))
                _blacklistService.Blacklist(token, DateTime.UtcNow.AddDays(2));

            // 2. 清除 DB 的 RefreshToken
            await _authService.LogoutAsync(CurrentUserId);

            // 3. 清除 Cookie
            DeleteTokenCookies();

            return Ok(new { message = "登出成功" });
        }

        // GET /api/auth/google
        // 導向 Google 授權頁面
        [HttpGet("google")]
        [AllowAnonymous]
        public IActionResult GoogleLogin([FromQuery] string? returnUrl = "/")
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleCallback", "Auth",
                    new { returnUrl }, Request.Scheme)
            };
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        // GET /api/auth/google/callback
        // Google 授權後回呼
        [HttpGet("google/callback")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleCallback(string? returnUrl = "/")
        {
            // 1. 取得 Google 回傳的使用者資訊
            var result = await HttpContext.AuthenticateAsync(
                GoogleDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                throw new AppException("Google 登入失敗", 401);

            var claims = result.Principal!.Claims;
            var email = claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;
            var name = claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value;
            var providerKey = claims.FirstOrDefault(c =>
                c.Type == ClaimTypes.NameIdentifier)?.Value;
            var avatarUrl = claims.FirstOrDefault(c =>
                c.Type == "urn:google:picture")?.Value;

            if (email == null || providerKey == null)
                throw new AppException("無法取得 Google 使用者資訊", 401);

            var authResult = await _authService.GoogleLoginAsync(
                email, name ?? email, providerKey, avatarUrl);

            // 存入 HttpOnly Cookie
            SetTokenCookies(authResult.Token, authResult.RefreshToken);

            // 導向前端（不帶 Token，改用 Cookie）
            // 上線時在設定檔填 Frontend:BaseUrl，沒填就用本機 Vite
            var frontendBaseUrl = (_config["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
            var frontendUrl = $"{frontendBaseUrl}/auth/callback" +
                       $"?id={authResult.Id}" +
                       $"&displayName={Uri.EscapeDataString(authResult.DisplayName)}" +
                       $"&email={Uri.EscapeDataString(authResult.Email)}" +
                       $"&role={authResult.Role}" +
                       $"&avatarUrl={Uri.EscapeDataString(authResult.AvatarUrl ?? "")}";

            return Redirect(frontendUrl);
        }

        // ── Cookie Helper ──────────────────────────────────────────
        private void SetTokenCookies(string accessToken, string refreshToken)
        {
            // Development / Testing 走 http，不能設 Secure；其他環境一律 Secure
            // 前端透過 Vite Proxy / Vercel Rewrites 跟後端同源，所以用 Lax 即可
            var secure = !_env.IsDevelopment() && !_env.IsEnvironment("Testing");

            Response.Cookies.Append(AccessTokenCookie, accessToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(2)
            });

            Response.Cookies.Append(RefreshTokenCookie, refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = secure,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(180)
            });
        }

        private void DeleteTokenCookies()
        {
            Response.Cookies.Delete(AccessTokenCookie);
            Response.Cookies.Delete(RefreshTokenCookie);
        }
    }
}
