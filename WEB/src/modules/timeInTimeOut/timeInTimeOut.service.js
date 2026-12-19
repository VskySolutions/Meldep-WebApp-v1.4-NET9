import { http } from "boot/axios";

// The Time In - Out card shows a refused action in its own message line, so these skip the error toast.
const SILENT = { silent: true };

export default {
  // config: optional axios config, e.g. { silent: true } where a failure is reported in place.
  getAllTimeInTimeOut (model, config) {
    return http.post("/time-in-time-out/list", model, config).then(response => response.data);
  },
  getTimeInTimeOut (id) {
    return http.get(`/time-in-time-out/${id}`).then(response => response.data);
  },
  // Read only: Time In - Out breaks that started on the site-local days from..to ("yyyy-MM-dd"), shaped for the
  // Movement Register. query: { from, to, employeeId, createdBy }.
  getMovementRegisterBreaks (query, config) {
    return http.get("/time-in-time-out/movement-register-breaks", { ...config, params: query }).then(response => response.data);
  },
  getTimeInTimeOutDetails (id, config) {
    return http.get(`/time-in-time-out/details/${id}`, config).then(response => response.data);
  },
  getTimeInTimeOutDetailsByEmployeeId (employeeId) {
    return http.get(`/time-in-time-out/${employeeId}`).then(response => response.data);
  },
  getMovementRegByEmployeeId (employeeId) {
    return http.get(`/movementRegister/latest-record/${employeeId}`).then(response => response.data);
  },
  saveTimeInTimeOut (id) {
    if (id) {
      return http.put(`/time-in-time-out/${id}`).then(response => response.data);
    } else {
      return http.post("/time-in-time-out").then(response => response.data);
    }
  },
  // The dashboard's time clock. Each call answers with the signed-in employee's fresh status.
  // `silent` is for the background re-check, whose failure is not worth a toast.
  getMyTimeClockStatus (silent = false) {
    return http.get("/time-in-time-out/my/status", { silent }).then(response => response.data);
  },
  timeIn () {
    return http.post("/time-in-time-out", null, SILENT).then(response => response.data);
  },
  // Allowed only once every break is ended and the day's timesheet is filled; the server checks both.
  // note: an optional message saved with the session.
  timeOut (id, { note = null } = {}) {
    return http.put(`/time-in-time-out/${id}`, { note }, SILENT).then(response => response.data);
  },
  // breakReason: "Commute Break", "Walking Break", "Personal Break" or "Other" (with otherReason).
  // approverById: Permission By, an employee from employees/leave-approver/list (as on the Movement Register break).
  startBreak (id, { breakReason, otherReason = "", approverById }) {
    return http.post(`/time-in-time-out/${id}/break/start`, { breakReason, otherReason, approverById }, SILENT).then(response => response.data);
  },
  endBreak (id) {
    return http.put(`/time-in-time-out/${id}/break/end`, null, SILENT).then(response => response.data);
  },
  deleteTimeInTimeOut (id) {
    return http.delete(`/time-in-time-out/${id}`).then(response => response.data);
  }
};
