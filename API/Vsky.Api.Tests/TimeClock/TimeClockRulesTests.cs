using System;
using System.Collections.Generic;
using Vsky.Models;
using Vsky.Services.TimeInTimeOuts;
using Xunit;

namespace Vsky.Api.Tests.TimeClock
{
    public class TimeClockRulesTests
    {
        private static readonly DateTime Nine = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        private const string Employee = "emp-1";

        private static TimeInTimeOut Session(DateTime timeIn, DateTime? timeOut = null) => new TimeInTimeOut
        {
            Id = "s-1",
            EmployeeId = Employee,
            TimeInDate = timeIn.Date,
            TimeIn = timeIn.TimeOfDay,
            TimeOutDate = timeOut?.Date,
            TimeOut = timeOut?.TimeOfDay ?? TimeSpan.Zero
        };

        private static TimeInTimeOutBreakDetail Break(DateTime start, DateTime? end, string reason = "Personal Break") =>
            new TimeInTimeOutBreakDetail { Id = Guid.NewGuid().ToString(), BreakOut = start, BreakIn = end, BreakReason = reason, CreatedOnUtc = start };

        [Fact]
        public void WorkingHours_AreSessionMinusActualBreaks()
        {
            var breaks = new List<TimeInTimeOutBreakDetail>
            {
                Break(Nine.AddHours(1), Nine.AddHours(1).AddMinutes(12).AddSeconds(30), "Walking Break"),
                Break(Nine.AddHours(4), Nine.AddHours(4).AddMinutes(7), "Other: Bank")
            };
            var summary = TimeClockRules.Summarize(Session(Nine, Nine.AddHours(8)), breaks, Nine.AddHours(10));

            Assert.Equal(TimeClockState.Completed, summary.State);
            Assert.Equal(8 * 3600, summary.GrossSeconds);
            Assert.Equal(12 * 60 + 30 + 7 * 60, summary.BreakSeconds);
            Assert.Equal(summary.GrossSeconds - summary.BreakSeconds, summary.WorkedSeconds);
            Assert.Equal(2, summary.Breaks.Count);
        }

        [Fact]
        public void RunningBreak_CountsToNow_AndPausesWork()
        {
            var breaks = new List<TimeInTimeOutBreakDetail> { Break(Nine.AddHours(2), null) };
            var summary = TimeClockRules.Summarize(Session(Nine), breaks, Nine.AddHours(2).AddMinutes(20));

            Assert.Equal(TimeClockState.OnBreak, summary.State);
            Assert.Equal(20 * 60, summary.BreakSeconds);
            Assert.Equal(2 * 3600, summary.WorkedSeconds);
            Assert.True(summary.Breaks[0].IsOpen);
        }

        [Fact]
        public void LegacyZeroLengthCancelledBreak_IsNotCounted()
        {
            var at = Nine.AddHours(1);
            var breaks = new List<TimeInTimeOutBreakDetail> { Break(at, at, "Lunch | Cancelled: by mistake") };
            var summary = TimeClockRules.Summarize(Session(Nine), breaks, Nine.AddHours(3));

            Assert.Empty(summary.Breaks);
            Assert.Equal(0, summary.BreakSeconds);
        }

        [Fact]
        public void OnlyOneActiveBreak()
        {
            var breaks = new List<TimeInTimeOutBreakDetail> { Break(Nine.AddHours(1), null) };
            Assert.Equal(TimeClockRules.AlreadyOnBreak, TimeClockRules.RefuseBreakStart(Session(Nine), Employee, breaks, Nine.AddHours(2)));
            Assert.Null(TimeClockRules.RefuseBreakStart(Session(Nine), Employee, new List<TimeInTimeOutBreakDetail>(), Nine.AddHours(2)));
        }

        [Theory]
        [InlineData("Commute Break", null, "Commute Break")]
        [InlineData("walking break", null, "Walking Break")]
        [InlineData("Other", "  Doctor visit ", "Other: Doctor visit")]
        [InlineData("Other: Bank work", null, "Other: Bank work")]
        public void Reason_IsNormalized(string reason, string other, string expected)
        {
            Assert.Null(TimeClockRules.NormalizeReason(reason, other, out var stored));
            Assert.Equal(expected, stored);
        }

        [Theory]
        [InlineData("", null, TimeClockRules.ReasonRequired)]
        [InlineData("Other", " ", TimeClockRules.OtherTextRequired)]
        [InlineData("Lunch", null, TimeClockRules.ReasonInvalid)]
        [InlineData("Gate Pass", null, TimeClockRules.ReasonInvalid)]
        public void Reason_IsRefused(string reason, string other, string expected)
        {
            Assert.Equal(expected, TimeClockRules.NormalizeReason(reason, other, out _));
        }

        [Fact]
        public void TimeOut_NeedsBreaksEnded_AndTimesheet()
        {
            var open = new List<TimeInTimeOutBreakDetail> { Break(Nine.AddHours(1), null) };
            var ended = new List<TimeInTimeOutBreakDetail> { Break(Nine.AddHours(1), Nine.AddHours(1).AddMinutes(5)) };

            Assert.Equal(TimeClockRules.EndBreakFirst, TimeClockRules.RefuseTimeOut(Session(Nine), Employee, open, true, null));
            Assert.Equal(TimeClockRules.TimesheetRequired, TimeClockRules.RefuseTimeOut(Session(Nine), Employee, ended, false, null));
            Assert.Null(TimeClockRules.RefuseTimeOut(Session(Nine), Employee, ended, true, null));
            Assert.Equal(TimeClockRules.AlreadyTimedOut, TimeClockRules.RefuseTimeOut(Session(Nine, Nine.AddHours(8)), Employee, ended, true, null));
            Assert.Equal(TimeClockRules.NotYourSession, TimeClockRules.RefuseTimeOut(Session(Nine), "someone-else", ended, true, null));
        }

        [Fact]
        public void TimeIn_AgainAfterTimeOut_SameDay()
        {
            Assert.Null(TimeClockRules.RefuseTimeIn(Employee, null));
            Assert.Equal(TimeClockRules.AlreadyTimedIn, TimeClockRules.RefuseTimeIn(Employee, Session(Nine)));
            Assert.Null(TimeClockRules.RefuseTimeIn(Employee, Session(Nine, Nine.AddHours(3))));
            Assert.Equal(TimeClockRules.NoEmployee, TimeClockRules.RefuseTimeIn(null, null));
        }

        [Fact]
        public void PermissionBy_IsRequired_AndFromTheList()
        {
            var allowed = new[] { "emp-2", "emp-3" };
            Assert.Equal(TimeClockRules.PermissionByRequired, TimeClockRules.RefusePermissionBy(" ", allowed));
            Assert.Equal(TimeClockRules.PermissionByInvalid, TimeClockRules.RefusePermissionBy("emp-9", allowed));
            Assert.Null(TimeClockRules.RefusePermissionBy("emp-3", allowed));
        }

        [Fact]
        public void SessionsOfDay_AreMeasuredSeparately_AndAddUp()
        {
            var utc = TimeZoneInfo.Utc;
            var first = Session(Nine, Nine.AddHours(4));
            first.Id = "s-1";
            var second = Session(Nine.AddHours(5));
            second.Id = "s-2";
            var yesterday = Session(Nine.AddDays(-1), Nine.AddDays(-1).AddHours(8));
            yesterday.Id = "s-0";

            var day = TimeClockRules.AttendanceDay(second, utc, Nine.AddHours(7));
            var sessions = TimeClockRules.SessionsOfDay(new[] { second, yesterday, first }, second, day, utc);
            Assert.Equal(new[] { "s-1", "s-2" }, sessions.ConvertAll(x => x.Id));

            var now = Nine.AddHours(7);
            var s1 = TimeClockRules.Summarize(first, new[] { Break(Nine.AddHours(1), Nine.AddHours(1).AddMinutes(30)) }, now);
            var s2 = TimeClockRules.Summarize(second, new[] { Break(Nine.AddHours(6), Nine.AddHours(6).AddMinutes(10)) }, now);
            Assert.Equal(4 * 3600 - 30 * 60, s1.WorkedSeconds);
            Assert.Equal(2 * 3600 - 10 * 60, s2.WorkedSeconds);
            Assert.Equal(TimeClockState.Completed, s1.State);
            Assert.Equal(TimeClockState.Working, s2.State);
        }

        [Fact]
        public void OpenSessionPastMidnight_StaysOnItsDay()
        {
            var utc = TimeZoneInfo.Utc;
            var late = Session(Nine.AddHours(13)); // 22:00, still open after midnight
            Assert.Equal(Nine.Date, TimeClockRules.AttendanceDay(late, utc, Nine.AddHours(16)));
            Assert.Equal(Nine.Date.AddDays(1), TimeClockRules.AttendanceDay(Session(Nine, Nine.AddHours(8)), utc, Nine.AddDays(1)));
        }

        [Fact]
        public void SessionTimedOutAfterMidnight_ShowsOnTheDayItEnded()
        {
            var utc = TimeZoneInfo.Utc;
            var overnight = Session(Nine.AddHours(13), Nine.AddHours(17)); // 22:00 to 02:00 next day
            var today = Nine.Date.AddDays(1);
            var sessions = TimeClockRules.SessionsOfDay(new[] { overnight }, overnight, today, utc);
            Assert.Single(sessions);
        }

        [Fact]
        public void PermissionBy_CarriedToSummary()
        {
            var row = Break(Nine.AddHours(1), Nine.AddHours(1).AddMinutes(5));
            row.ApproverById = "emp-2";
            row.ApproverByName = "Asha Rao ";
            var summary = TimeClockRules.Summarize(Session(Nine), new[] { row }, Nine.AddHours(2));
            Assert.Equal("emp-2", summary.Breaks[0].ApproverById);
            Assert.Equal("Asha Rao", summary.Breaks[0].ApproverByName);
        }

        [Fact]
        public void EndBreak_StoresRealLength()
        {
            var row = Break(Nine.AddHours(1), null);
            TimeClockRules.EndBreak(row, Nine.AddHours(1).AddMinutes(17).AddSeconds(4));
            Assert.Equal(new TimeSpan(0, 17, 4), row.TotalBreak);
        }
    }
}
