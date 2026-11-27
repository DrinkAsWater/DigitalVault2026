using DigitalProject.Interface.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalProject.Controllers
{
    [ApiController]
    [Route("api/admin/stats")]
    [Authorize(Policy = "AdminOnly")]
    public class AdminStatsController : BaseController
    {
        private readonly IAdminStatsService _statsService;

        public AdminStatsController(IAdminStatsService statsService)
        {
            _statsService = statsService;
        }

        // GET /api/admin/stats
        [HttpGet]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _statsService.GetStatsAsync();
            return Ok(stats);
        }
    }
}
