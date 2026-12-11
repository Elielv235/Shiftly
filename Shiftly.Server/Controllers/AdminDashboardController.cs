using System;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shiftly.Server.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Server.Controllers
{
    [ApiController]
    [Route("api/admin")]
    [SupportedOSPlatform("windows")]
    public class AdminDashboardController : ControllerBase
    {
        private readonly BranchService _branchService;
        private readonly ShiftlyService _shiftlyService;
        private readonly TokenService _tokenService;

        public AdminDashboardController(BranchService branchService, ShiftlyService shiftlyService, TokenService tokenService)
        {
            _branchService = branchService;
            _shiftlyService = shiftlyService;
            _tokenService = tokenService;
        }

        [HttpGet("stats")]
        public async Task<ActionResult<DashboardStatsDTO>> GetDashboardStats([FromHeader(Name = "X-User-Role")] string? userRole)
        {
            string? resolvedRole = userRole;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                string headerValue = authHeader.ToString();
                if (!headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    return Unauthorized("401 Unauthorized: פורמט אסימון לא תקין.");

                string token = headerValue.Substring("Bearer ".Length).Trim();
                if (!_tokenService.TryGetUserId(token, out int userId))
                    return Unauthorized("401 Unauthorized: יש להתחבר למערכת עם אסימון בתוקף.");

                var user = _shiftlyService.GetUserById(userId);
                if (user == null)
                    return Unauthorized("401 Unauthorized: המשתמש לא נמצא או שאינו פעיל.");

                resolvedRole = user.RoleName;
            }
            else if (string.IsNullOrWhiteSpace(resolvedRole))
            {
                return Unauthorized("401 Unauthorized: חובה להתחבר למערכת.");
            }

            // SEC-M08: Strict backend enforcement. Non-HRAdmin requests return 403 Forbidden.
            if (resolvedRole != "HRAdmin")
            {
                return StatusCode(403, "403 Forbidden: גישה נדחתה. נדרשת הרשאת HRAdmin.");
            }

            var stats = await _branchService.GetDashboardStatsAsync();
            return Ok(stats);
        }
    }
}
