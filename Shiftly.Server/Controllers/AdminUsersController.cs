using System;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shiftly.Server.Services;
using Shiftly.Shared.DTOs;
using Shiftly.Shared.Interfaces;

namespace Shiftly.Server.Controllers
{
    [ApiController]
    [Route("api/admin/users")]
    [SupportedOSPlatform("windows")]
    public class AdminUsersController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ShiftlyService _shiftlyService;
        private readonly TokenService _tokenService;

        public AdminUsersController(IAuthService authService, ShiftlyService shiftlyService, TokenService tokenService)
        {
            _authService = authService;
            _shiftlyService = shiftlyService;
            _tokenService = tokenService;
        }

        private bool TryResolveRole(string? headerRole, out string resolvedRole, out IActionResult? errorResult)
        {
            resolvedRole = headerRole ?? string.Empty;
            errorResult = null;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                string headerValue = authHeader.ToString();
                if (!headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    errorResult = Unauthorized("401 Unauthorized: פורמט אסימון לא תקין.");
                    return false;
                }

                string token = headerValue.Substring("Bearer ".Length).Trim();
                if (!_tokenService.TryGetUserId(token, out int userId))
                {
                    errorResult = Unauthorized("401 Unauthorized: יש להתחבר למערכת עם אסימון בתוקף.");
                    return false;
                }

                var user = _shiftlyService.GetUserById(userId);
                if (user == null)
                {
                    errorResult = Unauthorized("401 Unauthorized: המשתמש לא נמצא או שאינו פעיל.");
                    return false;
                }

                resolvedRole = user.RoleName;
                return true;
            }

            if (string.IsNullOrWhiteSpace(resolvedRole))
            {
                errorResult = Unauthorized("401 Unauthorized: חובה להתחבר למערכת.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// שליפת רשימת כל העובדים - שמור ל-HRAdmin בלבד (SEC-M08)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAllUsers([FromHeader(Name = "X-User-Role")] string? role)
        {
            if (!TryResolveRole(role, out string resolvedRole, out var errorResult))
                return errorResult!;

            if (resolvedRole != "HRAdmin")
            {
                return StatusCode(403, "403 Forbidden: גישה נדחתה: פעולה זו מורשית למנהל כוח אדם (HRAdmin) בלבד.");
            }

            var users = await _authService.GetAllUsersAsync();
            return Ok(users);
        }

        /// <summary>
        /// עדכון הרשאת משתמש (Worker/ShiftManager/HRAdmin) - שמור ל-HRAdmin בלבד (SEC-M13)
        /// </summary>
        [HttpPut("{id}/role")]
        public async Task<IActionResult> UpdateUserRole(int id, [FromBody] UpdateRoleDTO dto, [FromHeader(Name = "X-User-Role")] string? role)
        {
            if (!TryResolveRole(role, out string resolvedRole, out var errorResult))
                return errorResult!;

            if (resolvedRole != "HRAdmin")
            {
                return StatusCode(403, "403 Forbidden: גישה נדחתה: שינוי תפקיד שמור לאדמין בלבד.");
            }

            var success = await _authService.UpdateUserRoleAsync(id, dto.RoleId);
            if (!success)
            {
                return NotFound("המשתמש המבוקש לא נמצא במסד הנתונים.");
            }

            return Ok("תפקיד המשתמש עודכן בהצלחה במסד הנתונים.");
        }

        /// <summary>
        /// שינוי סטטוס פעיל/מושעה של עובד (FR-06/FR-07)
        /// </summary>
        [HttpPut("{id}/status")]
        public async Task<IActionResult> ToggleUserStatus(int id, [FromBody] bool isActive)
        {
            bool updated = await _authService.UpdateUserStatusAsync(id, isActive);
            if (!updated) return NotFound();
            return Ok(new { message = "Status updated successfully", isActive });
        }
    }
}
