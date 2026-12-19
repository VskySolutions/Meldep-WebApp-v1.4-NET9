// Breaks taken on the Time In - Out card, shown in the Movement Register beside its own Break entries.
//
// One read-only call returns them already worked out by the server (site time): who, the reason, Permission By,
// the start, and the end and length or, while the break runs, that the employee is on break. Here they are shaped
// like a Movement Register line, so the list page and the dashboard panel show them with their own layout.
// Nothing is written: they stay Time In - Out records, so there is never a second copy of a break.
import timeInTimeOutService from "modules/timeInTimeOut/timeInTimeOut.service";

const SILENT = { silent: true };
const DAY_MS = 24 * 3600 * 1000;

// "MM/dd/yyyy" (how the register writes dates) to a sortable day number, 20261214.
export function dayKey (text) {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})/.exec(text || "");
  return match ? Number(`${match[3]}${match[1]}${match[2]}`) : null;
}

// A day number moved by a number of days.
export function addDays (key, days) {
  if (key == null) return key;
  const s = String(key);
  const date = new Date(Date.UTC(Number(s.slice(0, 4)), Number(s.slice(4, 6)) - 1, Number(s.slice(6, 8))) + days * DAY_MS);
  return Number(`${date.getUTCFullYear()}${String(date.getUTCMonth() + 1).padStart(2, "0")}${String(date.getUTCDate()).padStart(2, "0")}`);
}

// A day number as the API takes it: "yyyy-MM-dd".
function isoOf (key) {
  const s = String(key);
  return `${s.slice(0, 4)}-${s.slice(4, 6)}-${s.slice(6, 8)}`;
}

// Tomorrow, by the browser's clock: the browser's day can be behind the site's.
function tomorrowKey () {
  const now = new Date();
  return addDays(Number(`${now.getFullYear()}${String(now.getMonth() + 1).padStart(2, "0")}${String(now.getDate()).padStart(2, "0")}`), 1);
}

// One break as a Movement Register line (the fields the register's templates read), plus what marks it out.
export function toLine (item, receivedAt = Date.now()) {
  return {
    id: `time-clock-${item.id}`,
    isTimeClock: true,
    isOngoing: item.isOngoing,
    elapsedMinutes: item.elapsedMinutes,
    // Exact lengths in seconds: a finished break's, or a running one's so far as of receivedAt (it counts on).
    durationSeconds: item.durationSeconds,
    elapsedSeconds: item.elapsedSeconds,
    receivedAt,
    startSortKey: item.startSortKey,
    startText: item.startText,
    endText: item.endText,
    employeeId: item.employeeId,
    employees: { person: { fullName: item.employeeName || "" } },
    type: { dropDownValue: "Break" },
    message: item.reason || "Break",
    approvers: item.approverByName ? { person: { fullName: item.approverByName } } : null,
    // The actual length in minutes; a break still running has none yet.
    timeInMinutes: item.isOngoing ? "" : item.minutes,
    createdTimeStr: item.startText,
    timeClockText: `Time In - Out · ${item.startText} – ${item.isOngoing ? "now" : item.endText}`
  };
}

/**
 * The Time In - Out breaks that started on the days from `fromKey` (included) to `toKey` (excluded; null for up
 * to today), as Movement Register lines grouped by date: { "MM/dd/yyyy": [line, ...] }, running breaks first.
 * createdBy / employeeId: the register's own filters.
 */
export async function loadTimeClockBreakLines ({ createdBy, employeeId, fromKey, toKey }) {
  const lastKey = toKey != null ? addDays(toKey, -1) : Math.max(fromKey, tomorrowKey());
  if (fromKey == null || lastKey < fromKey) return {};

  const list = await timeInTimeOutService.getMovementRegisterBreaks({
    from: isoOf(fromKey),
    to: isoOf(lastKey),
    employeeId: employeeId || "",
    createdBy: createdBy || ""
  }, SILENT);

  const receivedAt = Date.now();
  const byDate = {};
  for (const item of list || []) {
    (byDate[item.date] = byDate[item.date] || []).push(toLine(item, receivedAt));
  }
  return byDate;
}

// A Time In - Out break's exact length in the card's format ("3m 47s"): final once ended, so far while running.
export function breakSecondsOf (line) {
  return line.isOngoing ? (line.elapsedSeconds || 0) : (line.durationSeconds ?? (Number(line.timeInMinutes) || 0) * 60);
}
