import { http } from "boot/axios";

const data = response => response.data;

// Every call takes an optional siteId (the last argument). With none, the API uses the active site.
const site = siteId => (siteId ? { params: { siteId } } : {});

export default {
  getOverview: (siteId = null) => http.get("/security-admin/overview", site(siteId)).then(data),

  getUsers: ({ siteId = null, ...params } = {}) =>
    http.get("/security-admin/users", { params: { ...params, ...(siteId ? { siteId } : {}) } }).then(data),
  getUserSites: (userId, siteId = null) => http.get(`/security-admin/users/${userId}/sites`, site(siteId)).then(data),
  getUserRoles: (userId, siteId = null) => http.get(`/security-admin/users/${userId}/roles`, site(siteId)).then(data),
  setUserRoles: (userId, siteRoleIds, siteId = null) => http.put(`/security-admin/users/${userId}/roles`, { siteRoleIds }, site(siteId)).then(data),

  getRoles: (siteId = null) => http.get("/security-admin/roles", site(siteId)).then(data),

  getGroups: (siteId = null) => http.get("/security-admin/groups", site(siteId)).then(data),
  createGroup: (model, siteId = null) => http.post("/security-admin/groups", model, site(siteId)).then(data),
  updateGroup: (id, model, siteId = null) => http.put(`/security-admin/groups/${id}`, model, site(siteId)).then(data),
  deleteGroup: (id, siteId = null) => http.delete(`/security-admin/groups/${id}`, site(siteId)).then(data),
  getGroupMembers: (id, siteId = null) => http.get(`/security-admin/groups/${id}/members`, site(siteId)).then(data),
  addGroupMembers: (id, userIds, siteId = null) => http.post(`/security-admin/groups/${id}/members`, { userIds }, site(siteId)).then(data),
  removeGroupMember: (id, userId, siteId = null) => http.delete(`/security-admin/groups/${id}/members/${userId}`, site(siteId)).then(data),

  getGroupPermissions: (id, siteId = null) => http.get(`/security-admin/groups/${id}/permissions`, site(siteId)).then(data),
  setGroupPermission: (id, model, siteId = null) => http.put(`/security-admin/groups/${id}/permissions`, model, site(siteId)).then(data),
  getUserPermissions: (userId, siteId = null) => http.get(`/security-admin/users/${userId}/permissions`, site(siteId)).then(data),
  setUserPermission: (userId, model, siteId = null) => http.put(`/security-admin/users/${userId}/permissions`, model, site(siteId)).then(data),

  getEffective: (userId, siteId = null) => http.get(`/security-admin/effective/${userId}`, site(siteId)).then(data),

  getAudit: params => http.get("/security-admin/audit", { params }).then(data)
};

// The log stores UTC without a marker, so it's added before converting to the viewer's time.
export function formatUtc (value) {
  if (!value) return "";
  // The API's standard format, such as "11/05/2026 05:22 PM", is already in the site's time zone.
  if (/^\d{2}\/\d{2}\/\d{4}/.test(value)) return value;
  const text = /(Z|[+-]\d\d:\d\d)$/.test(value) ? value : `${value}Z`;
  return new Date(text).toLocaleString();
}
