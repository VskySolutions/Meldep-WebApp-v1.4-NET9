<template>
  <!-- 500px at the least, the width of the Project list's filter panel: room for the label beside each control. -->
  <app-filter-drawer v-model="open" :chips="filters.chips.value" :show-chips="showChips" :min-width="500" @remove="filters.clear" @clear="filters.clearAll">
    <div class="section-subhead q-mt-none">Where</div>
    <multi-select-dropdown
      :model-value="search.projectIds || []"
      label="Project"
      :options="narrow('projects', lookups.projects.list.value)"
      :filter="filterFor('projects')"
      @update:model-value="setList('projectIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.projectModuleIds || []"
      label="Project Module"
      label-tooltip="Modules of the selected projects."
      :options="narrow('modules', lookups.modules.list.value)"
      :filter="filterFor('modules')"
      :disable="!search.projectIds?.length"
      @update:model-value="setList('projectModuleIds', $event)"
    />

    <div class="section-subhead">What</div>
    <requirement-filter-row label="Requirement No.">
      <q-input
        :model-value="search.requirementNumber"
        class="q-mx-sm w-100 h-auto"
        dense
        mask="##########"
        aria-label="Requirement No."
        @update:model-value="search.requirementNumber = $event ?? ''"
      />
    </requirement-filter-row>
    <requirement-filter-row label="Requirement" label-tooltip="Requirements whose title contains this text.">
      <q-input
        :model-value="search.name"
        class="q-mx-sm w-100 h-auto"
        dense
        aria-label="Requirement"
        @update:model-value="search.name = $event ?? ''"
      />
    </requirement-filter-row>
    <multi-select-dropdown
      :model-value="search.statusIds || []"
      label="Status"
      :options="narrow('statuses', lookups.statuses.list.value)"
      :filter="filterFor('statuses')"
      :is-show-all="true"
      :show-bg-color="true"
      @update:model-value="setList('statusIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.priorityIds || []"
      label="Priority"
      :options="narrow('priorities', lookups.priorities.list.value)"
      :filter="filterFor('priorities')"
      :is-show-all="true"
      :show-bg-color="true"
      @update:model-value="setList('priorityIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.approvalStatusIds || []"
      label="Approval Status"
      :options="narrow('approvalStatuses', lookups.approvalStatuses.list.value)"
      :filter="filterFor('approvalStatuses')"
      :is-show-all="true"
      @update:model-value="setList('approvalStatusIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.requirementTypeIds || []"
      label="Type"
      :options="narrow('types', lookups.types.list.value)"
      :filter="filterFor('types')"
      :is-show-all="true"
      @update:model-value="setList('requirementTypeIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.areaIds || []"
      label="Area"
      :options="narrow('areas', lookups.areas.list.value)"
      :filter="filterFor('areas')"
      :is-show-all="true"
      @update:model-value="setList('areaIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.workspaceIds || []"
      label="Workspace"
      :options="narrow('workspaces', lookups.workspaces.list.value)"
      :filter="filterFor('workspaces')"
      :is-show-all="true"
      @update:model-value="setList('workspaceIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.requirementTagIds || []"
      label="Tags"
      :options="narrow('tags', lookups.requirementTags.list.value)"
      :filter="filterFor('tags')"
      :show-bg-color="true"
      @update:model-value="setList('requirementTagIds', $event)"
    />

    <div class="section-subhead">Who</div>
    <multi-select-dropdown
      :model-value="search.requirementOwnerIds || []"
      label="Requirement Owner"
      :options="narrow('owners', lookups.employees.list.value)"
      :filter="filterFor('owners')"
      @update:model-value="setList('requirementOwnerIds', $event)"
    />
    <multi-select-dropdown
      :model-value="search.customerOwnerIds || []"
      label="Customer Owner"
      :options="narrow('customerOwners', lookups.customers.list.value)"
      :filter="filterFor('customerOwners')"
      @update:model-value="setList('customerOwnerIds', $event)"
    />
    <single-select-dropdown
      :model-value="search.identifiedUserTypeId"
      label="Identifier"
      label-tooltip="Whether the requirement was raised by an employee or by the customer."
      :options="narrow('identifiers', lookups.identifiers.list.value)"
      :filter="filterFor('identifiers')"
      @update:model-value="search.identifiedUserTypeId = $event ?? null"
    />
    <multi-select-dropdown
      v-if="filters.identifierText.value === 'Customer'"
      :model-value="search.identifiedCustomerIds || []"
      label="Identified By (Customer)"
      :options="narrow('identifiedCustomers', lookups.customers.list.value)"
      :filter="filterFor('identifiedCustomers')"
      @update:model-value="setList('identifiedCustomerIds', $event)"
    />
    <multi-select-dropdown
      v-if="filters.identifierText.value === 'Employee'"
      :model-value="search.identifiedEmployeeIds || []"
      label="Identified By (Employee)"
      :options="narrow('identifiedEmployees', lookups.employees.list.value)"
      :filter="filterFor('identifiedEmployees')"
      @update:model-value="setList('identifiedEmployeeIds', $event)"
    />

    <div class="section-subhead">When</div>
    <requirement-filter-date v-model="search.plannedEndFromDate" label="Due From Date" :max-date="search.plannedEndToDate || ''" />
    <requirement-filter-date v-model="search.plannedEndToDate" label="Due To Date" :min-date="search.plannedEndFromDate || ''" />
    <div v-if="invalid(search.plannedEndFromDate, search.plannedEndToDate)" class="rfd__warn text-caption text-negative">"Due From" is after "Due To" — nothing can match both.</div>
    <requirement-filter-date v-model="search.fromDate" label="Created From Date" :max-date="search.toDate || ''" />
    <requirement-filter-date v-model="search.toDate" label="Created To Date" :min-date="search.fromDate || ''" />
    <div v-if="invalid(search.fromDate, search.toDate)" class="rfd__warn text-caption text-negative">"Created From" is after "Created To" — nothing can match both.</div>
    <requirement-filter-date v-model="search.updatedFromDate" label="Updated From Date" :max-date="search.updatedToDate || ''" />
    <requirement-filter-date v-model="search.updatedToDate" label="Updated To Date" :min-date="search.updatedFromDate || ''" />
    <div v-if="invalid(search.updatedFromDate, search.updatedToDate)" class="rfd__warn text-caption text-negative">"Updated From" is after "Updated To" — nothing can match both.</div>

    <div class="section-subhead">Flags</div>
    <requirement-filter-row v-for="flag in FLAGS" :key="flag.key" :label="flag.label">
      <q-toggle
        :model-value="search[flag.key] === true"
        :color="flag.color"
        :aria-label="flag.label"
        dense
        class="q-mx-sm"
        @update:model-value="search[flag.key] = $event ? true : null"
      />
    </requirement-filter-row>
    <requirement-filter-row label="Converted into tasks">
      <q-btn-toggle
        :model-value="search.hasTasks === null || search.hasTasks === undefined ? 'any' : (search.hasTasks ? 'yes' : 'no')"
        no-caps
        unelevated
        dense
        toggle-color="primary"
        color="grey-3"
        text-color="grey-8"
        class="q-mx-sm"
        :options="[{ label: 'Any', value: 'any' }, { label: 'Yes', value: 'yes' }, { label: 'Not yet', value: 'no' }]"
        @update:model-value="search.hasTasks = $event === 'any' ? null : $event === 'yes'"
      />
    </requirement-filter-row>
  </app-filter-drawer>
</template>

<script setup>
// The requirement list's filter drawer: one control per server filter, bound straight to the search
// model, grouped Where / What / Who / When / Flags, with the lookups loaded the first time it opens.
// The controls are the ones the other lists filter with (the Project list's): the standard dropdowns,
// and a text box, a date and a switch in the same label-left row.
import { watch } from "vue";
import AppFilterDrawer from "components/common/AppFilterDrawer.vue";
import MultiSelectDropdown from "components/form-inputs/_multiSelectDropdown.vue";
import SingleSelectDropdown from "components/form-inputs/_singleSelectDropdown.vue";
import RequirementFilterRow from "modules/requirement-v2/components/RequirementFilterRow.vue";
import RequirementFilterDate from "modules/requirement-v2/components/RequirementFilterDate.vue";
import { useOptionSearch } from "composables/form-inputs/useOptionSearch";
import { toIsoDate } from "composables/useDateFormat";

const open = defineModel({ type: Boolean, default: false });
const search = defineModel("search", { type: Object, required: true });

const props = defineProps({
  // useRequirementLookups() and useRequirementFilters() from the page.
  lookups: { type: Object, required: true },
  filters: { type: Object, required: true },
  // The row of active-filter chips above the list (the page hides it while its header is folded).
  showChips: { type: Boolean, default: true }
});

// The lookup lists also name the chips, the status tiles and the row badges, so what is typed into a
// dropdown narrows that dropdown's own copy and never the list itself.
const { filterFor, narrow } = useOptionSearch();

// The dropdown's clear button hands back null; the list filters are always arrays.
const setList = (key, value) => {
  search.value[key] = value || [];
};

const FLAGS = [
  { key: "overdue", label: "Overdue only", color: "negative" },
  { key: "dueSoon", label: "Due within 7 days", color: "warning" },
  { key: "notApproved", label: "Not approved", color: "info" },
  { key: "myRequirements", label: "My requirements", color: "primary" },
  { key: "pinnedOnly", label: "Pinned by me", color: "primary" }
];

const invalid = (fromText, toText) => {
  const from = toIsoDate(fromText);
  const to = toIsoDate(toText);
  return !!from && !!to && from > to;
};

watch(open, (isOpen) => {
  if (isOpen) props.lookups.ensureFilterLookups();
});
</script>

<style scoped>
/* The rows space themselves (the standard 8px under each), so the drawer adds no gap of its own. */
:deep(.app-filter-drawer__fields) {
  gap: 0;
  padding: 10px 12px;
}
:deep(.app-filter-drawer__fields .section-subhead) {
  margin-top: 10px;
  margin-bottom: 2px;
}
.rfd__warn {
  margin: -4px 8px 8px;
}
</style>
