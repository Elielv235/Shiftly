using System;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shiftly.Server.Services;
using Shiftly.Shared.DTOs;

namespace Shiftly.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [SupportedOSPlatform("windows")]
    public class AiScheduleController : ControllerBase
    {
        private readonly AiScheduleService _aiScheduleService;
        private readonly ShiftlyService _shiftlyService;
        private readonly TokenService _tokenService;

        public AiScheduleController(AiScheduleService aiScheduleService, ShiftlyService shiftlyService, TokenService tokenService)
        {
            _aiScheduleService = aiScheduleService;
            _shiftlyService = shiftlyService;
            _tokenService = tokenService;
        }

        private bool TryGetAuthenticatedUser(out int userId, out string userRole)
        {
            userId = 0;
            userRole = string.Empty;

            if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
                return false;

            string headerValue = authHeader.ToString();
            if (string.IsNullOrWhiteSpace(headerValue) || !headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return false;

            string token = headerValue.Substring("Bearer ".Length).Trim();
            if (!_tokenService.TryGetUserId(token, out userId))
                return false;

            var user = _shiftlyService.GetUserById(userId);
            if (user == null) return false;

            userRole = user.RoleName;
            return true;
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateSchedule([FromBody] AiScheduleRequestDto request)
        {
            if (!TryGetAuthenticatedUser(out _, out string userRole))
            {
                return Unauthorized("401 Unauthorized: חובה להתחבר למערכת עם אסימון בתוקף.");
            }

            if (userRole != "ShiftManager" && userRole != "HRAdmin")
            {
                return StatusCode(403, "403 Forbidden: הפעלת בינה לשיבוץ משמרות מותרת למנהלים בלבד.");
            }

            try
            {
                var result = await _aiScheduleService.GenerateScheduleAsync(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"שגיאת שרת בעיבוד בינה מלאכותית: {ex.Message}");
            }
        }

        [HttpPost("commit")]
        public async Task<IActionResult> CommitSchedule([FromBody] CommitScheduleRequestDto request)
        {
            if (!TryGetAuthenticatedUser(out int userId, out string userRole))
            {
                return Unauthorized("401 Unauthorized: חובה להתחבר למערכת.");
            }

            if (userRole != "ShiftManager" && userRole != "HRAdmin")
            {
                return StatusCode(403, "403 Forbidden: רק מנהל רשאי לאשר ולשמור שיבוצי משמרות במסד.");
            }

            await _shiftlyService.SaveShiftAssignmentsAsync(userId, request.Assignments);
            return Ok(new { Message = "כל השיבוצים נשמרו בהצלחה במסד הנתונים." });
        }
    }
}
