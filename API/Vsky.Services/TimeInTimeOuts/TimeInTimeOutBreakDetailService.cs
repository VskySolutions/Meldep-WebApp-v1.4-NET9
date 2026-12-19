using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Bcpg.Sig;
using Vsky.Core;
using Vsky.Data;
using Vsky.Models;

namespace Vsky.Services.TimeInTimeOuts
{
    public class TimeInTimeOutBreakDetailService : ITimeInTimeOutBreakDetailService
    {
        #region Define Services
        private readonly IRepository<TimeInTimeOutBreakDetail> _timeInTimeOutBreakDetailRepository;
        #endregion

        #region Services Initializations
        public TimeInTimeOutBreakDetailService(IRepository<TimeInTimeOutBreakDetail> timeInTimeOutBreakDetailRepository)
        {
            _timeInTimeOutBreakDetailRepository = timeInTimeOutBreakDetailRepository;
        }
        #endregion

        #region Private Methods
        // Title: GetOrderBy
        // Description: This method returns the input string as it is, which can be used as the `ORDER BY` clause in a SQL query.
        private static string GetOrderBy(string orderBy)
        {
            return orderBy;
        }
        #endregion

        #region GetTimeInTimeOutBreakById
        // Title: GetTimeInTimeOutBreakById
        // Description: This method retrieves a TimeInTimeOutBreakDetail from the database by its unique identifier (`id`). 
        public async Task<TimeInTimeOutBreakDetail> GetTimeInTimeOutBreakById(string id)
        {
            var query = _timeInTimeOutBreakDetailRepository.TableNoTracking.Where(x => !x.Deleted);
            query = query.Where(x => x.Id == id);
            var item = await query.FirstOrDefaultAsync();
            return item;
        }
        #endregion

        #region GetBreakInOutByTimeInOutId
        // Title: GetBreakInOutByTimeInOutId
        // Description: Every non-deleted break of the given Time In - Out session, oldest first. The rows are whole (not a projection), so the running break among them can be ended and saved back as it is.
        public async Task<List<TimeInTimeOutBreakDetail>> GetBreakInOutByTimeInOutId(string timeInTimeOutId)
        {
            var items = await _timeInTimeOutBreakDetailRepository.TableNoTracking
                .Where(x => x.TimeInTimeOutId == timeInTimeOutId && !x.Deleted)
                .OrderBy(x => x.CreatedOnUtc)
                .ToListAsync();

            return items;
        }
        #endregion

        #region GetBreaksByTimeInOutIds
        // Title: GetBreaksByTimeInOutIds
        // Description: Every non-deleted break of the given Time In - Out sessions (the other sessions of a day), oldest first.
        public async Task<List<TimeInTimeOutBreakDetail>> GetBreaksByTimeInOutIds(IList<string> timeInTimeOutIds)
        {
            if (timeInTimeOutIds == null || timeInTimeOutIds.Count == 0)
                return new List<TimeInTimeOutBreakDetail>();

            // Read only (the Time In - Out card): projected, with the Permission By employee's name.
            return await _timeInTimeOutBreakDetailRepository.TableNoTracking
                .Where(x => timeInTimeOutIds.Contains(x.TimeInTimeOutId) && !x.Deleted)
                .OrderBy(x => x.CreatedOnUtc)
                .Select(x => new TimeInTimeOutBreakDetail
                {
                    Id = x.Id,
                    TimeInTimeOutId = x.TimeInTimeOutId,
                    BreakOut = x.BreakOut,
                    BreakIn = x.BreakIn,
                    TotalBreak = x.TotalBreak,
                    BreakReason = x.BreakReason,
                    ApproverById = x.ApproverById,
                    ApproverByName = x.Approver == null ? null : x.Approver.Person.FirstName + " " + x.Approver.Person.LastName,
                    CreatedOnUtc = x.CreatedOnUtc,
                    Deleted = x.Deleted
                })
                .ToListAsync();
        }
        #endregion

        #region GetBreaksOfSiteNear
        // Title: GetBreaksOfSiteNear
        // Description: Read only, for the Movement Register: the site's non-deleted Time In - Out breaks of the sessions
        // timed in between the two dates (UTC dates, both included), plus those of every session still open, with the
        // employee's and the Permission By employee's names. The caller keeps the breaks that start in its range: the
        // start is stored as text, so it is not compared in the database.
        public async Task<List<TimeInTimeOutBreakDetail>> GetBreaksOfSiteNear(string siteId, DateTime fromDate, DateTime toDate, string employeeId, string createdById)
        {
            var query = _timeInTimeOutBreakDetailRepository.TableNoTracking
                .Where(x => !x.Deleted
                    && x.TimeInTimeOut.SiteId == siteId
                    && !x.TimeInTimeOut.Deleted
                    && x.TimeInTimeOut.TimeInDate != null
                    && ((x.TimeInTimeOut.TimeInDate >= fromDate.Date && x.TimeInTimeOut.TimeInDate <= toDate.Date)
                        || x.TimeInTimeOut.TimeOutDate == null));

            if (!string.IsNullOrWhiteSpace(employeeId))
                query = query.Where(x => x.TimeInTimeOut.EmployeeId == employeeId);

            if (!string.IsNullOrWhiteSpace(createdById))
                query = query.Where(x => x.CreatedById == createdById);

            return await query
                .Select(x => new TimeInTimeOutBreakDetail
                {
                    Id = x.Id,
                    TimeInTimeOutId = x.TimeInTimeOutId,
                    BreakOut = x.BreakOut,
                    BreakIn = x.BreakIn,
                    BreakReason = x.BreakReason,
                    ApproverById = x.ApproverById,
                    ApproverByName = x.Approver == null ? null : x.Approver.Person.FirstName + " " + x.Approver.Person.LastName,
                    CreatedById = x.CreatedById,
                    CreatedOnUtc = x.CreatedOnUtc,
                    Deleted = x.Deleted,
                    TimeInTimeOut = new TimeInTimeOut
                    {
                        Id = x.TimeInTimeOutId,
                        EmployeeId = x.TimeInTimeOut.EmployeeId,
                        Employee = new Employee
                        {
                            Id = x.TimeInTimeOut.EmployeeId,
                            Person = new Person
                            {
                                FirstName = x.TimeInTimeOut.Employee.Person.FirstName,
                                LastName = x.TimeInTimeOut.Employee.Person.LastName
                            }
                        }
                    }
                })
                .ToListAsync();
        }
        #endregion

        #region GetTimeInTimeOutBreakDetailByTimeInTimeOutId
        // Title: GetTimeInTimeOutBreakDetailByTimeInTimeOutId
        // Description: This method retrieves a timesheet based on its name and date. It allows an optional exclusion of a timesheet by its ID, which can be useful for scenarios like checking for duplicates.
        public async Task<TimeInTimeOutBreakDetail> GetTimeInTimeOutBreakDetailByTimeInTimeOutId(string timeInTimeOutId, string id = null)
        {
            var query = _timeInTimeOutBreakDetailRepository.TableNoTracking.Where(x => !x.Deleted);

            if (!string.IsNullOrEmpty(timeInTimeOutId))
                query = query.Where(x => x.TimeInTimeOutId == timeInTimeOutId);

            if (!string.IsNullOrEmpty(id))
                query = query.Where(x => x.Id != id);

            var item = await query.FirstOrDefaultAsync();
            return item;
        }
        #endregion

        #region InsertTimeInTimeOutBreakDetail
        // Title: InsertTimeInTimeOutBreakDetail
        // Description: This method inserts a new TimeInTimeOutBreakDetail entity into the repository. It takes a TimeInTimeOutBreakDetail object as input and uses the _timeInTimeOutBreakDetailRepository to handle the insertion operation.
        public void InsertTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity)
        {
            _timeInTimeOutBreakDetailRepository.Insert(entity);
        }
        #endregion

        #region UpdateTimeInTimeOutBreakDetail
        // Title: UpdateTimeInTimeOutBreakDetail
        // Description: This method updates the specified TimeInTimeOutBreakDetail entity in the repository. It takes a TimeInTimeOutBreakDetail object as input and uses the repository's Update method to persist changes to the data source.
        public void UpdateTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity)
        {
            _timeInTimeOutBreakDetailRepository.Update(entity);
        }
        #endregion

        #region DeleteTimeInTimeOutBreakDetail
        // Title: DeleteTimeInTimeOutBreakDetail
        // Description: Marks the specified TimeInTimeOutBreakDetail entity as deleted by setting its `Deleted` property to true. 
        public void DeleteTimeInTimeOutBreakDetail(TimeInTimeOutBreakDetail entity)
        {
            entity.Deleted = true;
            _timeInTimeOutBreakDetailRepository.Update(entity);
        }
        #endregion

        #region InsertTimeInTimeOutBreakDetailList
        public void InsertTimeInTimeOutBreakDetailList(IList<TimeInTimeOutBreakDetail> entities)
        {
            _timeInTimeOutBreakDetailRepository.Insert(entities);
        }
        #endregion

        #region UpdateTimeInTimeOutBreakDetailList
        // Title: UpdateTimeInTimeOutBreakDetailList
        // Description: This method updates the specified TimeInTimeOutBreakDetail entity in the repository. It takes a TimeInTimeOutBreakDetail object as input and uses the repository's Update method to persist changes to the data source.
        public void UpdateTimeInTimeOutBreakDetailList(IList<TimeInTimeOutBreakDetail> entities)
        {
            _timeInTimeOutBreakDetailRepository.Update(entities);
        }
        #endregion

        #region DeleteTimeInTimeOutBreakDetailList
        // Title: DeleteTimeInTimeOutBreakDetailList
        // Description: Marks the specified TimeInTimeOutBreakDetail entity as deleted by setting its `Deleted` property to true. 
        public void DeleteTimeInTimeOutBreakDetailList(List<TimeInTimeOutBreakDetail> entities)
        {
            var list = new List<TimeInTimeOutBreakDetail>();
            foreach (var item in entities)
            {
                item.Deleted = true;
                list.Add(item);
            }
            _timeInTimeOutBreakDetailRepository.Update(list);
        }
        #endregion
    }
}


