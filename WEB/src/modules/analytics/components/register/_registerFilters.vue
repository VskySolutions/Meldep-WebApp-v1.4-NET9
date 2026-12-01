<template>
  <div class="tsr-filters">
    <!-- The period and how the grid is drawn. -->
    <div class="tsr-filters__view">
      <div class="tsr-filters__field tsr-filters__field--scroll">
        <app-field-label label="Period" />
        <app-segmented-control
          :model-value="preset"
          :options="presetOptions"
          aria-label="Period preset"
          @update:model-value="$emit('update:preset', $event)"
        />
      </div>

      <register-week-picker
        v-if="preset === 'byWeek'"
        :model-value="weekEnd"
        @update:model-value="$emit('update:weekEnd', $event)"
      />

      <app-date-field
        v-if="preset === 'custom'"
        :model-value="from"
        label="From"
        :clearable="false"
        :max-date="to || ''"
        :error="!!rangeError"
        class="tsr-filters__date"
        @update:model-value="pickDate('from', $event)"
      />
      <app-date-field
        v-if="preset === 'custom'"
        :model-value="to"
        label="To"
        :clearable="false"
        :min-date="from || ''"
        :error="!!rangeError"
        :error-message="rangeError"
        class="tsr-filters__date"
        @update:model-value="pickDate('to', $event)"
      />
      <div v-if="preset === 'custom'" class="tsr-filters__field tsr-filters__field--bare">
        <q-btn
          unelevated
          no-caps
          color="primary"
          label="Apply"
          class="tsr-filters__btn"
          :disable="!!rangeError"
          :loading="loading"
          @click="$emit('apply')"
        />
      </div>

      <div class="tsr-filters__field tsr-filters__field--scroll">
        <app-field-label :label="densityLabel" />
        <app-segmented-control
          :model-value="density"
          :options="densityChoices"
          :aria-label="densityLabel"
          @update:model-value="$emit('update:density', $event)"
        />
      </div>
      <div class="tsr-filters__field">
        <app-field-label label="Columns" />
        <q-toggle
          :model-value="filters.hideHolidays"
          dense
          label="Hide Sundays & holidays"
          class="tsr-filters__toggle"
          @update:model-value="set('hideHolidays', $event)"
        />
      </div>
    </div>

    <!-- Who is listed: Meldep's standard dropdowns, in a grid that reflows with the width. -->
    <div class="tsr-filters__grid">
      <multi-select-dropdown
        v-for="s in selects"
        :key="s.key"
        :model-value="filters[s.key] || []"
        :label="s.label"
        :label-tooltip="s.info || ''"
        :options="s.list"
        :filter="s.filter"
        container-class="tsr-filters__dd"
        :class="{ 'tsr-filters__dd--wide': s.wide }"
        @update:model-value="set(s.key, $event)"
      />
      <app-text-field
        :model-value="search"
        label="Search"
        placeholder="Name, code or department"
        clearable
        @update:model-value="$emit('update:search', $event || '')"
      />
      <div v-if="activeCount" class="tsr-filters__field tsr-filters__field--bare">
        <q-btn
          flat
          no-caps
          dense
          color="grey-8"
          icon="o_filter_alt_off"
          :label="activeCount === 1 ? 'Clear 1 filter' : `Clear ${activeCount} filters`"
          class="tsr-filters__btn tsr-filters__btn--start"
          @click="$emit('clear')"
        />
      </div>
    </div>
  </div>
</template>

<script setup>
// The register's filters, under the title bar, in two top-aligned blocks: the period and how the grid is
// drawn, then who is listed. The second block is a grid of Meldep's standard dropdown (the one the other
// lists filter with), so the controls keep an even gap and reflow from many columns down to one.
// Everything but the period is applied in the browser to the rows already loaded, so a change shows at
// once; the period reloads (presets at once, By Weeks on each Sunday picked, Custom on Apply). Team Lead
// and Team Members come from the org structure: the members list follows the chosen leads. Both registers use
// it as is; a register can add selects of its own (extraSelects) and name its own cell densities.
import { computed } from "vue";
import { useOptionSearch } from "composables/form-inputs/useOptionSearch";
import AppSegmentedControl from "components/common/AppSegmentedControl.vue";
import AppDateField from "components/common/AppDateField.vue";
import AppTextField from "components/common/AppTextField.vue";
import AppFieldLabel from "components/common/AppFieldLabel.vue";
import MultiSelectDropdown from "components/form-inputs/_multiSelectDropdown.vue";
import RegisterWeekPicker from "modules/analytics/components/register/_registerWeekPicker.vue";
import { PRESETS } from "modules/analytics/composables/useDateRangePresets";

const props = defineProps({
  preset: { type: String, default: "thisWeek" },
  from: { type: String, default: "" },
  to: { type: String, default: "" },
  // ISO Sunday that ends the week shown by the "By Weeks" preset.
  weekEnd: { type: String, default: "" },
  loading: { type: Boolean, default: false },
  rangeError: { type: String, default: "" },
  // { departments: [], teamLeads: [], teamMembers: [], shifts: [], excludeTypes: [], excludeEmployees: [], states: [], hideHolidays: false }
  filters: { type: Object, required: true },
  // { departments: [{label,value}], teamLeads: [...], teamMembers: [...], shifts: [...], employmentTypes: [...], excludeEmployees: [...], states: [...] }
  options: { type: Object, required: true },
  search: { type: String, default: "" },
  density: { type: String, default: "hours" },
  // How many filters are active, for the Clear button.
  activeCount: { type: Number, default: 0 },
  // The density choices and their label, when a register shows its cells in other ways than the default three.
  densityOptions: { type: Array, default: null },
  densityLabel: { type: String, default: "Density" },
  // Extra multi-selects after "Day state": [{ key, label, info }]. The value lives in filters[key] and the
  // choices in options[key].
  extraSelects: { type: Array, default: () => [] }
});

const emit = defineEmits([
  "update:preset", "update:from", "update:to", "update:weekEnd", "apply",
  "update:filters", "update:search", "update:density", "clear"
]);

const presetOptions = PRESETS.map((p) => ({ value: p.value, label: p.label, icon: p.icon }));

const DEFAULT_DENSITIES = [
  { value: "auto", label: "Auto", tooltip: "Hours for up to two weeks, compact beyond" },
  { value: "hours", label: "Hours", icon: "o_view_comfy", tooltip: "Show the logged hours in every cell" },
  { value: "compact", label: "Compact", icon: "o_view_compact", tooltip: "Icons only; fits a whole month" }
];

const densityChoices = computed(() => props.densityOptions || DEFAULT_DENSITIES);

// ---- dropdowns ---------------------------------------------------------------------------------------
// "ids": the values are record ids, so one the loaded rows do not offer has no name of its own to show.
// "wide": the choices are people's names, so the dropdown takes two columns and its chips sit side by side.
const BEFORE_STATES = [
  { key: "departments", label: "Department" },
  {
    key: "teamLeads",
    label: "Team Lead",
    ids: true,
    info: "The manager on the employee's org-structure record. Picking leads keeps their people and the leads themselves; “No team lead (NA)” keeps employees with no lead."
  },
  {
    key: "teamMembers",
    label: "Team Members",
    ids: true,
    wide: true,
    info: "Employees of the chosen team leads, and the leads themselves.",
    show: (filters) => filters.teamLeads.length > 0
  },
  {
    key: "shifts",
    label: "Shift",
    info: "The shift on the employee's designation record. Employees with no shift are judged with the default shift."
  },
  {
    key: "excludeTypes",
    optionsKey: "employmentTypes",
    label: "Exclude employment type",
    info: "Employees of the chosen employment types are left out of the grid, the tiles and the export. The type is the one on the employee's latest employment type record. “On Contract” is left out unless you remove it here."
  },
  {
    key: "excludeEmployees",
    label: "Exclude employees",
    ids: true,
    wide: true,
    info: "The chosen employees are left out of the grid, the tiles and the export, whatever the other filters say. The choice is remembered until you remove them here or clear the filters."
  },
  {
    key: "states",
    label: "Day state",
    info: "Keeps the employees who have at least one day in any of the chosen states within the period."
  }
];

// What is typed into a dropdown narrows that dropdown's own copy of the options.
const { filterFor, narrow } = useOptionSearch();

const selects = computed(() => [...BEFORE_STATES, ...props.extraSelects]
  .filter((s) => !s.show || s.show(props.filters))
  .map((s) => {
    const offered = props.options[s.optionsKey || s.key] || [];
    const list = offered.map((o) => ({ text: String(o.label ?? ""), value: o.value }));

    // A saved choice the loaded rows do not offer (or have not offered yet) keeps a chip, so it can be removed.
    const known = new Set(list.map((o) => o.value));
    for (const value of props.filters[s.key] || []) {
      if (!known.has(value)) list.push({ text: !offered.length || s.ids || value === "__none__" ? "…" : String(value), value });
    }

    return { ...s, list: narrow(s.key, list), filter: filterFor(s.key) };
  }));

function pickDate (which, value) {
  emit(`update:${which}`, value || "");
  if (props.preset !== "custom") emit("update:preset", "custom");
}

function set (key, value) {
  emit("update:filters", { ...props.filters, [key]: Array.isArray(props.filters[key]) ? (value || []) : value });
}
</script>

<style scoped>
/* Two blocks, one above the other; inside each, every control is top-aligned with its label above it. */
.tsr-filters {
  display: flex;
  flex-direction: column;
  gap: 14px;
  padding: 12px 16px 14px;
  /* The bar's own width, not the window's, decides how its grid is laid out. */
  container: tsr-filters / inline-size;
}
.tsr-filters__view {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  gap: 12px 24px;
}
/* As many equal columns as fit, never narrower than 220px: about six on a desktop, one on a phone. */
.tsr-filters__grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(220px, 100%), 1fr));
  align-items: start;
  gap: 12px 24px;
}
/* Two columns for the dropdowns of names, once the bar is wide enough to hold two (2 × 220px + the gap). */
@container tsr-filters (min-width: 464px) {
  .tsr-filters__dd--wide {
    grid-column: span 2;
  }
}
.tsr-filters__field {
  display: flex;
  flex-direction: column;
  min-width: 0;
  max-width: 100%;
}
/* A segmented control wider than a phone scrolls inside its own box rather than widening the page. */
.tsr-filters__field--scroll {
  overflow-x: auto;
}
/* A button with no label of its own starts where the controls beside it start (label 18px + 4px). */
.tsr-filters__field--bare {
  padding-top: 22px;
}
/* In a single column nothing sits beside the Clear button, so it needs no label's worth of room. */
@container tsr-filters (max-width: 463px) {
  .tsr-filters__grid .tsr-filters__field--bare {
    padding-top: 0;
  }
}

/* One label style and height across the bar (the standard dropdown's), so the controls line up. */
.tsr-filters :deep(.app-field-label),
.tsr-filters :deep(label.Cutomlabel) {
  display: flex;
  align-items: center;
  min-height: 18px;
  margin: 0 0 4px;
  font-size: 13px;
  font-weight: 400;
  line-height: 1.2;
  color: var(--q-dark);
  white-space: nowrap;
}

/* The standard dropdown, fitted to its grid cell: no side margins, and as tall as the fields beside it
   while empty (it still grows with its chips). */
.tsr-filters__grid :deep(.tsr-filters__dd .q-select) {
  margin-left: 0;
  margin-right: 0;
}
.tsr-filters__grid :deep(.tsr-filters__dd .q-field__control) {
  min-height: 40px !important;
}

.tsr-filters__field :deep(.app-segmented) {
  height: 40px;
  flex: none;
  align-self: flex-start;
}
.tsr-filters__field :deep(.app-segmented__item) {
  min-height: 38px;
  white-space: nowrap;
}
.tsr-filters__toggle {
  height: 40px;
}
.tsr-filters__date {
  width: 150px;
}
.tsr-filters__btn {
  height: 40px;
}
.tsr-filters__btn--start {
  align-self: flex-start;
}
</style>
