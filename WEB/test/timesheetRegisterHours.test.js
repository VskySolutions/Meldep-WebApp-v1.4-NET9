// The Timesheet Register writes logged hours the way the Timesheet List does.
// Run with:  node --test test/timesheetRegisterHours.test.js
import { test } from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

// Both are taken from the source files, which import app aliases that node cannot resolve.
const source = (path, pattern) => readFileSync(new URL(path, import.meta.url), "utf8").match(pattern)[0];
const registerFormat = new Function(
  `${source("../src/modules/analytics/utils/registerStates.js", /function fmtHoursAsTime[\s\S]*?\r?\n}/)}; return fmtHoursAsTime;`
)();
const listTotal = new Function(
  `${source("../src/modules/timesheet/pages/index.vue", /function calculateLineTotal\(timesheetLines\)[\s\S]*?\r?\n}/)}; return calculateLineTotal;`
)();

// What the API does: a typed HH:MM is stored as two-decimal hours; the List gets it back as HH:MM, the
// Register sums it in whole minutes and sends decimal hours.
const stored = (minutes) => Math.round((minutes / 60) * 100) / 100;
const asListLine = (hours) => {
  const whole = Math.floor(hours);
  return { hours: `${String(whole).padStart(2, "0")}:${String(Math.round((hours - whole) * 60)).padStart(2, "0")}` };
};
const registerTotal = (values) => values.reduce((sum, h) => sum + Math.round(h * 60), 0) / 60;

const same = (minutes) => {
  const values = minutes.map(stored);
  assert.equal(registerFormat(registerTotal(values)), listTotal(values.map(asListLine)), String(minutes));
};

test("the reported day reads 08:25 on both screens", () => {
  assert.equal(registerFormat(registerTotal([stored(505)])), "08:25");
  same([505]);
  same([240, 200, 65]);
});

test("every single-line duration of a day matches", () => {
  for (let minutes = 1; minutes <= 1440; minutes += 1) same([minutes]);
});

test("many rounded lines do not drift", () => {
  for (let minutes = 1; minutes < 60; minutes += 1) same(Array(30).fill(minutes));
});

test("period totals over many days match", () => {
  const days = Array.from({ length: 31 }, (_, day) => [440 + day, 65, 20]);
  const register = days.reduce((sum, day) => sum + registerTotal(day.map(stored)), 0);
  assert.equal(registerFormat(register), listTotal(days.flat().map((m) => asListLine(stored(m)))));
});
