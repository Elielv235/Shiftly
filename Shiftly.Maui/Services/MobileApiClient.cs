using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Devices;
using Shiftly.Shared.DTOs;

namespace Shiftly.Maui.Services
{
    /// <summary>
    /// Central REST API client for Shiftly.Maui (Stage 8).
    /// Strict layered architecture: zero SQL, zero direct database connections, zero AI API keys.
    /// Authentication uses Authorization: Bearer &lt;Token&gt; exclusively.
    /// </summary>
    public class MobileApiClient
    {
        private const int ServerPort = 5148;

        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public string BaseUrl { get; }

        public LoginResponseDTO? CurrentUser { get; private set; }

        public bool IsAuthenticated => CurrentUser != null && !string.IsNullOrWhiteSpace(CurrentUser.Token);

        public MobileApiClient()
        {
            BaseUrl = DeviceInfo.Platform == DevicePlatform.Android
                ? $"http://10.0.2.2:{ServerPort}/"
                : $"http://localhost:{ServerPort}/";

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(15)
            };
        }

        public void SetGuestMode()
        {
            CurrentUser = null;
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        private void AttachAuthHeader(HttpRequestMessage request)
        {
            if (CurrentUser != null && !string.IsNullOrWhiteSpace(CurrentUser.Token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CurrentUser.Token);
            }
        }

        private static async Task EnsureSuccessOrThrowAsync(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            int code = (int)response.StatusCode;
            string rawBody = (await response.Content.ReadAsStringAsync()).Trim().Trim('"');

            string message = code switch
            {
                401 => string.IsNullOrWhiteSpace(rawBody)
                    ? "401 Unauthorized: פעולה זו מחייבת התחברות למערכת עם אסימון בתוקף."
                    : rawBody,
                403 => string.IsNullOrWhiteSpace(rawBody)
                    ? "403 Forbidden: אין לך הרשאה לביצוע פעולה זו."
                    : rawBody,
                400 => string.IsNullOrWhiteSpace(rawBody)
                    ? "400 Bad Request: הנתונים שנשלחו אינם תקינים."
                    : rawBody,
                _ => string.IsNullOrWhiteSpace(rawBody)
                    ? $"שגיאת שרת ({code})."
                    : rawBody
            };

            throw new InvalidOperationException(message);
        }

        // =========================================================================
        // AUTHENTICATION
        // =========================================================================

        public async Task<LoginResponseDTO> LoginAsync(string username, string password)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/Auth/login")
            {
                Content = JsonContent.Create(new LoginRequestDTO
                {
                    Username = username.Trim(),
                    Password = password
                })
            };

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            var result = await response.Content.ReadFromJsonAsync<LoginResponseDTO>(_jsonOptions)
                ?? throw new InvalidOperationException("תשובת התחברות לא תקינה מהשרת.");

            CurrentUser = result;
            return result;
        }

        public async Task<string> RegisterAsync(UserRegisterDTO dto)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/Auth/register")
            {
                Content = JsonContent.Create(dto)
            };

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return (await response.Content.ReadAsStringAsync()).Trim().Trim('"');
        }

        // =========================================================================
        // AVAILABILITIES (Cycle 2)
        // =========================================================================

        public async Task<List<AvailabilityViewDTO>> GetAvailabilitiesAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/availabilities/branch");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<AvailabilityViewDTO>>(_jsonOptions) ?? new();
        }

        public async Task SubmitAvailabilityAsync(DateTime targetDate, bool canWorkMorning, bool canWorkEvening, string? notes)
        {
            if (CurrentUser == null || CurrentUser.UserId <= 0)
            {
                throw new InvalidOperationException("401 Unauthorized: אורח אינו רשאי להגיש אילוצי זמינות. יש להתחבר כעובד.");
            }

            var dto = new WorkerAvailabilityDTO
            {
                UserId = CurrentUser.UserId,
                TargetDate = targetDate,
                CanWorkMorning = canWorkMorning,
                CanWorkEvening = canWorkEvening,
                Notes = notes
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/availabilities/submit")
            {
                Content = JsonContent.Create(dto)
            };
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);
        }

        // =========================================================================
        // SHIFT SWAPS & ASSIGNMENTS (Cycle 3)
        // =========================================================================

        public async Task<List<WorkerShiftAssignmentDto>> GetMyAssignmentsAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/shiftswaps/my-assignments");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<WorkerShiftAssignmentDto>>(_jsonOptions) ?? new();
        }

        public async Task<List<CoworkerOptionDto>> GetCoworkersAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/shiftswaps/coworkers");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<CoworkerOptionDto>>(_jsonOptions) ?? new();
        }

        public async Task<List<ShiftSwapItemDto>> GetShiftSwapsAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/shiftswaps/pending");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<ShiftSwapItemDto>>(_jsonOptions) ?? new();
        }

        public async Task CreateShiftSwapAsync(int assignmentId, int targetUserId, string reason)
        {
            var dto = new ShiftSwapRequestCreateDto
            {
                AssignmentId = assignmentId,
                RequesterUserId = CurrentUser?.UserId ?? 0,
                TargetUserId = targetUserId,
                Reason = reason
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/shiftswaps")
            {
                Content = JsonContent.Create(dto)
            };
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);
        }

        public async Task ReviewShiftSwapAsync(int swapId, bool isApproved)
        {
            var dto = new ShiftSwapReviewDto
            {
                SwapId = swapId,
                IsApproved = isApproved,
                ReviewerUserId = CurrentUser?.UserId ?? 0
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/shiftswaps/review")
            {
                Content = JsonContent.Create(dto)
            };
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);
        }

        // =========================================================================
        // SUPPLY ORDERS (Cycle 3)
        // =========================================================================

        public async Task<List<SupplyOrderItemDto>> GetSupplyOrdersAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/supplyorders");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<SupplyOrderItemDto>>(_jsonOptions) ?? new();
        }

        public async Task<SupplyOrderItemDto?> CreateSupplyOrderAsync(string itemsSummary, string? notes)
        {
            var dto = new SupplyOrderCreateDto
            {
                CreatedByUserId = CurrentUser?.UserId ?? 0,
                ItemsSummary = itemsSummary,
                Notes = notes
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, "api/supplyorders")
            {
                Content = JsonContent.Create(dto)
            };
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<SupplyOrderItemDto>(_jsonOptions);
        }

        public async Task UpdateSupplyOrderStatusAsync(int orderId, string newStatus)
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/supplyorders/{orderId}/status")
            {
                Content = new StringContent(JsonSerializer.Serialize(newStatus), Encoding.UTF8, "application/json")
            };
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);
        }

        // =========================================================================
        // ADMIN DASHBOARD & USERS (Cycle 1 & 2)
        // =========================================================================

        public async Task<DashboardStatsDTO> GetAdminDashboardStatsAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/stats");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<DashboardStatsDTO>(_jsonOptions) ?? new();
        }

        public async Task<List<UserListDTO>> GetAllUsersAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/users");
            AttachAuthHeader(request);

            var response = await _httpClient.SendAsync(request);
            await EnsureSuccessOrThrowAsync(response);

            return await response.Content.ReadFromJsonAsync<List<UserListDTO>>(_jsonOptions) ?? new();
        }
    }
}
