using DigitalProject.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace DigitalProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BaseController : ControllerBase
    {
        // 可能未登入的端點用這個（取不到回傳 null）
        protected Guid? GetUserId()
        {
            var userIdStr = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                         ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(userIdStr, out var userId) ? userId : null;
        }

        // 需要登入的端點一律用這個取得使用者 ID：取不到就丟 401，
        // 避免用 null-forgiving 寫法（如 GetUserId()!.Value）在未登入時變成未預期的 500
        protected Guid CurrentUserId =>
            GetUserId() ?? throw new AppException("未授權，請先登入", 401);
    }
}
