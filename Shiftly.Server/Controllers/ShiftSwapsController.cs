using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shiftly.Shared.DTOs;
using Shiftly.Shared.Interfaces;

namespace Shiftly.Server.Controllers
{
    /// <summary>
    /// REST API controller for Cycle 3 ShiftSwapRequests and Worker Assignments.
    /// Delegates all DB and authorization logic to IShiftlyService (zero direct DB access in controller).
    /// </summary>
    [ApiController]
    [Route("api/shiftswaps")]
    public class ShiftSwapsController : ControllerBase
    {
        private readonly IShiftlyService _shiftlyService;
        private readonly Shiftly.Server.Services.TokenService _tokenService;

        public ShiftSwapsController(IShiftlyService shiftlyService, Shiftly.Server.Services.TokenService tokenService)
        {
            _shiftlyService = shiftlyService;
            _tokenService = tokenService;
        }

        private bool TryGetAuthenticatedUserId(out int userId)
        {
            userId = 0;
            if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
                return false;

            string headerValue = authHeader.ToString();
            if (string.IsNullOrWhiteSpace(headerValue) || !headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return false;

            string token = headerValue.Substring("Bearer ".Length).Trim();
            return _tokenService.TryGetUserId(token, out userId) && userId > 0;
        }

        [HttpGet("my-assignments")]
        public async Task<IActionResult> GetMyAssignments()
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): חסר מזהה משתמש מחובר.");

            var result = await _shiftlyService.GetWorkerAssignmentsAsync(userId);
            return result.Success ? Ok(result.Data) : StatusCode(result.StatusCode, result.Message);
        }

        [HttpGet("coworkers")]
        public async Task<IActionResult> GetSwapTargetWorkers()
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): חסר מזהה משתמש מחובר.");

            var result = await _shiftlyService.GetSwapTargetWorkersAsync(userId);
            return result.Success ? Ok(result.Data) : StatusCode(result.StatusCode, result.Message);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitSwapRequest([FromBody] ShiftSwapRequestCreateDto dto)
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת לפני הגשת בקשת החלפה.");

            var result = await _shiftlyService.SubmitShiftSwapRequestAsync(userId, dto);
            return result.Success
                ? Ok(new { message = result.Message })
                : StatusCode(result.StatusCode, result.Message);
        }

        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingSwaps()
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת.");

            var result = await _shiftlyService.GetPendingShiftSwapRequestsAsync(userId);
            return result.Success ? Ok(result.Data) : StatusCode(result.StatusCode, result.Message);
        }

        [HttpPost("review")]
        public async Task<IActionResult> ReviewSwapRequest([FromBody] ShiftSwapReviewDto dto)
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת.");

            var result = await _shiftlyService.ReviewShiftSwapRequestAsync(userId, dto);
            return result.Success
                ? Ok(new { message = result.Message })
                : StatusCode(result.StatusCode, result.Message);
        }
    }
}
