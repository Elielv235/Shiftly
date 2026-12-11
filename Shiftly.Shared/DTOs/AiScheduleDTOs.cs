using System;
using System.Collections.Generic;

namespace Shiftly.Shared.DTOs
{
    public class AiScheduleRequestDto
    {
        public DateTime WeekStartDate { get; set; }
        public int BranchId { get; set; } = 1;
    }

    public class ProposedShiftAssignmentDto
    {
        public int ShiftId { get; set; }
        public string ShiftTitle { get; set; } = string.Empty;
        public DateTime ShiftDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int AssignedUserId { get; set; }
        public string AssignedUserName { get; set; } = string.Empty;
        public string MatchReason { get; set; } = string.Empty;
        public double ConfidenceScore { get; set; }
    }

    public class AiScheduleResponseDto
    {
        public DateTime WeekStartDate { get; set; }
        public int TotalShifts { get; set; }
        public int AssignedCount { get; set; }
        public string EngineUsed { get; set; } = string.Empty;
        public List<ProposedShiftAssignmentDto> Assignments { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class CommitScheduleRequestDto
    {
        public List<ProposedShiftAssignmentDto> Assignments { get; set; } = new();
    }
}
