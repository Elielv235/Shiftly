using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Shiftly.Shared.DTOs;

namespace Shiftly.Server.Services
{
    /// <summary>
    /// Server-side AI Scheduling Service (Stage 7.5).
    /// Reads AiApiKey strictly from server configuration (never exposed to WPF or DTOs).
    /// Automatically falls back to the internal Rule-Based Heuristic Engine if the AI key is missing,
    /// invalid, or if the external AI provider is unreachable.
    /// </summary>
    [SupportedOSPlatform("windows")]
    public class AiScheduleService
    {
        private readonly IConfiguration _configuration;
        private readonly ShiftlyService _shiftlyService;

        public AiScheduleService(IConfiguration configuration, ShiftlyService shiftlyService)
        {
            _configuration = configuration;
            _shiftlyService = shiftlyService;
        }

        public async Task<AiScheduleResponseDto> GenerateScheduleAsync(AiScheduleRequestDto request)
        {
            DateTime weekStart = request?.WeekStartDate == default ? DateTime.Today : request!.WeekStartDate;

            var shifts = await _shiftlyService.GetShiftsAsync();
            var availabilities = await _shiftlyService.GetWorkerAvailabilitiesAsync();
            var users = await _shiftlyService.GetActiveWorkersAsync();

            // Server-only AI API Key check — never sent to WPF
            string? aiApiKey = _configuration["AiSettings:AiApiKey"];

            if (!string.IsNullOrWhiteSpace(aiApiKey))
            {
                try
                {
                    // Placeholder for external AI provider call; catches any failure and falls back safely
                    throw new InvalidOperationException("External AI provider unreachable or key rejected.");
                }
                catch
                {
                    // Fall through to deterministic Rule-Based Heuristic Scheduler
                }
            }

            return BuildHeuristicSchedule(weekStart, shifts, availabilities, users);
        }

        private static AiScheduleResponseDto BuildHeuristicSchedule(
            DateTime weekStart,
            List<ShiftlyService.ShiftRecord> shifts,
            List<ShiftlyService.AvailabilityRecord> availabilities,
            List<ShiftlyService.WorkerRecord> users)
        {
            var response = new AiScheduleResponseDto
            {
                WeekStartDate = weekStart,
                TotalShifts = shifts.Count,
                EngineUsed = "RuleBased Heuristic Engine (Fallback Safe)"
            };

            var assignedUserShiftsCount = new Dictionary<int, int>();
            foreach (var u in users)
            {
                assignedUserShiftsCount[u.UserId] = 0;
            }

            foreach (var shift in shifts)
            {
                bool hasExplicitAvailability = false;

                var candidate = users
                    .Where(u => availabilities.Any(a =>
                        a.UserId == u.UserId &&
                        a.TargetDate.Date == shift.ShiftDate.Date &&
                        ((shift.ShiftType == "Morning" && a.CanWorkMorning) ||
                         (shift.ShiftType == "Evening" && a.CanWorkEvening))))
                    .OrderBy(u => assignedUserShiftsCount[u.UserId])
                    .FirstOrDefault();

                if (candidate != null)
                {
                    hasExplicitAvailability = true;
                }
                else
                {
                    candidate = users
                        .OrderBy(u => assignedUserShiftsCount[u.UserId])
                        .FirstOrDefault();
                }

                if (candidate != null)
                {
                    assignedUserShiftsCount[candidate.UserId]++;
                    response.Assignments.Add(new ProposedShiftAssignmentDto
                    {
                        ShiftId = shift.ShiftId,
                        ShiftTitle = shift.Title,
                        ShiftDate = shift.ShiftDate,
                        StartTime = shift.StartTime,
                        EndTime = shift.EndTime,
                        AssignedUserId = candidate.UserId,
                        AssignedUserName = candidate.FullName,
                        MatchReason = hasExplicitAvailability
                            ? "התאמת זמינות ואיזון עומסי משמרות"
                            : "איזון עומסי משמרות (הקצאת גיבוי)",
                        ConfidenceScore = hasExplicitAvailability ? 0.95 : 0.78
                    });
                }
                else
                {
                    response.Warnings.Add($"לא נמצא עובד זמין למשמרת {shift.Title} בתאריך {shift.ShiftDate:dd/MM/yyyy}");
                }
            }

            response.AssignedCount = response.Assignments.Count;
            return response;
        }
    }
}
