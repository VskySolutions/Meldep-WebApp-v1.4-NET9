using System;
using System.Collections.Generic;
using System.Linq;
using Vsky.Models;

namespace Vsky.Services.TimeInTimeOuts
{
    /// <summary>Where an employee is in the day's Time In - Out.</summary>
    public enum TimeClockState
    {
        /// <summary>No session to show: never timed in, or the last session ended on an earlier day.</summary>
        NotStarted,
        Working,
        OnBreak,
        /// <summary>Timed out today.</summary>
        Completed
    }

    /// <summary>One break as the summary counts it: inside the session, never overlapping another.</summary>
    public class TimeClockBreak
    {
        public string Id { get; set; }
        public string Reason { get; set; }
        public DateTime StartUtc { get; set; }
        /// <summary>Null while the break is running.</summary>
        public DateTime? EndUtc { get; set; }
        public bool IsOpen { get; set; }
        /// <summary>Seconds counted for this break (up to "now" while it runs).</summary>
        public int Seconds { get; set; }
        /// <summary>Permission By (null on breaks recorded before the field existed).</summary>
        public string ApproverById { get; set; }
        public string ApproverByName { get; set; }
    }

    /// <summary>A session measured at one moment. Gross = Break + Worked, always, to the second.</summary>
    public class TimeClockSummary
    {
        public TimeClockState State { get; set; }
        public DateTime? TimeInUtc { get; set; }
        public DateTime? TimeOutUtc { get; set; }
        /// <summary>Time in to time out (or to now while the session is open).</summary>
        public int GrossSeconds { get; set; }
        public int BreakSeconds { get; set; }
        /// <summary>Net working time: gross minus breaks, never below 0.</summary>
        public int WorkedSeconds { get; set; }
        /// <summary>Still timed in after <see cref="TimeClockRules.ForgottenAfter"/>: the time-out was forgotten.</summary>
        public bool IsOverdue { get; set; }
        public List<TimeClockBreak> Breaks { get; set; } = new List<TimeClockBreak>();
    }

    /// <summary>What a time-out writes on the session row.</summary>
    public class TimeClockTotals
    {
        public TimeSpan TotalHours { get; set; }
        public TimeSpan TotalBreak { get; set; }
        public TimeSpan ActualHours { get; set; }
    }

    /// <summary>
    /// Every rule of the Time In - Out in one place, as pure functions: how a session and its breaks are
    /// measured, what may be done in each state and why not, and what a time-out stores. Nothing here touches
    /// the database or the clock; "now" is always passed in.
    ///
    /// Breaks are measured only from their real timestamps (BreakOut = started, BreakIn = ended). There is no
    /// fixed-length break, no cancelling a break and no back-dated break: working hours are always
    /// total session time minus the time actually spent on breaks.
    /// </summary>
    public static class TimeClockRules
    {
        /// <summary>The TotalHours/TotalBreak/ActualHours columns are SQL "time": they cannot hold a full day.</summary>
        public static readonly TimeSpan MaxStored = new TimeSpan(23, 59, 59);

        /// <summary>A session still open after this long is a forgotten time-out (the Attendance Register's rule).</summary>
        public static readonly TimeSpan ForgottenAfter = TimeSpan.FromHours(16);

        /// <summary>The break reasons offered in the Start Break dialog.</summary>
        public static readonly string[] BreakReasons = { "Commute Break", "Walking Break", "Personal Break", "Other" };
        public const string OtherReason = "Other";
        /// <summary>An "Other" break is stored as "Other: &lt;what the employee typed&gt;".</summary>
        public const string OtherPrefix = "Other: ";
        public const int OtherTextMaxLength = 80;

        public const string NoEmployee = "Employee not found. Please create employee.";
        public const string AlreadyTimedIn = "You are already timed in. Time out before timing in again.";
        public const string NotTimedIn = "Please Time In first.";
        public const string AlreadyTimedOut = "This session is already timed out.";
        public const string NotYourSession = "This Time In - Out entry belongs to another employee.";
        public const string AlreadyOnBreak = "A break is already in progress. End it before starting another.";
        public const string NotOnBreak = "You are not on a break.";
        public const string SessionTooOld = "This session was left open for more than a day. Time out to close it, then time in again.";
        public const string ReasonRequired = "Please select a break reason.";
        public const string ReasonInvalid = "Please select a valid break reason: Commute Break, Walking Break, Personal Break or Other.";
        public const string OtherTextRequired = "Please enter a reason for your break.";
        public const string OtherTextTooLong = "The break reason can be at most 80 characters.";
        public const string PermissionByRequired = "Permission By is required.";
        public const string PermissionByInvalid = "Please select Permission By from the list of active employees.";
        public const string EndBreakFirst = "Please end your active break before marking Time Out.";
        public const string TimesheetRequired = "Please complete your timesheet for today before marking Time Out.";
        public const int NoteMaxLength = 500;
        public const string NoteTooLong = "The time-out note can be at most 500 characters.";
        public const string BreaksTurnedOff = "Breaks are turned off: only Time In and Time Out are in use.";

        #region Instants
        /// <summary>Clock arithmetic is done on whole seconds, so the parts always add up to the total.</summary>
        public static DateTime TruncateToSecond(DateTime value)
        {
            return value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
        }

        /// <summary>The UTC instant of the time-in: the session stores its date and its time of day apart.</summary>
        public static DateTime? TimeInUtcOf(TimeInTimeOut session)
        {
            return session?.TimeInDate == null ? (DateTime?)null : session.TimeInDate.Value.Date.Add(session.TimeIn);
        }

        /// <summary>The UTC instant of the time-out; null while the session is open.</summary>
        public static DateTime? TimeOutUtcOf(TimeInTimeOut session)
        {
            return session?.TimeOutDate == null ? (DateTime?)null : session.TimeOutDate.Value.Date.Add(session.TimeOut);
        }

        public static bool IsOpen(TimeInTimeOut session)
        {
            return session != null && session.TimeInDate != null && session.TimeOutDate == null;
        }
        #endregion

        #region Summary
        /// <summary>
        /// Measures a session at <paramref name="nowUtc"/>. Each break is cut to the session (it cannot start
        /// before the time-in or end after the time-out), a running break counts up to now, and breaks that
        /// overlap are counted once.
        /// </summary>
        public static TimeClockSummary Summarize(TimeInTimeOut session, IEnumerable<TimeInTimeOutBreakDetail> breaks, DateTime nowUtc)
        {
            var summary = new TimeClockSummary { State = TimeClockState.NotStarted };

            var timeIn = TimeInUtcOf(session);
            if (timeIn == null)
                return summary;

            var start = TruncateToSecond(timeIn.Value);
            var timeOut = TimeOutUtcOf(session);
            var open = timeOut == null;

            // A time-out before the time-in (a corrected clock, bad data) counts as no time at all.
            var end = TruncateToSecond(open ? nowUtc : timeOut.Value);
            if (end < start) end = start;
            if (end - start > MaxStored) end = start.Add(MaxStored);

            summary.TimeInUtc = start;
            summary.TimeOutUtc = open ? (DateTime?)null : end;
            summary.GrossSeconds = (int)(end - start).TotalSeconds;
            summary.IsOverdue = open && TruncateToSecond(nowUtc) - start >= ForgottenAfter;

            var cursor = start;
            var rows = (breaks ?? Enumerable.Empty<TimeInTimeOutBreakDetail>())
                .Where(IsCounted)
                .OrderBy(b => b.BreakOut.Value)
                .ThenBy(b => b.CreatedOnUtc);

            foreach (var row in rows)
            {
                // Only an open session can have a running break; on a closed one it ended at the time-out.
                var running = row.BreakIn == null && open;

                var breakStart = Clamp(TruncateToSecond(row.BreakOut.Value), cursor, end);
                var breakEnd = Clamp(row.BreakIn == null ? end : TruncateToSecond(row.BreakIn.Value), breakStart, end);

                summary.Breaks.Add(new TimeClockBreak
                {
                    Id = row.Id,
                    Reason = CleanStoredReason(row.BreakReason),
                    StartUtc = breakStart,
                    EndUtc = running ? (DateTime?)null : breakEnd,
                    IsOpen = running,
                    Seconds = (int)(breakEnd - breakStart).TotalSeconds,
                    ApproverById = row.ApproverById,
                    ApproverByName = string.IsNullOrWhiteSpace(row.ApproverByName) ? null : row.ApproverByName.Trim()
                });

                cursor = breakEnd;
            }

            summary.BreakSeconds = Math.Min(summary.GrossSeconds, summary.Breaks.Sum(b => b.Seconds));
            summary.WorkedSeconds = Math.Max(0, summary.GrossSeconds - summary.BreakSeconds);
            summary.State = !open
                ? TimeClockState.Completed
                : summary.Breaks.Any(b => b.IsOpen) ? TimeClockState.OnBreak : TimeClockState.Working;

            return summary;
        }

        /// <summary>
        /// A break row that counts: started, not deleted, and not a zero-length row. Older versions of the card
        /// wrote a cancelled break as BreakIn = BreakOut; such rows took no time and are not breaks taken.
        /// </summary>
        public static bool IsCounted(TimeInTimeOutBreakDetail row)
        {
            return row != null && !row.Deleted && row.BreakOut != null && row.BreakIn != row.BreakOut;
        }

        /// <summary>
        /// The site-local day the card shows: the day of the open session's time-in while one is open (a session
        /// left open past midnight still belongs to the day it began), otherwise today.
        /// </summary>
        public static DateTime AttendanceDay(TimeInTimeOut latest, TimeZoneInfo zone, DateTime nowUtc)
        {
            var timeIn = TimeInUtcOf(latest);
            return IsOpen(latest) && timeIn != null ? ToLocal(timeIn.Value, zone).Date : ToLocal(nowUtc, zone).Date;
        }

        /// <summary>
        /// The sessions of one site-local day, in the order they were timed in: those timed in or timed out on
        /// <paramref name="day"/> (a session that ran past midnight shows on both days), plus the latest session
        /// when it is still open.
        /// </summary>
        public static List<TimeInTimeOut> SessionsOfDay(IEnumerable<TimeInTimeOut> sessions, TimeInTimeOut latest, DateTime day, TimeZoneInfo zone)
        {
            bool OnDay(DateTime? utc) => utc != null && ToLocal(utc.Value, zone).Date == day.Date;
            var list = (sessions ?? Enumerable.Empty<TimeInTimeOut>())
                .Where(s => OnDay(TimeInUtcOf(s)) || OnDay(TimeOutUtcOf(s)))
                .ToList();
            if (IsOpen(latest) && list.All(s => s.Id != latest.Id))
                list.Add(latest);

            return list
                .GroupBy(s => s.Id).Select(g => g.First())
                .OrderBy(s => TimeInUtcOf(s))
                .ThenBy(s => s.CreatedOnUtc)
                .ToList();
        }

        /// <summary>
        /// A session that ended on an earlier day (site-local) is yesterday's news: the card starts the new day
        /// empty instead of showing those hours as today's.
        /// </summary>
        public static bool IsFromEarlierDay(DateTime timeOutLocal, DateTime nowLocal)
        {
            return timeOutLocal.Date < nowLocal.Date;
        }
        #endregion

        #region What may be done
        /// <summary>
        /// Null when a new time-in may be made; otherwise the sentence to refuse it with. An employee may time in
        /// any number of times a day, each time-in starting a new session, but never while a session is open.
        /// </summary>
        public static string RefuseTimeIn(string employeeId, TimeInTimeOut latest)
        {
            if (string.IsNullOrEmpty(employeeId)) return NoEmployee;
            return IsOpen(latest) ? AlreadyTimedIn : null;
        }

        /// <summary>
        /// Time Out needs an open session of the employee's own, no break running, and a filled timesheet for
        /// the session's day.
        /// </summary>
        public static string RefuseTimeOut(TimeInTimeOut session, string employeeId, IEnumerable<TimeInTimeOutBreakDetail> breaks, bool timesheetFilled, string note)
        {
            if (session == null || session.TimeInDate == null) return NotTimedIn;
            if (string.IsNullOrEmpty(employeeId) || session.EmployeeId != employeeId) return NotYourSession;
            if (session.TimeOutDate != null) return AlreadyTimedOut;
            if (OpenBreakOf(breaks) != null) return EndBreakFirst;
            if (!timesheetFilled) return TimesheetRequired;
            return (note ?? "").Trim().Length > NoteMaxLength ? NoteTooLong : null;
        }

        /// <summary>
        /// Whether a break may start now: an open session of the employee's own, with no break running (one
        /// active break at a time). The reason is checked apart, by <see cref="NormalizeReason"/>.
        /// </summary>
        public static string RefuseBreakStart(TimeInTimeOut session, string employeeId, IEnumerable<TimeInTimeOutBreakDetail> breaks, DateTime nowUtc)
        {
            var refusal = RefuseBreakChange(session, employeeId);
            if (refusal != null) return refusal;
            if (nowUtc - TimeInUtcOf(session).Value > MaxStored) return SessionTooOld;
            return OpenBreakOf(breaks) != null ? AlreadyOnBreak : null;
        }

        public static string RefuseBreakEnd(TimeInTimeOut session, string employeeId, IEnumerable<TimeInTimeOutBreakDetail> breaks)
        {
            var refusal = RefuseBreakChange(session, employeeId);
            if (refusal != null) return refusal;
            return OpenBreakOf(breaks) == null ? NotOnBreak : null;
        }

        /// <summary>
        /// A break reason is one of <see cref="BreakReasons"/>; "Other" carries the employee's own words, sent
        /// either as "Other: &lt;text&gt;" or as the reason "Other" with <paramref name="otherText"/>.
        /// </summary>
        public static string RefuseReason(string reason, string otherText = null)
        {
            return NormalizeReason(reason, otherText, out _);
        }

        /// <summary>The reason as it is stored ("Personal Break", "Other: Doctor visit"), or the refusal.</summary>
        public static string NormalizeReason(string reason, string otherText, out string stored)
        {
            stored = null;
            var text = (reason ?? "").Trim();
            if (text.Length == 0) return ReasonRequired;

            string other = null;
            if (string.Equals(text, OtherReason, StringComparison.OrdinalIgnoreCase))
                other = otherText ?? "";
            else if (text.StartsWith(OtherPrefix.TrimEnd(), StringComparison.OrdinalIgnoreCase) && text.Contains(':'))
                other = text.Substring(text.IndexOf(':') + 1);

            if (other != null)
            {
                other = other.Trim();
                if (other.Length == 0) return OtherTextRequired;
                if (other.Length > OtherTextMaxLength) return OtherTextTooLong;
                stored = OtherPrefix + other;
                return null;
            }

            var match = BreakReasons.FirstOrDefault(r => r != OtherReason && string.Equals(r, text, StringComparison.OrdinalIgnoreCase));
            if (match == null) return ReasonInvalid;
            stored = match;
            return null;
        }

        /// <summary>
        /// Permission By (who the break was approved by / informed to) is required, and must be one of the
        /// employees the Start Break dialog offers: the site's active employees, as on the Movement Register.
        /// </summary>
        public static string RefusePermissionBy(string approverById, IEnumerable<string> allowedEmployeeIds)
        {
            if (string.IsNullOrWhiteSpace(approverById)) return PermissionByRequired;
            return (allowedEmployeeIds ?? Enumerable.Empty<string>()).Contains(approverById) ? null : PermissionByInvalid;
        }

        private static string RefuseBreakChange(TimeInTimeOut session, string employeeId)
        {
            if (session == null || session.TimeInDate == null) return NotTimedIn;
            if (string.IsNullOrEmpty(employeeId) || session.EmployeeId != employeeId) return NotYourSession;
            return session.TimeOutDate != null ? AlreadyTimedOut : null;
        }

        /// <summary>The running break of a session, if any (the latest, should bad data hold more than one).</summary>
        public static TimeInTimeOutBreakDetail OpenBreakOf(IEnumerable<TimeInTimeOutBreakDetail> breaks)
        {
            return (breaks ?? Enumerable.Empty<TimeInTimeOutBreakDetail>())
                .Where(b => b != null && !b.Deleted && b.BreakOut != null && b.BreakIn == null)
                .OrderByDescending(b => b.BreakOut.Value)
                .FirstOrDefault();
        }

        /// <summary>The time-out note as it is stored: trimmed, and null when nothing was written.</summary>
        public static string CleanNote(string note)
        {
            return string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }

        /// <summary>
        /// The reason to show for a stored break. Rows written by older versions of the card may carry
        /// " | Cancelled: ..." or " | Manual" after the reason; only the reason itself is shown.
        /// </summary>
        public static string CleanStoredReason(string reason)
        {
            var text = reason ?? "";
            foreach (var marker in new[] { " | Cancelled: ", " | Manual" })
            {
                var at = text.IndexOf(marker, StringComparison.Ordinal);
                if (at >= 0) text = text.Substring(0, at);
            }
            return string.IsNullOrWhiteSpace(text) ? "Break" : text.Trim();
        }
        #endregion

        #region Writing
        /// <summary>A new break, started now with its (already normalized) reason and its Permission By.</summary>
        public static TimeInTimeOutBreakDetail NewBreak(string timeInTimeOutId, string storedReason, string approverById, DateTime nowUtc)
        {
            return new TimeInTimeOutBreakDetail
            {
                TimeInTimeOutId = timeInTimeOutId,
                BreakOut = nowUtc,
                BreakReason = storedReason,
                ApproverById = approverById,
                CreatedOnUtc = nowUtc,
                UpdatedOnUtc = nowUtc
            };
        }

        /// <summary>
        /// Ends a running break at <paramref name="nowUtc"/>: its length is the real time between its start and
        /// now. A break never ends before it started, and its stored length never passes what the column holds.
        /// </summary>
        public static void EndBreak(TimeInTimeOutBreakDetail openBreak, DateTime nowUtc)
        {
            var start = openBreak.BreakOut.Value;
            // A zero-length row is how older versions wrote a cancelled break, so an ended one is never that:
            // when the clock gives no later moment, it ends one tick on (still 0 seconds long).
            var end = nowUtc <= start ? start.AddTicks(1) : nowUtc;
            var length = TruncateToSecond(end) - TruncateToSecond(start);

            openBreak.BreakIn = end;
            openBreak.TotalBreak = length > MaxStored ? MaxStored : length;
        }

        /// <summary>
        /// The totals a time-out stores, from the session as it stands once it is closed at
        /// <paramref name="timeOutUtc"/>.
        /// </summary>
        public static TimeClockTotals TotalsAtTimeOut(TimeInTimeOut session, IEnumerable<TimeInTimeOutBreakDetail> breaks, DateTime timeOutUtc)
        {
            // Measured as an open session at the moment of the time-out: same clamps, same merging of breaks.
            var open = new TimeInTimeOut { TimeInDate = session.TimeInDate, TimeIn = session.TimeIn };
            var summary = Summarize(open, breaks, timeOutUtc);

            return new TimeClockTotals
            {
                TotalHours = TimeSpan.FromSeconds(summary.GrossSeconds),
                TotalBreak = TimeSpan.FromSeconds(summary.BreakSeconds),
                ActualHours = TimeSpan.FromSeconds(summary.WorkedSeconds)
            };
        }
        #endregion

        #region Text
        /// <summary>"7h 42m 10s", "45m 3s", "12s": the prototype's way of writing a duration.</summary>
        public static string DurationText(int seconds)
        {
            var total = Math.Max(0, seconds);
            var hours = total / 3600;
            var minutes = total % 3600 / 60;
            var secs = total % 60;
            return (hours > 0 ? $"{hours}h " : "") + (minutes > 0 || hours > 0 ? $"{minutes}m " : "") + $"{secs}s";
        }
        #endregion

        public static DateTime ToLocal(DateTime utc, TimeZoneInfo zone)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone ?? TimeZoneInfo.Utc);
        }

        private static DateTime Clamp(DateTime value, DateTime min, DateTime max)
        {
            if (value < min) return min;
            return value > max ? max : value;
        }
    }
}
