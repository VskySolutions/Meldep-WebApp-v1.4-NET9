using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vsky.Core;
using Vsky.Models;

namespace Vsky.Services.TimeInTimeOuts
{
    public interface ITimeInTimeOutBreakDetailService
    {
        //#region GetAllTimeInTimeOutBreakDetails
        //IPagedList<TimeInTimeOutBreakDetail> GetAllTimeInTimeOutBreakDetails(string createdBy, string employeeId, string projectId, string projectModuleId, string projectTaskId, string projectActivityId, DateTime? activityDate, DateTime? fromDate, DateTime? toDate, string sortBy, bool descending, int page = 1, int pageSize = int.MaxValue, bool lookup = false);
        //#endregion

        #region GetTimeInTimeOutBreakById
        Task<TimeInTimeOutBreakDetail> GetTimeInTimeOutBreakById(string id);
        #endregion

        //#region GetAllTimesheetListForDropdown
        //Task<List<Timesheet>> GetAllTimesheetListForDropdown();
        //#endregion

        #region GetBreakInOutByTimeInOutId
        Task<List<TimeInTimeOutBreakDetail>> GetBreakInOutByTimeInOutId(string timeInTimeOutId);
        #endregion

        #region GetBreaksByTimeInOutIds
        Task<List<TimeInTimeOutBreakDetail>> GetBreaksByTimeInOutIds(IList<string> timeInTimeOutIds);

        /// <summary>
        /// Read only, for the Movement Register: the site's breaks of the sessions timed in between the two UTC dates
        /// (included) and of every open session, with the employee's and Permission By's names.
        /// </summary>
        Task<List<TimeInTimeOutBreakDetail>> GetBreaksOfSiteNear(string siteId, DateTime fromDate, DateTime toDate, string employeeId, string createdById);
        #endregion

        #region GetTimeInTimeOutBreakDetailByTimeInTimeOutId
        Task<TimeInTimeOutBreakDetail> GetTimeInTimeOutBreakDetailByTimeInTimeOutId(string timeInTimeOutId, string id = null);
        #endregion

        #region InsertTimeInTimeOutBreakDetail
        void InsertTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity);
        #endregion

        #region UpdateTimeInTimeOutBreakDetail
        void UpdateTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity);
        #endregion

        #region DeleteTimeInTimeOutBreakDetail
        void DeleteTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity);
        #endregion

        #region InsertTimeInTimeOutBreakDetailList
        void InsertTimeInTimeOutBreakDetailList(IList<TimeInTimeOutBreakDetail> entities);
        #endregion

        #region UpdateTimeInTimeOutBreakDetailList
        void UpdateTimeInTimeOutBreakDetailList(IList<TimeInTimeOutBreakDetail> entities);
        #endregion

        #region DeleteTimeInTimeOutBreakDetailList
        void DeleteTimeInTimeOutBreakDetailList(List<TimeInTimeOutBreakDetail> entities);
        #endregion
    }
}
