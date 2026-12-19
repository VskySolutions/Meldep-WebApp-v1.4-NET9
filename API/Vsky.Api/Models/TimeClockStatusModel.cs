using System.Collections.Generic;

namespace Vsky.Api.Models
{
    /// <summary>
    /// The Time In - Out card in one answer. Instants travel as Unix milliseconds (for the live counters and
    /// the timeline) beside ready-made site-time text (for display), and durations as whole seconds, so nothing
    /// here depends on the date and time converters of the API.
    /// </summary>
    public class TimeClockStatusModel
    {
        /// <summary>
        /// NotStarted (no session today), Working, OnBreak, or Completed (the day's latest session is timed out;
        /// the employee may time in again, which starts a new session).
        /// </summary>
        public string State { get; set; }
        /// <summary>The current session: the open one, or the day's latest when all are timed out.</summary>
        public string SessionId { get; set; }
        /// <summary>1 for the day's first session, 2 for the second, ...</summary>
        public int SessionNumber { get; set; }
        /// <summary>False when the signed-in user has no employee record: nothing can be clocked.</summary>
        public bool HasEmployee { get; set; } = true;
        /// <summary>
        /// From appsettings.json ("TimeClock:OnlyTimeInTimeOut"): the card offers Time In and Time Out only,
        /// with every break action hidden.
        /// </summary>
        public bool OnlyTimeInTimeOut { get; set; }
        /// <summary>Still timed in after 16 hours: the time-out was forgotten.</summary>
        public bool IsOverdue { get; set; }

        /// <summary>The server's clock when this was measured; the page counts on from here.</summary>
        public long ServerNowMs { get; set; }
        public long? TimeInMs { get; set; }
        public long? TimeOutMs { get; set; }
        public string TimeInDateText { get; set; }
        public string TimeInText { get; set; }
        public string TimeOutDateText { get; set; }
        public string TimeOutText { get; set; }

        /// <summary>
        /// The current session only: total session (time in to time out, or to now), total break and net
        /// working time. The day's figures are the Day* fields.
        /// </summary>
        public int GrossSeconds { get; set; }
        public int BreakSeconds { get; set; }
        public int WorkedSeconds { get; set; }
        public string GrossText { get; set; }
        public string BreakText { get; set; }
        public string WorkedText { get; set; }
        /// <summary>The number of breaks taken in the session (a running one included).</summary>
        public int BreakCount { get; set; }
        /// <summary>The note written at the time-out, if any.</summary>
        public string TimeOutNote { get; set; }

        /// <summary>
        /// The whole day, every session added up: session time, break time and net working time (each session's
        /// working time = its session time − its breaks), with the number of sessions and breaks.
        /// </summary>
        public int SessionCount { get; set; }
        public int DayGrossSeconds { get; set; }
        public int DayBreakSeconds { get; set; }
        public int DayWorkedSeconds { get; set; }
        public int DayBreakCount { get; set; }
        public string DayDateText { get; set; }
        /// <summary>The day's first time-in and, once every session is timed out, its last time-out.</summary>
        public string FirstTimeInText { get; set; }
        public string LastTimeOutText { get; set; }
        /// <summary>Every session of the day, in the order they were timed in.</summary>
        public List<TimeClockSessionModel> Sessions { get; set; } = new List<TimeClockSessionModel>();

        /// <summary>
        /// The timesheet of the session's day. Time Out is allowed only once it is filled (at least one line with
        /// hours). TimesheetHours: the hours entered on it, as decimal hours and as "HH:mm".
        /// </summary>
        public bool TimesheetFilled { get; set; }
        public string TimesheetDate { get; set; }
        public string TimesheetDateText { get; set; }
        public decimal TimesheetHours { get; set; }
        public string TimesheetHoursText { get; set; }

        /// <summary>The reasons the Start Break dialog offers.</summary>
        public List<string> BreakReasons { get; set; } = new List<string>();

        /// <summary>The breaks of the current session.</summary>
        public List<TimeClockBreakModel> Breaks { get; set; } = new List<TimeClockBreakModel>();
    }

    /// <summary>One attendance session of the day, measured on its own.</summary>
    public class TimeClockSessionModel
    {
        public string Id { get; set; }
        public int Number { get; set; }
        /// <summary>Working, OnBreak or Completed.</summary>
        public string State { get; set; }
        public bool IsOpen { get; set; }
        public long TimeInMs { get; set; }
        public long? TimeOutMs { get; set; }
        public string TimeInText { get; set; }
        public string TimeOutText { get; set; }
        public int GrossSeconds { get; set; }
        public int BreakSeconds { get; set; }
        public int WorkedSeconds { get; set; }
        public int BreakCount { get; set; }
        public List<TimeClockBreakModel> Breaks { get; set; } = new List<TimeClockBreakModel>();
    }

    public class TimeClockBreakModel
    {
        public string Id { get; set; }
        public string Reason { get; set; }
        public long StartMs { get; set; }
        public long? EndMs { get; set; }
        public string StartText { get; set; }
        public string EndText { get; set; }
        public int Seconds { get; set; }
        public bool IsOpen { get; set; }
        /// <summary>Permission By: the employee the break was approved by / informed to (null on older breaks).</summary>
        public string ApproverById { get; set; }
        public string ApproverByName { get; set; }
    }

    /// <summary>What a time-out may carry: an optional note.</summary>
    public class TimeClockTimeOutModel
    {
        public string? Note { get; set; }
    }

    /// <summary>
    /// Starting a break: one of the offered reasons. For "Other", the employee's own words go in OtherReason
    /// (or the reason may be sent already as "Other: ...").
    /// </summary>
    public class TimeClockBreakStartModel
    {
        public string BreakReason { get; set; }
        public string OtherReason { get; set; }
        /// <summary>Permission By (required): an active employee of the site, as on the Movement Register's break.</summary>
        public string ApproverById { get; set; }
    }

    /// <summary>
    /// A Time In - Out break as the Movement Register shows it, beside its own Break entries. Read only: it stays a
    /// Time In - Out record. Dates and times are site-local text, as the register writes them.
    /// </summary>
    public class TimeClockMovementBreakModel
    {
        public string Id { get; set; }
        public string TimeInTimeOutId { get; set; }
        /// <summary>The site-local day the break started on, "MM/dd/yyyy".</summary>
        public string Date { get; set; }
        public string EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string Reason { get; set; }
        public string ApproverById { get; set; }
        public string ApproverByName { get; set; }
        /// <summary>"hh:mm tt", site time.</summary>
        public string StartText { get; set; }
        /// <summary>"hh:mm tt", site time; null while the break is running.</summary>
        public string EndText { get; set; }
        public bool IsOngoing { get; set; }
        /// <summary>The finished break's length in whole minutes (at least 1); null while it is running.</summary>
        public int? Minutes { get; set; }
        /// <summary>Minutes since the start, for a running break.</summary>
        public int? ElapsedMinutes { get; set; }
        /// <summary>The finished break's exact length in seconds; null while it is running.</summary>
        public int? DurationSeconds { get; set; }
        /// <summary>Seconds since the start at the time of the answer, for a running break (the page counts on).</summary>
        public int? ElapsedSeconds { get; set; }
        /// <summary>Seconds since 1970 of the start, to order the breaks.</summary>
        public long StartSortKey { get; set; }
    }
}
