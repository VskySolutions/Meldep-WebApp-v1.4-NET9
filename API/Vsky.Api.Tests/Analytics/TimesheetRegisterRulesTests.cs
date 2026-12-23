using System;
using System.Collections.Generic;
using System.Linq;
using Vsky.Models.Analytics;
using Vsky.Services.Analytics;
using Xunit;

namespace Vsky.Api.Tests.Analytics
{
    public class TimesheetRegisterRulesTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 21);
        private static readonly DateTime Cutoff = TimesheetRegisterRules.CutoffFor(Day, TimesheetRegisterRules.DefaultShift);
        private static readonly DateTime BeforeCutoff = Cutoff.AddHours(-3);
        private static readonly DateTime AfterCutoff = Cutoff.AddHours(10);

        // Lines entered one minute apart, the last one at lastEntry.
        private static List<RegisterEntry> Entries(DateTime lastEntry, params double[] hours) =>
            hours.Select((h, i) => new RegisterEntry { Hours = (decimal)h, EnteredAtLocal = lastEntry.AddMinutes(i - hours.Length + 1) }).ToList();

        private static RegisterCellState StateOf(List<RegisterEntry> entries, decimal expected, DateTime now)
        {
            var logged = entries.Sum(e => TimesheetRegisterRules.ToMinutes(e.Hours)) / 60m;
            return TimesheetRegisterRules.Classify(expected, logged, TimesheetRegisterRules.CompletedAt(entries, expected), Cutoff, now);
        }

        [Fact]
        public void RoundedLinesThatMakeEightHours_AreComplete()
        {
            // 7 h + 3 x 20 min = 8:00, although the stored decimals add up to 7.99.
            var onTime = Entries(BeforeCutoff, 7, 0.33, 0.33, 0.33);
            Assert.Equal(7.99m, onTime.Sum(e => e.Hours));
            Assert.Equal(BeforeCutoff, TimesheetRegisterRules.CompletedAt(onTime, 8m));
            Assert.Equal(RegisterCellState.OnTime, StateOf(onTime, 8m, AfterCutoff));

            var late = Entries(Cutoff.AddHours(2), 7, 0.33, 0.33, 0.33);
            Assert.Equal(RegisterCellState.Delayed, StateOf(late, 8m, AfterCutoff));
        }

        [Fact]
        public void HalfDayWithRoundedLines_IsComplete() =>
            Assert.Equal(RegisterCellState.OnTime, StateOf(Entries(BeforeCutoff, 3, 0.33, 0.33, 0.33), 4m, AfterCutoff));

        [Theory]
        [InlineData(new[] { 8.0 }, RegisterCellState.OnTime)]
        [InlineData(new[] { 5.0, 4.5 }, RegisterCellState.OnTime)]
        [InlineData(new[] { 7.98 }, RegisterCellState.Partial)]            // 7:59, one minute short
        [InlineData(new[] { 7.0, 0.17, 0.17, 0.17, 0.17, 0.17, 0.15 }, RegisterCellState.Partial)] // 7:59, though the decimals add up to 8.00
        [InlineData(new[] { 4.0 }, RegisterCellState.Partial)]
        [InlineData(new double[0], RegisterCellState.Pending)]
        public void AfterCutoff_StateFollowsTheMinutesLogged(double[] hours, RegisterCellState state) =>
            Assert.Equal(state, StateOf(Entries(BeforeCutoff, hours), 8m, AfterCutoff));

        [Fact]
        public void CutoffBoundary_IsUnchanged()
        {
            Assert.Equal(RegisterCellState.OnTime, StateOf(Entries(Cutoff, 8), 8m, AfterCutoff));
            Assert.Equal(RegisterCellState.Delayed, StateOf(Entries(Cutoff.AddMinutes(1), 8), 8m, AfterCutoff));
            Assert.Equal(RegisterCellState.Due, StateOf(Entries(BeforeCutoff, 7.98), 8m, BeforeCutoff));
        }

        [Fact]
        public void EveryMinuteValue_SurvivesTwoDecimalStorage()
        {
            for (var m = 0; m <= 1440; m++)
                Assert.Equal(m, TimesheetRegisterRules.ToMinutes(Math.Round(m / 60m, 2, MidpointRounding.AwayFromZero)));
        }
    }
}
