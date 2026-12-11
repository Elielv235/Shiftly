using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Shiftly.Shared.DTOs;
using Shiftly.Shared.Interfaces;

namespace Shiftly.Server.Controllers
{
    /// <summary>
    /// REST API controller for Cycle 3 SupplyOrders.
    /// Delegates all DB and role-authorization logic to IShiftlyService (zero direct DB access in controller).
    /// </summary>
    [ApiController]
    [Route("api/supplyorders")]
    public class SupplyOrdersController : ControllerBase
    {
        private readonly IShiftlyService _shiftlyService;
        private readonly Shiftly.Server.Services.TokenService _tokenService;

        public SupplyOrdersController(IShiftlyService shiftlyService, Shiftly.Server.Services.TokenService tokenService)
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

        [HttpGet]
        public async Task<IActionResult> GetSupplyOrders()
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת.");

            var result = await _shiftlyService.GetSupplyOrdersAsync(userId);
            return result.Success ? Ok(result.Data) : StatusCode(result.StatusCode, result.Message);
        }

        [HttpPost]
        public async Task<IActionResult> CreateSupplyOrder([FromBody] SupplyOrderCreateDto dto)
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת.");

            var result = await _shiftlyService.CreateSupplyOrderAsync(userId, dto);
            return result.Success
                ? Ok(result.Data)
                : StatusCode(result.StatusCode, result.Message);
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateSupplyOrderStatus(int id, [FromBody] string status)
        {
            if (!TryGetAuthenticatedUserId(out int userId))
                return Unauthorized("גישה לא מאומתת (401): יש להתחבר למערכת.");

            var result = await _shiftlyService.UpdateSupplyOrderStatusAsync(userId, id, status);
            return result.Success
                ? Ok(new { message = result.Message })
                : StatusCode(result.StatusCode, result.Message);
        }
    }
}
