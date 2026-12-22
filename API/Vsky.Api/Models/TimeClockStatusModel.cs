using System.Collections.Generic;

namespace Vsky.Api.Models
{
    /// <summary>
    /// The Time In - Out card in one answer: the latest Time In - Time Out only, with just what the card shows
    /// and counts on from. Times travel as ready-made site-time text and durations as whole seconds, so nothing
    /// here depends on the date and time converters of the API.
    /// </summary>
    public class TimeClockStatusModel
    {
        /// <summary>
        /// NotStarted (no time-in today), Working, OnBreak, or Completed (the latest time-in is timed out; the
        /// employee may time in again, which becomes the latest).
        /// </summary>
        public string State { get; set; }
        /// <summary>The latest Time In - Time Out record: the id the break and time-out actions are sent to.</summary>
        public string SessionId { get; set; }
        /// <summary>False when the signed-in user has no employee record: nothing can be clocked.</summary>
        public bool HasEmployee { get; set; } = true;
        /// <summary>
        /// From appsettings.json ("TimeClock:OnlyTimeInTimeOut"): the card offers Time In and Time Out only,
        /// with every break action hidden.
        /// </summary>
        public bool OnlyTimeInTimeOut { get; set; }
        /// <summary>Still timed in after 16 hours: the time-out was forgotten.</summary>
        public bool IsOverdue { get; set; }

        /// <summary>Site-local "MM/dd/yyyy" and "hh:mm tt"; the time-out ones are null while timed in.</summary>
        public string TimeInDateText { get; set; }
        public string TimeInText { get; set; }
        public string TimeOutDateText { get; set; }
        public string TimeOutText { get; set; }

        /// <summary>
        /// The latest record only (earlier ones of the day are not added in): total time (time in to time out,
        /// or to now), total break and net working time (total − breaks). The card counts on from these.
        /// </summary>
        public int GrossSeconds { get; set; }
        public int BreakSeconds { get; set; }
        public int WorkedSeconds { get; set; }

        /// <summary>
        /// The day's timesheet. TimesheetFilled, read while timed in: Time Out is allowed only once it is filled
        /// (at least one line with hours). TimesheetHoursText, read once timed out: its hours as "HH:mm".
        /// </summary>
        public bool TimesheetFilled { get; set; }
        public string TimesheetHoursText { get; set; }

        /// <summary>The reasons the Start Break dialog offers.</summary>
        public List<string> BreakReasons { get; set; } = new List<string>();

        /// <summary>The breaks of the latest record, oldest first.</summary>
        public List<TimeClockBreakModel> Breaks { get; set; } = new List<TimeClockBreakModel>();
    }

    public class TimeClockBreakModel
    {
        public string Id { get; set; }
        public string Reason { get; set; }
        /// <summary>Site-local "hh:mm tt"; EndText is null while the break runs.</summary>
        public string StartText { get; set; }
        public string EndText { get; set; }
        /// <summary>Its length in seconds (up to now while it runs).</summary>
        public int Seconds { get; set; }
        public bool IsOpen { get; set; }
        /// <summary>Permission By: the employee the break was approved by / informed to (null on older breaks).</summary>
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
