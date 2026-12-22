<template>
  <div class="time-clock-wrap">
    <q-card flat bordered class="time-clock">
      <q-card-section class="row items-center q-py-sm time-clock__head">
        <q-icon name="o_schedule" color="primary" size="20px" class="q-mr-xs" />
        <div class="text-subtitle1 text-weight-medium text-primary ellipsis">Time In - Out</div>
        <q-badge
          v-if="!loading"
          :color="stateBadge.color"
          :text-color="stateBadge.textColor"
          class="time-clock__state q-ml-sm"
        >
          {{ stateBadge.label }}
          <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">{{ stateBadge.tip }}</q-tooltip>
        </q-badge>
        <q-space />
        <q-btn
          flat
          dense
          no-caps
          size="sm"
          color="primary"
          icon="o_open_in_new"
          label="View All"
          @click="$router.push('/time-in-time-out/list')"
        >
          <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">See all your Time In - Out entries, day by day.</q-tooltip>
        </q-btn>
      </q-card-section>
      <q-separator />

      <q-card-section v-if="loading">
        <q-skeleton type="text" width="40%" />
        <q-skeleton type="rect" height="48px" class="q-mt-sm" />
      </q-card-section>

      <template v-else>
        <q-card-section class="q-pt-md q-pb-sm">
          <q-banner v-if="!status.hasEmployee" dense rounded class="bg-blue-1 text-primary q-mb-md">
            <template #avatar><q-icon name="o_info" color="primary" /></template>
            Your login is not linked to an employee record, so time cannot be recorded. Ask HR to set up your employee.
          </q-banner>

          <q-banner v-if="status.isOverdue" dense rounded class="time-clock__msg time-clock__msg--warning q-mb-md">
            <template #avatar><q-icon name="o_warning" /></template>
            You have been timed in since {{ status.timeInDateText }} {{ status.timeInText }}, so the time-out looks
            missed. Working hours count at most 24 hours from a Time In.
          </q-banner>

          <div class="time-clock__body">
            <div class="time-clock__hero">
              <div class="record-label">Working Hours</div>
              <div class="time-clock__timer" role="timer" :aria-label="`Working hours ${clock(live.worked)}`">
                {{ clock(live.worked) }}
              </div>
              <div class="time-clock__hint">{{ heroHint }}</div>
              <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                Net working hours from your latest Time In to its Time Out (or to now), minus your breaks. Breaks are
                measured from when you start them to when you end them.
              </q-tooltip>
            </div>

            <div class="time-clock__stats">
              <div class="time-clock__stat">
                <div class="record-label">Time In</div>
                <div class="time-clock__value">{{ status.timeInText || "—" }}</div>
                <div v-if="showTimeInDate" class="time-clock__hint">{{ status.timeInDateText }}</div>
              </div>
              <div class="time-clock__stat">
                <div class="record-label">Time Out</div>
                <div class="time-clock__value">{{ status.timeOutText || "—" }}</div>
                <div v-if="showTimeOutDate" class="time-clock__hint">{{ status.timeOutDateText }}</div>
              </div>
              <div v-if="!breaksOff" class="time-clock__stat">
                <div class="record-label">Break</div>
                <div class="time-clock__value">{{ clock(live.break) }}</div>
                <div class="time-clock__hint">{{ breakCountText }}</div>
              </div>
              <div class="time-clock__stat">
                <div class="record-label">
                  Total
                  <q-icon name="o_info" size="13px" class="q-ml-xs time-clock__help" />
                </div>
                <div class="time-clock__value">{{ clock(live.gross) }}</div>
                <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                  Total time from your latest Time In to its Time Out (or to now), including breaks.
                </q-tooltip>
              </div>
            </div>

            <div class="time-clock__actions">
              <q-btn
                v-if="isNotStarted || isCompleted"
                :unelevated="isNotStarted"
                :outline="isCompleted"
                no-caps
                color="primary"
                icon="o_login"
                :label="isCompleted ? 'Time In Again' : 'Time In'"
                :loading="busy === 'in'"
                :disable="!!busy || !status.hasEmployee"
                @click="onTimeIn"
              >
                <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                  {{ isCompleted ? "Back at work? This records a new Time In; your working hours count from now." : "Start your day. Your working hours count from now." }}
                </q-tooltip>
              </q-btn>

              <template v-if="isWorking || isOnBreak">
                <q-btn
                  v-if="isWorking && !breaksOff"
                  outline
                  no-caps
                  color="warning"
                  class="time-clock__break-btn"
                  icon="o_free_breakfast"
                  label="Start Break"
                  :loading="busy === 'breakStart'"
                  :disable="!!busy || status.isOverdue"
                  @click="openBreakDialog"
                >
                  <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                    Stepping away? Choose a reason. Your working hours pause until you click End Break.
                  </q-tooltip>
                </q-btn>
                <q-btn
                  v-if="isOnBreak"
                  unelevated
                  no-caps
                  color="primary"
                  icon="o_play_arrow"
                  label="End Break"
                  :loading="busy === 'breakEnd'"
                  :disable="!!busy"
                  @click="onEndBreak"
                >
                  <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">Back at work? This ends the break and your working hours count again.</q-tooltip>
                </q-btn>
                <!-- Wrapped so a click on the disabled button can still say why Time Out is locked. -->
                <div class="time-clock__out" @click="onTimeOutBlockedClick">
                  <q-btn
                    :unelevated="!isOnBreak"
                    :outline="isOnBreak"
                    no-caps
                    color="primary"
                    icon="o_logout"
                    label="Time Out"
                    :loading="busy === 'out'"
                    :disable="!!busy || !!timeOutBlock"
                    @click="onTimeOut"
                  />
                  <q-tooltip v-if="timeOutBlock" anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                    {{ timeOutBlock === "break" ? "End your break first." : "Complete today’s timesheet first." }}
                  </q-tooltip>
                </div>
              </template>
            </div>
          </div>
        </q-card-section>

        <div v-if="message" :class="['time-clock__msg', `time-clock__msg--${message.type}`]" role="status">
          <span>{{ message.text }}</span>
          <q-btn
            v-if="message.link"
            unelevated
            dense
            no-caps
            size="sm"
            color="primary"
            icon="o_event_note"
            label="Go to Timesheet"
            class="q-px-sm"
            @click="openTimesheet"
          />
        </div>

        <q-card-section v-if="!breaksOff && status.hasEmployee" class="q-pt-none">
          <div class="record-label">Breaks</div>
          <div v-if="!status.breaks.length" class="time-clock__hint">No breaks yet. Use Start Break when you step away.</div>
          <div v-else class="time-clock__breaks">
            <div
              v-for="item in status.breaks"
              :key="item.id"
              :class="['time-clock__chip', { 'time-clock__chip--live': item.isOpen }]"
            >
              <q-icon :name="item.isOpen ? 'o_pause_circle' : 'o_free_breakfast'" size="16px" />
              <span class="text-weight-medium ellipsis">{{ item.reason }}</span>
              <span class="time-clock__hint">{{ item.startText }} – {{ item.isOpen ? "now" : item.endText }}</span>
              <span class="text-weight-medium time-clock__num">{{ human(breakSeconds(item)) }}</span>
              <span v-if="item.approverByName" class="time-clock__hint ellipsis">
                <q-icon name="o_verified_user" size="14px" /> {{ item.approverByName }}
              </span>
              <q-tooltip anchor="top middle" self="bottom middle" :delay="300" max-width="280px">
                {{ item.reason }}, {{ item.startText }} – {{ item.isOpen ? "now" : item.endText }}.
                Permission By: {{ item.approverByName || "not recorded" }}.
              </q-tooltip>
            </div>
          </div>
        </q-card-section>
      </template>
    </q-card>

    <q-card v-if="!loading && isCompleted" flat bordered class="time-clock">
      <q-card-section class="q-py-sm">
        <div class="text-subtitle1 text-weight-medium text-primary">Final Attendance Summary</div>
      </q-card-section>
      <q-separator />
      <q-card-section class="time-clock__summary">
        <div v-for="item in summaryItems" :key="item.label">
          <div class="record-label">{{ item.label }}</div>
          <div class="time-clock__value">{{ item.value }}</div>
        </div>
      </q-card-section>
    </q-card>

    <!-- Start Break: a reason is required; Other asks for the employee's own words. -->
    <q-dialog v-model="breakOpen" persistent>
      <q-card style="width: 430px; max-width: 92vw">
        <q-card-section class="q-pb-sm">
          <div class="text-subtitle1 text-weight-medium text-primary">Start Break</div>
          <div class="time-clock__hint">Please tell us why you’re taking a break.</div>
        </q-card-section>
        <q-card-section class="q-pt-none">
          <q-option-group
            v-model="breakForm.reason"
            :options="reasonOptions"
            color="primary"
            class="time-clock__reasons"
            @update:model-value="onReasonPicked"
          />
          <q-input
            v-if="breakForm.reason === OTHER"
            ref="otherInput"
            v-model="breakForm.other"
            outlined
            dense
            maxlength="80"
            placeholder="Enter your reason"
            aria-label="Other reason for the break"
            class="q-mt-sm"
            @update:model-value="breakError = ''"
            @keyup.enter="onStartBreak"
          />
          <div class="time-clock__error" role="alert">{{ breakError }}</div>

          <!-- Permission By: the same field, list, default and validation as the Movement Register's Break form (_addBreak.vue). -->
          <div class="col-12 q-mb-sm">
            <label class="label q-mb-xs text-black">Permission By (Permission taken from / informed to the following person, and acknowledgement received)<span class="required">*</span></label>
            <q-select
              v-model="breakForm.approverById"
              clearable
              use-input
              stack-label
              outlined
              hide-bottom-space
              :dense="true"
              :options="employeeApproverList"
              option-value="value"
              option-label="text"
              emit-value
              map-options
              :error="breakV$.approverById.$error || !!approverError"
              :error-message="breakV$.approverById.$errors[0]?.$message || approverError"
              @blur="breakV$.approverById.$touch"
              @update:model-value="approverError = ''"
              @filter="getDefaultLeaveApproverNameForFilter"
            >
              <template #option="{ itemProps, opt }">
                <q-item v-bind="itemProps">
                  <q-item-section>
                    <div class="row q-col-gutter-x-md items-center">
                      <span>{{ opt.text }}</span>
                    </div>
                  </q-item-section>
                </q-item>
              </template>
            </q-select>
          </div>
        </q-card-section>
        <q-card-actions align="right" class="q-pt-none">
          <q-btn v-close-popup outline no-caps color="primary" label="Close" :disable="busy === 'breakStart'" />
          <q-btn unelevated no-caps color="primary" label="Start Break" :loading="busy === 'breakStart'" @click="onStartBreak" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
// The Time In - Out card: time in, any number of breaks (one at a time, each with its Permission By), time
// out once every break is ended and today's timesheet is filled, and time in again as often as needed. Only
// the latest Time In and Time Out are shown, and the working hours are theirs alone: latest Time In to its Time
// Out (or to now) minus its breaks, counting live; earlier ones of the day are not added in. The server owns
// every figure and every rule (TimeClockRules.cs) and every action
// answers with the fresh status, so a refresh, a second tab or a new login always shows the day as it really
// stands. Between answers this card only adds the seconds that have passed to whichever counter is running.
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from "vue";
import { useRouter } from "vue-router";
import useVuelidate from "@vuelidate/core";
import { required, helpers } from "@vuelidate/validators";
import { useConfirm } from "composables/useConfirm";
import timeInTimeOutService from "modules/timeInTimeOut/timeInTimeOut.service";
import { durationText } from "modules/timeInTimeOut/duration";
import employeesService from "src/modules/employee/employee.service";

// "changed": a Time In, break or Time Out was saved, so a page showing the same records (the dashboard's
// Movement Register panel) can read them again at once.
const emit = defineEmits(["changed"]);

const RESYNC_MS = 60000;
const MAX_SESSION_SECONDS = 24 * 3600 - 1;
const OTHER = "Other";
const DEFAULT_REASONS = ["Commute Break", "Walking Break", "Personal Break", OTHER];

const router = useRouter();
const { confirm } = useConfirm();

const emptyStatus = () => ({
  state: "NotStarted",
  sessionId: null,
  hasEmployee: true,
  onlyTimeInTimeOut: false,
  isOverdue: false,
  timeInDateText: "",
  timeInText: "",
  timeOutDateText: "",
  timeOutText: "",
  grossSeconds: 0,
  breakSeconds: 0,
  workedSeconds: 0,
  timesheetFilled: false,
  timesheetHoursText: "00:00",
  breakReasons: DEFAULT_REASONS,
  breaks: []
});

const loading = ref(true);
const busy = ref("");

const status = ref(emptyStatus());

// A message from the last action (an error, or "Break ended after ..."); it stands until the next action.
const flash = ref(null);

const breakOpen = ref(false);
const breakForm = ref({ reason: "", other: "", approverById: "" });
const breakError = ref("");
// A Permission By the server did not accept (shown on the field, beside the required rule).
const approverError = ref("");
const otherInput = ref(null);

// Permission By, as on the Movement Register's Break form (_addBreak.vue): the same rule and message, the same
// list (employees/leave-approver/list) and the employee's leave approver as the default for each new break.
const breakRules = {
  approverById: { required: helpers.withMessage("Permission By is required", required) }
};
const breakV$ = useVuelidate(breakRules, breakForm);

const employeeApproverList = ref([]);
const employeeApproverFilter = ref([]);
const leaveApproverId = ref("");
let approversRequested = false;

// Whole seconds since the server's last answer, by this device's clock. Only the difference is used, so a
// device clock that is wrong (or in another time zone) does not matter.
const receivedAt = ref(Date.now());
const tick = ref(Date.now());
const elapsed = computed(() => Math.max(0, Math.floor((tick.value - receivedAt.value) / 1000)));

const isNotStarted = computed(() => status.value.state === "NotStarted");
const isWorking = computed(() => status.value.state === "Working");
const isOnBreak = computed(() => status.value.state === "OnBreak");
const isCompleted = computed(() => status.value.state === "Completed");
// Time-in / time-out only mode (the API's appsettings.json, TimeClock:OnlyTimeInTimeOut).
const breaksOff = computed(() => !!status.value.onlyTimeInTimeOut);

// The latest Time In only. Working: total and working time run. On break: total and break run, working time
// stands still. Once timed out, nothing runs.
const live = computed(() => {
  const s = status.value;
  let added = 0;
  if (isWorking.value || isOnBreak.value) {
    added = Math.min(s.grossSeconds + elapsed.value, MAX_SESSION_SECONDS) - s.grossSeconds;
  }
  return {
    gross: s.grossSeconds + added,
    break: s.breakSeconds + (isOnBreak.value ? added : 0),
    worked: s.workedSeconds + (isWorking.value ? added : 0)
  };
});

const stateBadge = computed(() => {
  if (isWorking.value) return { label: "Working", color: "positive", textColor: "white", tip: "You are timed in and your working hours are counting." };
  if (isOnBreak.value) return { label: "On Break", color: "amber-6", textColor: "dark", tip: "You are on a break. Working hours are paused until you click End Break." };
  if (isCompleted.value) return { label: "Completed", color: "primary", textColor: "white", tip: "You have timed out. Use Time In Again if you are back at work; your working hours then count from that Time In." };
  return { label: "Not Clocked In", color: "blue-grey-4", textColor: "white", tip: "You have not timed in today. Click Time In to start." };
});

const heroHint = computed(() => {
  if (isOnBreak.value) return "Paused while you are on a break";
  if (isWorking.value) return breaksOff.value ? "Counting since your time in" : "Counting, breaks excluded";
  if (isCompleted.value) return breaksOff.value ? "Time In to Time Out" : "Time In to Time Out, breaks excluded";
  return "Time In to start your day";
});

const breakCountText = computed(() => {
  const count = status.value.breaks.length;
  return !count ? "No breaks" : count === 1 ? "1 break" : `${count} breaks`;
});

// The date is only worth showing when it is not the obvious one: a Time In on another day.
const showTimeInDate = computed(() =>
  !!status.value.timeInDateText && (status.value.isOverdue || (!!status.value.timeOutDateText && status.value.timeOutDateText !== status.value.timeInDateText))
);
const showTimeOutDate = computed(() =>
  !!status.value.timeOutDateText && status.value.timeOutDateText !== status.value.timeInDateText
);

// Why Time Out cannot be used now: "break" (one is running) or "timesheet" (today's is not filled).
const timeOutBlock = computed(() => {
  if (!(isWorking.value || isOnBreak.value)) return "";
  if (isOnBreak.value) return "break";
  return status.value.timesheetFilled ? "" : "timesheet";
});

// The message line: the last action's message, else the standing Time Out lock while working.
const message = computed(() => {
  if (flash.value) return flash.value;
  if (isWorking.value && !status.value.timesheetFilled) {
    return { type: "warning", text: "Time Out is locked until today’s timesheet is completed.", link: true };
  }
  return null;
});

function say (type, text, link = false) {
  flash.value = { type, text, link };
}

// 04:12:35 for the running counters.
function clock (seconds) {
  const total = Math.max(0, Math.floor(seconds || 0));
  const pad = (value) => String(value).padStart(2, "0");
  return `${pad(Math.floor(total / 3600))}:${pad(Math.floor((total % 3600) / 60))}:${pad(total % 60)}`;
}

// "1h 5m 12s", "3m 47s", "27s", "1h 15m": the format shared with the Movement Register (duration.js).
function human (seconds) {
  return durationText(Math.round(seconds || 0));
}

function breakSeconds (item) {
  return item.isOpen ? item.seconds + elapsed.value : item.seconds;
}

const reasonOptions = computed(() =>
  (status.value.breakReasons?.length ? status.value.breakReasons : DEFAULT_REASONS).map((reason) => ({ label: reason, value: reason }))
);

// The latest Time In and Time Out only, with their own figures.
const summaryItems = computed(() => {
  const s = status.value;
  return [
    { label: "Time In", value: s.timeInText || "—" },
    { label: "Time Out", value: s.timeOutText || "—" },
    { label: "Total Time", value: human(s.grossSeconds) },
    { label: "Total Break", value: human(s.breakSeconds) },
    { label: "Number of Breaks", value: String(s.breaks.length) },
    { label: "Net Working Hours", value: human(s.workedSeconds) },
    { label: "Timesheet Hours", value: `${s.timesheetHoursText || "00:00"} h` }
  ];
});

function apply (resp) {
  status.value = { ...emptyStatus(), ...resp, breaks: resp?.breaks || [], breakReasons: resp?.breakReasons?.length ? resp.breakReasons : DEFAULT_REASONS };
  receivedAt.value = Date.now();
  tick.value = receivedAt.value;

  // A "complete your timesheet" message goes stale once the timesheet is filled (say, in another tab), or
  // once there is nothing to time out of.
  if (flash.value?.link) {
    if (isWorking.value && status.value.timesheetFilled) say("success", "Timesheet found. You can now mark Time Out.");
    else if (!isWorking.value) flash.value = null;
  }
}

async function refresh (silent = false) {
  try {
    const response = await timeInTimeOutService.getMyTimeClockStatus(silent);
    apply(response);
  } catch {
    // The request layer has already said why; the card keeps what it last knew.
  } finally {
    loading.value = false;
  }
}

// The server's refusal text, when there is one, for the message line.
function errorText (error) {
  const data = error?.response?.data;
  if (typeof data === "string" && data.trim()) return data;
  return data?.message || data?.title || "";
}

// One action at a time. Every action answers with the fresh status; when the server refuses one (the state
// changed in another tab or on another device), the card reloads to show what is true now.
async function run (name, action) {
  if (busy.value) return false;
  busy.value = name;
  flash.value = null;
  try {
    apply(await action());
    emit("changed", name);
    return true;
  } catch (error) {
    await refresh(true);
    const text = errorText(error) || "Something went wrong. Please try again.";
    say("error", text, /timesheet/i.test(text));
    return false;
  } finally {
    busy.value = "";
  }
}

function openTimesheet () {
  router.push("/timesheet");
}

// The first Time In of the day, or Time In Again after a Time Out: either becomes the latest Time In.
async function onTimeIn () {
  if (!(isNotStarted.value || isCompleted.value)) return;
  await run("in", () => timeInTimeOutService.timeIn());
}

function openBreakDialog () {
  if (!isWorking.value) {
    say("error", isOnBreak.value ? "A break is already in progress." : "Please Time In first.");
    return;
  }
  breakForm.value = { reason: "", other: "", approverById: leaveApproverId.value || "" };
  breakError.value = "";
  approverError.value = "";
  breakV$.value.$reset();
  breakOpen.value = true;
  // Loaded when the dialog is first needed, as the Break form loads it when it opens.
  if (!approversRequested) {
    approversRequested = true;
    getDefaultLeaveApproverNameForDropdown();
  }
}

// From the Movement Register's Break form (_addBreak.vue): active employees, the leave approver as default.
function getDefaultLeaveApproverNameForDropdown () {
  employeesService.getDefaultLeaveApproverNameForDropdown().then((resp) => {
    const responseData = resp.employees.map(item => ({
      text: item.person.fullName,
      value: item.id
    }));
    employeeApproverList.value = responseData;
    employeeApproverFilter.value = responseData;
    leaveApproverId.value = resp.leaveApproverId;
    if (breakOpen.value && !breakForm.value.approverById) {
      breakForm.value.approverById = resp.leaveApproverId;
    }
  }).catch(() => {
    // The request layer has already said why; opening the dialog again tries again.
    approversRequested = false;
  });
}
function getDefaultLeaveApproverNameForFilter (val, update, abort) {
  update(() => {
    const needle = val ? val.toLowerCase() : "";
    if (needle === "") {
      employeeApproverList.value = employeeApproverFilter.value;
    } else {
      employeeApproverList.value = employeeApproverFilter.value.filter(v => v.text.toLowerCase().includes(needle));
    }
  });
}

function onReasonPicked (value) {
  breakError.value = "";
  if (value === OTHER) nextTick(() => otherInput.value?.focus());
}

async function onStartBreak () {
  const { reason, approverById } = breakForm.value;
  const other = breakForm.value.other.trim();
  breakError.value = !reason
    ? "Please select a break reason."
    : reason === OTHER && !other ? "Please enter a reason for your break." : "";
  // Permission By is checked the way the Break form checks it, together with the reason.
  const isValid = await breakV$.value.$validate();
  if (breakError.value || !isValid) return;
  const started = await run("breakStart", () => timeInTimeOutService.startBreak(status.value.sessionId, {
    breakReason: reason,
    otherReason: reason === OTHER ? other : "",
    approverById
  }));
  if (!started && isWorking.value && flash.value) {
    // Refused while the employee can still start a break (a reason or Permission By the server did not
    // accept): the dialog stays open with the message, so the choice can be corrected.
    const text = flash.value.text;
    flash.value = null;
    if (/permission by/i.test(text)) approverError.value = text;
    else breakError.value = text;
    return started;
  }
  // Started, or the state changed meanwhile (say, a break started in another tab): the card has the truth.
  breakOpen.value = false;
  return started;
}

async function onEndBreak () {
  const running = status.value.breaks.find((item) => item.isOpen);
  const ended = await run("breakEnd", () => timeInTimeOutService.endBreak(status.value.sessionId));
  if (ended && running) {
    const done = status.value.breaks.find((item) => item.id === running.id);
    say("success", `Break ended after ${human(done ? done.seconds : running.seconds + elapsed.value)}. You are back to Working.`);
  }
}

// A click on the disabled Time Out explains what is still missing.
function onTimeOutBlockedClick () {
  if (busy.value || !timeOutBlock.value) return;
  if (timeOutBlock.value === "break") say("error", "Please end your active break before marking Time Out.");
  else say("error", "Please complete your timesheet for today before marking Time Out.", true);
}

async function onTimeOut () {
  if (timeOutBlock.value) {
    onTimeOutBlockedClick();
    return;
  }
  const ok = await confirm({
    title: "Time Out",
    message: `Are you sure you want to time out? You have worked ${human(live.value.worked)}` +
      (live.value.break ? `, with ${human(live.value.break)} of breaks.` : "."),
    confirmLabel: "Yes",
    cancelLabel: "No"
  });
  if (!ok) return;
  await run("out", () => timeInTimeOutService.timeOut(status.value.sessionId));
}

function onVisible () {
  if (document.visibilityState === "visible" && !busy.value) refresh(true);
}

let tickTimer = null;
let resyncTimer = null;

onMounted(() => {
  refresh();
  tickTimer = setInterval(() => { tick.value = Date.now(); }, 1000);
  // Catches a time-in or a break made in another tab, a timesheet just filled, and the day rolling over.
  resyncTimer = setInterval(() => { if (!busy.value && document.visibilityState === "visible") refresh(true); }, RESYNC_MS);
  document.addEventListener("visibilitychange", onVisible);
});

onBeforeUnmount(() => {
  clearInterval(tickTimer);
  clearInterval(resyncTimer);
  document.removeEventListener("visibilitychange", onVisible);
});
</script>

<style scoped>
.time-clock-wrap {
  display: flex;
  flex-direction: column;
  gap: 8px;
}
.time-clock {
  border-radius: 12px;
}
.time-clock__head {
  row-gap: 4px;
}
.time-clock__state {
  padding: 4px 10px;
  border-radius: 12px;
  font-size: 12px;
}
.time-clock__body {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 16px 32px;
}
.time-clock__timer {
  font-size: 28px;
  font-weight: 600;
  line-height: 1.15;
  color: var(--q-primary);
  font-variant-numeric: tabular-nums;
}
.time-clock__stats {
  display: flex;
  flex-wrap: wrap;
  gap: 12px 28px;
  flex: 1 1 320px;
}
.time-clock__stat {
  min-width: 84px;
}
.time-clock__value {
  font-size: 15px;
  font-weight: 600;
  color: var(--ink-900);
  font-variant-numeric: tabular-nums;
}
.time-clock__num {
  font-variant-numeric: tabular-nums;
}
.time-clock__hint {
  font-size: 12px;
  color: var(--ink-500);
}
.time-clock__help {
  cursor: help;
}
.time-clock__actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-left: auto;
}
.time-clock__break-btn {
  color: #8a5300 !important;
}
.time-clock__out {
  display: inline-flex;
}
/* A disabled button swallows clicks; letting them through to the wrapper lets it explain the lock. */
.time-clock__out :deep(.q-btn.disabled) {
  pointer-events: none;
}
.time-clock__msg {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin: 0 16px 10px;
  padding: 6px 12px;
  border-radius: 6px;
  font-size: 13px;
  font-weight: 500;
}
.time-clock__msg--warning {
  background: #fdf1dc;
  color: #8a5300;
}
.time-clock__msg--error {
  background: #fbe7e4;
  color: #b03a2e;
}
.time-clock__msg--success {
  background: #e5f6ea;
  color: #17803a;
}
.time-clock__breaks {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 4px;
}
.time-clock__chip {
  display: flex;
  align-items: center;
  gap: 8px;
  max-width: 100%;
  padding: 3px 10px;
  border: 1px solid var(--line);
  border-radius: 8px;
  font-size: 13px;
  color: var(--ink-700);
}
.time-clock__chip--live {
  border-color: #e8a317;
  background: #fdf1dc;
}
.time-clock__summary {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
  gap: 14px;
}
.time-clock__reasons :deep(.q-radio) {
  display: flex;
  width: 100%;
  margin-bottom: 8px;
  padding: 2px 6px;
  border: 1px solid var(--line, #dfe3e8);
  border-radius: 6px;
}
.time-clock__reasons :deep(> div) {
  margin-left: 0;
}
.time-clock__error {
  min-height: 18px;
  margin-top: 4px;
  font-size: 12px;
  color: #b03a2e;
}
@media (max-width: 599px) {
  .time-clock__actions {
    width: 100%;
    margin-left: 0;
  }
  .time-clock__actions > * {
    flex: 1 1 auto;
  }
}
</style>
