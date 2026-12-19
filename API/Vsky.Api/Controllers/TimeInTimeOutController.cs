using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using AutoMapper;
using Ical.Net.DataTypes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.PowerBI.Api;
using MimeKit;
using Vsky.Api.ApiErrors;
using Vsky.Api.Extensions;
using Vsky.Api.Models;
using Vsky.Core;
using Vsky.Data;
using Vsky.Models;
using Vsky.Services.Common;
using Vsky.Services.DropDowns;
using Vsky.Services.DropDownTypes;
using Vsky.Services.EmployeeDesignations;
using Vsky.Services.Employees;
using Vsky.Services.Messages;
using Vsky.Services.MovementRegisters;
using Vsky.Services.Notifications;
using Vsky.Services.Sites;
using Vsky.Services.TestPlans;
using Vsky.Services.TimeInTimeOuts;
using Vsky.Services.Timesheets;
using static System.Net.WebRequestMethods;
using static System.Runtime.InteropServices.JavaScript.JSType;
using static Vsky.Api.Models.EmployeeModel;

namespace Vsky.Api.Controllers
{
    [Route("time-in-time-out")]
    [SiteMember]
    public class TimeInTimeOutController : BaseController
    {

        #region Define Services      
        private readonly GlobalVariable _globalVariable;
        private readonly IMapper _mapper;
        private readonly ITimeInTimeOutService _timeInTimeOutService;
        private readonly ITimeInTimeOutBreakDetailService _timeInTimeOutBreakDetailService;
        private readonly IEmployeeService _employeeService;
        private readonly IEmployeeDesignationService _employeeDesignationService;
        private readonly IWorkflowMessageService _workflowMessageService;
        private readonly IMasterNotificationService _masterNotificationService;
        private readonly INotificationService _notificationService;
        private readonly IDropDownService _dropDownService;
        private readonly IDropDownTypeService _dropDownTypeService;
        private readonly ISiteService _siteService;
        private readonly ICommonService _commonService;
        private readonly IMovementRegisterServices _movementRegisterService;
        private readonly IMovementRegisterDetailsService _movementRegisterDetailsService;
        private readonly ITimesheetService _timesheetService;
        #endregion

        #region Services Initializations      
        public TimeInTimeOutController(
            GlobalVariable globalVariable,
            IMapper mapper,
            ITimeInTimeOutService timeInTimeOutService,
            ITimeInTimeOutBreakDetailService timeInTimeOutBreakDetailService,
            IEmployeeService employeeService,
            IEmployeeDesignationService employeeDesignationService,
            IWorkflowMessageService workflowMessageService,
            IMasterNotificationService masterNotificationService,
            INotificationService notificationService,
            IDropDownService dropDownService,
            IDropDownTypeService dropDownTypeService,
            ISiteService siteService,
            ICommonService commonService,
            IMovementRegisterServices movementRegisterServices,
            IMovementRegisterDetailsService movementRegisterDetailsService,
            ITimesheetService timesheetService
        )
        {
            _globalVariable = globalVariable;
            _mapper = mapper;
            _timeInTimeOutService = timeInTimeOutService;
            _timeInTimeOutBreakDetailService = timeInTimeOutBreakDetailService;
            _employeeService = employeeService;
            _employeeDesignationService = employeeDesignationService;
            _workflowMessageService = workflowMessageService;
            _masterNotificationService = masterNotificationService;
            _notificationService = notificationService;
            _dropDownService = dropDownService;
            _dropDownTypeService = dropDownTypeService;
            _siteService = siteService;
            _commonService = commonService;
            _movementRegisterService = movementRegisterServices;
            _movementRegisterDetailsService = movementRegisterDetailsService;
            _timesheetService = timesheetService;
        }
        #endregion

        #region GetAllTimeInTimeOuts
        // Title: Get All TimeInTimeOuts
        // Description: This endpoint fetches a list of TimeInTimeOuts based on the provided search criteria such as name, sorting, and pagination. 
        [HttpPost("list")]
        [ReadAccess]
        public IActionResult GetAllTimeInTimeOuts(TimeInTimeOutSearchModel searchModel)
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var createdBy = searchModel.CreatedBy == "Created By Me" ? LoggedUserId : "";

                var list = _timeInTimeOutService.GetAllTimeInTimeOuts(
                    SiteId,
                    createdBy,
                     searchModel.EmployeeId,
                    searchModel.SearchText,
                    searchModel.FromDate,
                    searchModel.ToDate,
                    searchModel.SortBy,
                    searchModel.Descending,
                    searchModel.Page,
                    searchModel.PageSize
                );

                // Map the fetched list to a model suitable for the response
                var model = new TimeInTimeOutListModel
                {
                    Data = _mapper.Map<IList<TimeInTimeOutModel>>(list),
                    Total = list.TotalCount
                };
              
                return Ok(model);
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region GetMovementRegisterBreaks
        // Title: GetMovementRegisterBreaks
        // Description: Read only. The Time In - Out breaks that started on the site-local days from..to (yyyy-MM-dd,
        // both included), shaped for the Movement Register, which shows them beside its own Break entries: who, the
        // reason, Permission By, the start, and the end and length or, while it runs, that the employee is on break.
        // Filters as the register does: createdBy "Created By Me" (the signed-in user's own) and employeeId.
        [HttpGet("movement-register-breaks")]
        [ReadAccess]
        public async Task<IActionResult> GetMovementRegisterBreaks([FromQuery] string from, [FromQuery] string to, [FromQuery] string employeeId, [FromQuery] string createdBy)
        {
            try
            {
                if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDay)
                    || !DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var toDay)
                    || toDay < fromDay)
                    return BadRequest("Please give a valid date range.");
                if ((toDay - fromDay).TotalDays > MaxMovementBreakDays)
                    fromDay = toDay.AddDays(-MaxMovementBreakDays);

                var SiteId = _globalVariable.SiteId;
                var createdById = createdBy == "Created By Me" ? User.GetLoggedInUserId<string>() : null;
                var zone = GetSiteTimeZone();
                var nowUtc = _siteService.GetDateTime();

                // The site-local days as UTC instants: [start of from, start of the day after to).
                var fromUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fromDay.Date, DateTimeKind.Unspecified), zone);
                var toUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(toDay.Date.AddDays(1), DateTimeKind.Unspecified), zone);

                // Sessions are dated by their UTC time-in: a day either side covers every offset.
                var rows = await _timeInTimeOutBreakDetailService.GetBreaksOfSiteNear(
                    SiteId, fromUtc.Date.AddDays(-1), toUtc.Date.AddDays(1), employeeId, createdById);

                var list = rows
                    .Where(TimeClockRules.IsCounted)
                    .Where(row => row.BreakOut.Value >= fromUtc && row.BreakOut.Value < toUtc)
                    .Select(row =>
                    {
                        var start = row.BreakOut.Value;
                        var end = row.BreakIn;
                        var person = row.TimeInTimeOut?.Employee?.Person;
                        return new TimeClockMovementBreakModel
                        {
                            Id = row.Id,
                            TimeInTimeOutId = row.TimeInTimeOutId,
                            Date = DateText(start, zone),
                            EmployeeId = row.TimeInTimeOut?.EmployeeId,
                            EmployeeName = person == null ? null : $"{person.FirstName} {person.LastName}".Trim(),
                            Reason = TimeClockRules.CleanStoredReason(row.BreakReason),
                            ApproverById = row.ApproverById,
                            ApproverByName = string.IsNullOrWhiteSpace(row.ApproverByName) ? null : row.ApproverByName.Trim(),
                            StartText = ClockText(start, zone),
                            EndText = end == null ? null : ClockText(end.Value, zone),
                            IsOngoing = end == null,
                            Minutes = end == null ? null : Math.Max(1, (int)Math.Round((end.Value - start).TotalMinutes)),
                            ElapsedMinutes = end == null ? Math.Max(0, (int)Math.Floor((nowUtc - start).TotalMinutes)) : null,
                            DurationSeconds = end == null ? null : Math.Max(0, (int)Math.Floor((end.Value - start).TotalSeconds)),
                            ElapsedSeconds = end == null ? Math.Max(0, (int)Math.Floor((nowUtc - start).TotalSeconds)) : null,
                            StartSortKey = new DateTimeOffset(DateTime.SpecifyKind(start, DateTimeKind.Utc)).ToUnixTimeSeconds()
                        };
                    })
                    .OrderByDescending(x => x.IsOngoing)
                    .ThenByDescending(x => x.StartSortKey)
                    .ToList();

                return Ok(list);
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }

        // The longest range read at once; the register asks for a page's days or one day.
        private const int MaxMovementBreakDays = 92;
        #endregion

        #region GetTimeInTimeOutDetailsByEmployeeId
        [HttpGet("{employeeId}")]
        public async Task<IActionResult> GetTimeInTimeOutDetailsByEmployeeId(string employeeId)
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var entity = await _timeInTimeOutService.GetTimeInTimeOutByEmployeeId(SiteId,employeeId);
                var model = _mapper.Map<TimeInTimeOutModel>(entity);
               
                return Ok(model);
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region GetTimeInTimeOutDetailsById
        // Title: GetTimeInTimeOutDetailsById
        // Description: This endpoint retrieves the details of a specific TimeInTimeOut based on its unique identifier (ID). 
        [HttpGet("details/{id}")]
        [SiteOwned(typeof(Vsky.Models.TimeInTimeOut))]
        public async Task<IActionResult> GetTimeInTimeOutDetailsById(string id)
        {
            try
            {
                // Fetch the TimeInTimeOut entity by its ID from the service
                var entity = await _timeInTimeOutService.GetTimeInTimeOutDetailsById(id);
                if (entity == null)
                    return BadRequest(new BadRequestError("No time in time out found with the specified id."));

                // Map the TimeInTimeOut entity to a TimeInTimeOutModel object
                var model = _mapper.Map<TimeInTimeOutModel>(entity);

                return Ok(model);
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region Time-in / time-out only mode
        /// <summary>
        /// appsettings.json, "TimeClock:OnlyTimeInTimeOut". True turns the card into plain Time In / Time Out:
        /// Start Break is hidden on the card and refused here. Ending a break already running stays possible,
        /// so nobody is left on a break. Default false.
        /// </summary>
        public const string OnlyTimeInTimeOutKey = "TimeClock:OnlyTimeInTimeOut";

        private bool OnlyTimeInTimeOut =>
            HttpContext?.RequestServices.GetService<IConfiguration>()?.GetValue(OnlyTimeInTimeOutKey, false) ?? false;
        #endregion

        #region One action at a time per employee
        // A double click, a second tab or a retried request must never open two sessions or two breaks. The
        // rules refuse what the stored state does not allow; this makes sure two requests of the same employee
        // are never checked against the same state at once.
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> EmployeeLocks = new ConcurrentDictionary<string, SemaphoreSlim>();
        private const string ActionInProgress = "Another Time In - Out action is in progress. Please try again.";

        [NonAction]
        private static async Task<IActionResult> OneAtATime(string siteId, string employeeId, Func<Task<IActionResult>> action)
        {
            var gate = EmployeeLocks.GetOrAdd($"{siteId}|{employeeId}", _ => new SemaphoreSlim(1, 1));
            if (!await gate.WaitAsync(TimeSpan.FromSeconds(15)))
                return new BadRequestObjectResult(ActionInProgress);
            try
            {
                return await action();
            }
            finally
            {
                gate.Release();
            }
        }
        #endregion

        #region GetMyTimeClockStatus
        // Title: GetMyTimeClockStatus
        // Description: The signed-in employee's current Time In - Out: the state (not started, working, on break, completed), the breaks, the gross, break and working time, and whether today's timesheet is filled. Feeds the Time In - Out card; read again after a refresh or a new login, so an open session or a running break is picked up where it was left.
        [HttpGet("my/status")]
        public async Task<IActionResult> GetMyTimeClockStatus()
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var EmployeeId = _commonService.GetEmployeeIdByUserIdAndEmail(SiteId, LoggedUserId);

                return Ok(await BuildTimeClockStatus(SiteId, EmployeeId));
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region CreateTimeInTimeOut
        // Title: CreateTimeInTimeOut
        // Description: Times the signed-in employee in: a new session starting now. An employee may time in again after timing out, on the same day too; each time-in is a separate session with its own breaks and hours. Refused only while a session is still open.
        [HttpPost]
        public async Task<IActionResult> InsertTimeIn()
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var EmployeeId = _commonService.GetEmployeeIdByUserIdAndEmail(SiteId, LoggedUserId);
                if (string.IsNullOrEmpty(EmployeeId))
                    return BadRequest(TimeClockRules.NoEmployee);

                return await OneAtATime(SiteId, EmployeeId, async () =>
                {
                    var now = _siteService.GetDateTime();
                    var latest = await _timeInTimeOutService.GetTimeInTimeOutByEmployeeId(SiteId, EmployeeId);
                    var refusal = TimeClockRules.RefuseTimeIn(EmployeeId, latest);
                    if (refusal != null)
                        return BadRequest(refusal);

                    var entity = new TimeInTimeOut
                    {
                        EmployeeId = EmployeeId,
                        SiteId = SiteId,
                        TimeIn = now.TimeOfDay,
                        TimeInDate = now.Date,
                        CreatedById = LoggedUserId,
                        UpdatedById = LoggedUserId,
                        CreatedOnUtc = now,
                        UpdatedOnUtc = now
                    };
                    _timeInTimeOutService.InsertTimeInTimeOut(entity);

                    return Ok(await BuildTimeClockStatus(SiteId, EmployeeId));
                });
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region UpdateTimeInTimeOut
        // Title: UpdateTimeInTimeOut
        // Description: Times the signed-in employee out of their open session. Refused while a break is running (it must be ended first) and while the timesheet of the session's day is not filled. Stores the total hours, total break and actual (working) hours: working = total - breaks, each break measured from its real start and end. Note: an optional message saved with the session.
        [HttpPut("{id}")]
        [SiteOwned(typeof(Vsky.Models.TimeInTimeOut))]
        public async Task<IActionResult> UpdateTimeOut(string id, TimeClockTimeOutModel model)
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var EmployeeId = _commonService.GetEmployeeIdByUserIdAndEmail(SiteId, LoggedUserId);
                if (string.IsNullOrEmpty(EmployeeId))
                    return BadRequest(TimeClockRules.NoEmployee);

                return await OneAtATime(SiteId, EmployeeId, async () =>
                {
                    var now = _siteService.GetDateTime();
                    var entity = await _timeInTimeOutService.GetTimeInTimeOutById(id);
                    if (entity == null)
                        return BadRequest(new BadRequestError("No time in time out found with the specified id."));

                    var breakList = await _timeInTimeOutBreakDetailService.GetBreakInOutByTimeInOutId(entity.Id);
                    var timesheetFilled = await IsTimesheetFilled(SiteId, EmployeeId, entity);

                    var refusal = TimeClockRules.RefuseTimeOut(entity, EmployeeId, breakList, timesheetFilled, model?.Note);
                    if (refusal != null)
                        return BadRequest(refusal);

                    // Total = time in to time out, Actual = Total - breaks; each capped below 24 hours (SQL time).
                    var totals = TimeClockRules.TotalsAtTimeOut(entity, breakList, now);

                    entity.TimeOut = now.TimeOfDay;
                    entity.TimeOutDate = now.Date;
                    entity.TotalHours = totals.TotalHours;
                    entity.TotalBreak = totals.TotalBreak;
                    entity.ActualHours = totals.ActualHours;
                    entity.TimeOutNote = TimeClockRules.CleanNote(model?.Note);
                    entity.UpdatedById = LoggedUserId;
                    entity.UpdatedOnUtc = now;

                    _timeInTimeOutService.UpdateTimeInTimeOut(entity);

                    return Ok(await BuildTimeClockStatus(SiteId, entity.EmployeeId));
                });
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region StartBreak
        // Title: StartBreak
        // Description: Starts a break in the signed-in employee's open session, now. The reason is required: Commute Break, Walking Break, Personal Break, or Other with the employee's own words. Permission By is required too: an active employee of the site, the same list as the Movement Register's break, saved on the break. Refused when not timed in, already timed out, already on a break, or when the session is not theirs. Breaks here are part of Time In - Out only; they are not Movement Register entries.
        [HttpPost("{id}/break/start")]
        [SiteOwned(typeof(Vsky.Models.TimeInTimeOut))]
        public async Task<IActionResult> StartBreak(string id, TimeClockBreakStartModel model)
        {
            if (OnlyTimeInTimeOut) return BadRequest(TimeClockRules.BreaksTurnedOff);

            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var EmployeeId = _commonService.GetEmployeeIdByUserIdAndEmail(SiteId, LoggedUserId);
                if (string.IsNullOrEmpty(EmployeeId))
                    return BadRequest(TimeClockRules.NoEmployee);

                return await OneAtATime(SiteId, EmployeeId, async () =>
                {
                    var now = _siteService.GetDateTime();
                    var entity = await _timeInTimeOutService.GetTimeInTimeOutById(id);
                    var breakList = entity == null
                        ? new List<TimeInTimeOutBreakDetail>()
                        : await _timeInTimeOutBreakDetailService.GetBreakInOutByTimeInOutId(entity.Id);

                    string reason = null;
                    var refusal = TimeClockRules.RefuseBreakStart(entity, EmployeeId, breakList, now)
                        ?? TimeClockRules.NormalizeReason(model?.BreakReason, model?.OtherReason, out reason);
                    if (refusal == null)
                    {
                        // The same employees the Permission By dropdown offers (employees/leave-approver/list).
                        var activeEmployees = await _employeeService.GetAllActiveEmployeeListForDropdown(SiteId);
                        refusal = TimeClockRules.RefusePermissionBy(model?.ApproverById, activeEmployees.Select(e => e.Id));
                    }
                    if (refusal != null)
                        return BadRequest(refusal);

                    var newBreak = TimeClockRules.NewBreak(entity.Id, reason, model.ApproverById, now);
                    newBreak.CreatedById = LoggedUserId;
                    newBreak.UpdatedById = LoggedUserId;
                    _timeInTimeOutBreakDetailService.InsertTimeInTimeOutBreakDetail(newBreak);

                    return Ok(await BuildTimeClockStatus(SiteId, EmployeeId));
                });
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region EndBreak
        // Title: EndBreak
        // Description: Ends the running break of the signed-in employee's open session, now, and stores its real length (end - start). Working hours count again from this moment.
        [HttpPut("{id}/break/end")]
        [SiteOwned(typeof(Vsky.Models.TimeInTimeOut))]
        public async Task<IActionResult> EndBreak(string id)
        {
            try
            {
                var LoggedUserId = User.GetLoggedInUserId<string>();
                var SiteId = _globalVariable.SiteId;
                var EmployeeId = _commonService.GetEmployeeIdByUserIdAndEmail(SiteId, LoggedUserId);
                if (string.IsNullOrEmpty(EmployeeId))
                    return BadRequest(TimeClockRules.NoEmployee);

                return await OneAtATime(SiteId, EmployeeId, async () =>
                {
                    var now = _siteService.GetDateTime();
                    var entity = await _timeInTimeOutService.GetTimeInTimeOutById(id);
                    var breakList = entity == null
                        ? new List<TimeInTimeOutBreakDetail>()
                        : await _timeInTimeOutBreakDetailService.GetBreakInOutByTimeInOutId(entity.Id);

                    var refusal = TimeClockRules.RefuseBreakEnd(entity, EmployeeId, breakList);
                    if (refusal != null)
                        return BadRequest(refusal);

                    var openBreak = TimeClockRules.OpenBreakOf(breakList);
                    TimeClockRules.EndBreak(openBreak, now);
                    openBreak.UpdatedById = LoggedUserId;
                    openBreak.UpdatedOnUtc = now;
                    _timeInTimeOutBreakDetailService.UpdateTimeInTimeOutBreakDetail(openBreak);

                    return Ok(await BuildTimeClockStatus(SiteId, EmployeeId));
                });
            }
            catch (Exception ex)
            {
                return BadRequest(SafeErrorMessage(ex));
            }
        }
        #endregion

        #region Time clock status
        // The employee's attendance day measured now, in the shape the card reads: every session of the day
        // (an employee may time in again after timing out; each time-in is a session of its own), the current
        // one in front, and the day's totals. Every time clock action answers with this, so the card never has
        // to guess what the server did, and a refresh or a new login shows exactly the same.
        [NonAction]
        private async Task<TimeClockStatusModel> BuildTimeClockStatus(string siteId, string employeeId)
        {
            var nowUtc = _siteService.GetDateTime();
            var zone = GetSiteTimeZone();
            var status = new TimeClockStatusModel
            {
                State = TimeClockState.NotStarted.ToString(),
                HasEmployee = !string.IsNullOrEmpty(employeeId),
                OnlyTimeInTimeOut = OnlyTimeInTimeOut,
                BreakReasons = TimeClockRules.BreakReasons.ToList(),
                ServerNowMs = ToUnixMs(nowUtc)
            };

            if (!status.HasEmployee)
                return status;

            // The day shown: the open session's day while one is open (even past midnight), otherwise today.
            var latest = await _timeInTimeOutService.GetTimeInTimeOutByEmployeeId(siteId, employeeId);
            var day = TimeClockRules.AttendanceDay(latest, zone, nowUtc);
            status.DayDateText = day.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

            // The timesheet that unlocks Time Out is the one of that day.
            await AddTimesheet(status, siteId, employeeId, day);

            // A site-local day can begin or end on a neighbouring UTC date, so those are read as well.
            var nearby = await _timeInTimeOutService.GetTimeInTimeOutsByEmployeeBetween(siteId, employeeId, day.AddDays(-1), day.AddDays(1));
            var sessions = TimeClockRules.SessionsOfDay(nearby, latest, day, zone);
            if (sessions.Count == 0)
                return status;

            var breaksBySession = (await _timeInTimeOutBreakDetailService.GetBreaksByTimeInOutIds(sessions.Select(s => s.Id).ToList()))
                .ToLookup(b => b.TimeInTimeOutId);

            var number = 0;
            foreach (var session in sessions)
            {
                var summary = TimeClockRules.Summarize(session, breaksBySession[session.Id], nowUtc);
                if (summary.State == TimeClockState.NotStarted)
                    continue;

                status.Sessions.Add(new TimeClockSessionModel
                {
                    Id = session.Id,
                    Number = ++number,
                    State = summary.State.ToString(),
                    IsOpen = summary.TimeOutUtc == null,
                    TimeInMs = ToUnixMs(summary.TimeInUtc.Value),
                    TimeInText = ClockText(summary.TimeInUtc.Value, zone),
                    TimeOutMs = summary.TimeOutUtc == null ? (long?)null : ToUnixMs(summary.TimeOutUtc.Value),
                    TimeOutText = summary.TimeOutUtc == null ? null : ClockText(summary.TimeOutUtc.Value, zone),
                    GrossSeconds = summary.GrossSeconds,
                    BreakSeconds = summary.BreakSeconds,
                    WorkedSeconds = summary.WorkedSeconds,
                    BreakCount = summary.Breaks.Count,
                    Breaks = summary.Breaks.Select(b => ToBreakModel(b, zone)).ToList()
                });

                // The current session is the last one: the open session, or the latest timed out.
                status.State = summary.State.ToString();
                status.SessionId = session.Id;
                status.SessionNumber = number;
                status.IsOverdue = summary.IsOverdue;
                status.TimeInMs = ToUnixMs(summary.TimeInUtc.Value);
                status.TimeInDateText = DateText(summary.TimeInUtc.Value, zone);
                status.TimeInText = ClockText(summary.TimeInUtc.Value, zone);
                status.TimeOutMs = summary.TimeOutUtc == null ? (long?)null : ToUnixMs(summary.TimeOutUtc.Value);
                status.TimeOutDateText = summary.TimeOutUtc == null ? null : DateText(summary.TimeOutUtc.Value, zone);
                status.TimeOutText = summary.TimeOutUtc == null ? null : ClockText(summary.TimeOutUtc.Value, zone);
                status.GrossSeconds = summary.GrossSeconds;
                status.BreakSeconds = summary.BreakSeconds;
                status.WorkedSeconds = summary.WorkedSeconds;
                status.GrossText = TimeClockRules.DurationText(summary.GrossSeconds);
                status.BreakText = TimeClockRules.DurationText(summary.BreakSeconds);
                status.WorkedText = TimeClockRules.DurationText(summary.WorkedSeconds);
                status.BreakCount = summary.Breaks.Count;
                status.TimeOutNote = summary.TimeOutUtc == null ? null : session.TimeOutNote;
                status.Breaks = status.Sessions.Last().Breaks;
            }

            // The day's totals: each session measured on its own, then added up.
            status.SessionCount = status.Sessions.Count;
            status.DayGrossSeconds = status.Sessions.Sum(s => s.GrossSeconds);
            status.DayBreakSeconds = status.Sessions.Sum(s => s.BreakSeconds);
            status.DayWorkedSeconds = status.Sessions.Sum(s => s.WorkedSeconds);
            status.DayBreakCount = status.Sessions.Sum(s => s.BreakCount);
            status.FirstTimeInText = status.Sessions.FirstOrDefault()?.TimeInText;
            status.LastTimeOutText = status.Sessions.Any(s => s.IsOpen) ? null : status.Sessions.LastOrDefault()?.TimeOutText;

            return status;
        }

        private static TimeClockBreakModel ToBreakModel(TimeClockBreak b, TimeZoneInfo zone)
        {
            return new TimeClockBreakModel
            {
                Id = b.Id,
                Reason = b.Reason,
                StartMs = ToUnixMs(b.StartUtc),
                EndMs = b.EndUtc == null ? (long?)null : ToUnixMs(b.EndUtc.Value),
                StartText = ClockText(b.StartUtc, zone),
                EndText = b.EndUtc == null ? null : ClockText(b.EndUtc.Value, zone),
                Seconds = b.Seconds,
                IsOpen = b.IsOpen,
                ApproverById = b.ApproverById,
                ApproverByName = b.ApproverByName
            };
        }

        // Whether the timesheet of the session's day (site-local date of its time-in) is filled: a timesheet
        // with at least one line carrying hours, the same test the rest of the application uses.
        [NonAction]
        private async Task<bool> IsTimesheetFilled(string siteId, string employeeId, TimeInTimeOut session)
        {
            var timeInUtc = TimeClockRules.TimeInUtcOf(session);
            if (timeInUtc == null) return false;
            return await _timesheetService.HasTimesheetForDate(siteId, employeeId, ToSiteTime(timeInUtc.Value, GetSiteTimeZone()).Date);
        }

        // The day's timesheet as the card shows it: filled or not, and its hours.
        private async Task AddTimesheet(TimeClockStatusModel status, string siteId, string employeeId, DateTime day)
        {
            status.TimesheetDate = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            status.TimesheetDateText = day.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
            status.TimesheetFilled = await _timesheetService.HasTimesheetForDate(siteId, employeeId, day);
            status.TimesheetHours = await _timesheetService.GetTimesheetHoursForDate(siteId, employeeId, day);
            status.TimesheetHoursText = HoursConverter.ConvertDecimalHoursToTime(status.TimesheetHours);
        }

        // The site's time zone, the same way the date and time converters of the API read it.
        private TimeZoneInfo GetSiteTimeZone()
        {
            var timezone = string.IsNullOrEmpty(_globalVariable.TimeZone) ? "India Standard Time" : _globalVariable.TimeZone;
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timezone);
            }
            catch (Exception)
            {
                return TimeZoneInfo.Utc;
            }
        }

        private static DateTime ToSiteTime(DateTime utc, TimeZoneInfo zone)
        {
            return TimeClockRules.ToLocal(utc, zone);
        }

        private static long ToUnixMs(DateTime utc)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
        }

        private static string ClockText(DateTime utc, TimeZoneInfo zone)
        {
            return ToSiteTime(utc, zone).ToString("hh:mm tt", CultureInfo.InvariantCulture);
        }

        private static string DateText(DateTime utc, TimeZoneInfo zone)
        {
            return ToSiteTime(utc, zone).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
        }
        #endregion

        #region private functions
       

        private TimeSpan ParseTime(string timeOutStr)
        {

            if (string.IsNullOrWhiteSpace(timeOutStr))
                return TimeSpan.Zero;

            // Parse strictly as 12-hour format (e.g., "01:05 AM", "11:30 PM")
            if (DateTime.TryParseExact(timeOutStr, "hh:mm tt",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime))
            {
                // Extract only the time portion as 24-hour TimeSpan (no date info)
                return new TimeSpan(dateTime.Hour, dateTime.Minute, 0);
            }

            return TimeSpan.Zero;
        }

        #endregion

    }
}