<template>
  <q-page padding>
    <q-card class="project6">
      <q-card-section class="card-header with-tools">
        <div class="row items-center">
          <div class="col-12 col-md-3">
            <q-breadcrumbs class="text-brown text-weight-bold text-h3">
              <template #separator>
                <q-icon size="1.5em" name="o_chevron_right" color="primary" />
              </template>
              <q-breadcrumbs-el label="My Work" />
              <q-breadcrumbs-el label="My Task and Activities" />
            </q-breadcrumbs>
          </div>
          <div class="col-12 col-md-4">
            <div class="row items-center">
              <span v-if="Object.keys(appliedFilters).length > 0" class="text-grey-10 text-caption" style="font-weight: 600;">Filters On :</span>
              <q-chip v-for="(value, key) in appliedFilters" :key="key" class="bg-grey-3 text-grey-10 text-caption q-mr-xs filter-chip">
                <q-badge v-if="getFilterCount(key) > 0" color="grey-7" floating>{{ getFilterCount(key) }}</q-badge>
                {{ key }} <q-icon name="o_info" class="q-ml-xs" /> <q-icon name="o_clear" class="q-ml-xs" @click="onClearFilters(key)" /> <q-tooltip>{{ value }}</q-tooltip>
              </q-chip>
            </div>
          </div>
          <div class="col-12 col-md-5">
            <div class="row items-center justify-end no-wrap">
              <div class="row items-center" style="flex-wrap: nowrap;">
                <div class="search-container position-relative">
                  <searchFilterBar
                    v-model="search.searchText"
                    :loading="searchLoader"
                    :applied-filters="appliedFilters"
                    @toggle-filter="showFilter = !showFilter"
                  />
                  <!-- Dropdown Content -->
                  <q-menu v-model="showFilter" anchor="bottom left" self="top left" persistent no-parent-event style="width: 500px;" @click-outside="showFilter = false">
                    <q-card class="q-pa-sm">
                      <div class="row items-center q-mb-sm">
                        <div class="col-lg-5 col-md-5 col-sm-12 col-xs-12">
                          <label class="Cutomlabel q-mt-sm fs-13">Task Number</label>
                        </div>
                        <div class="col-lg-7 col-md-7 col-sm-12 col-xs-12">
                          <q-input v-model="search.projectTaskNumber" fill-input class="q-mx-sm w-100 h-auto" :dense="true" />
                        </div>
                      </div>
                      <multiSelectDropdown
                        v-model="search.projectIds"
                        label="Project Name"
                        :options="projectNameDropdown.list.value"
                        :filter="projectNameDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.projectModuleIds"
                        label="Project Module"
                        :disable="!search.projectIds?.length"
                        :options="projectModulesByProjectIdForDropdown.list.value"
                        :filter="projectModulesByProjectIdForDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.requirementIds"
                        label="Requirement"
                        :disable="!search.projectModuleIds?.length"
                        :options="requirementsByProjectModuleIdForDropdown.list.value"
                        :filter="requirementsByProjectModuleIdForDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.projectTaskIds"
                        label="Task Name"
                        :disable="!search.requirementIds?.length"
                        :options="projectTasksByProjectIdAndModuleIdForDropdown.list.value"
                        :filter="projectTasksByProjectIdAndModuleIdForDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.assignedToIds"
                        label="Owner"
                        :options="activeEmployeesDropdown.list.value"
                        :filter="activeEmployeesDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.activityNameIds"
                        label="Activity Type"
                        class="hidden"
                        :options="projectTaskActivityNameDropdown.list.value"
                        :filter="projectTaskActivityNameDropdown.filter"
                      />
                      <multiSelectDropdown
                        v-model="search.activityStatusIds"
                        label="Activity Status"
                        :options="projectTaskActivityStatusDropdown.list.value"
                        :filter="projectTaskActivityStatusDropdown.filter"
                        :isShowAll="true"
                      />
                      <multiSelectDropdown
                        v-model="search.statusIds"
                        label="Task Status"
                        :options="projectTaskStatusForDropdown.list.value"
                        :filter="projectTaskStatusForDropdown.filter"
                        :isShowAll="true"
                      />
                      <!-- <singleSelectDropdown
                        v-model="search.activeStatus"
                        label="Active/Inactive"
                        :options="projectTaskActivityActiveInActiveDropdown.list.value"
                      /> -->
                      <div class="row items-center q-mb-sm">
                        <div class="col-lg-5 col-md-5 col-sm-12 col-xs-12">
                          <label class="Cutomlabel q-mt-sm fs-13">Active/Inactive</label>
                        </div>
                        <div class="col-lg-7 col-md-7 col-sm-12 col-xs-12">
                          <q-select
                            v-model="search.activeStatus"
                            clearable
                            class="q-mx-sm w-100 h-auto"
                            stack-label
                            hide-bottom-space
                            use-input
                            :dense="true"
                            :options="statusList"
                            emit-value
                            map-options
                            :popup-content-class="customPopupContentClass"
                          />
                        </div>
                      </div>
                      <div class="row items-center q-mb-sm">
                        <div class="col-lg-5 col-md-5 col-sm-12 col-xs-12">
                          <label class="Cutomlabel q-mt-sm fs-13">Sprint Week End Date</label>
                        </div>
                        <div class="col-lg-7 col-md-7 col-sm-12 col-xs-12">
                          <div class="input-group q-mx-sm w-100 h-auto">
                            <q-input v-model="search.sprintWeekEndDate" fill-input dense mask="##/##/####">
                              <template #append>
                                <q-icon name="o_calendar_month" class="cursor-pointer">
                                  <q-popup-proxy ref="qDateProxy" transition-show="scale" transition-hide="scale">
                                    <q-date
                                      v-model="search.sprintWeekEndDate"
                                      :options="isSunday"
                                      mask="MM/DD/YYYY"
                                      @update:model-value="() => $refs.qDateProxy.hide()"
                                    />
                                  </q-popup-proxy>
                                </q-icon>
                              </template>
                            </q-input>
                          </div>
                        </div>
                      </div>
                      <!-- Search and Clear Buttons -->
                      <div class="row justify-end q-gutter-sm q-mb-sm">
                        <q-btn
                          style="width: 20%;"
                          outline color="primary"
                          label="Search"
                          class="btnRounded"
                          no-caps
                          @click="() => { showFilter = false; onSearch(); }"
                        />
                        <q-btn
                          style="width: 20%;"
                          outline
                          color="grey-4"
                          label="Clear"
                          class="text-grey-9 btnRounded"
                          no-caps
                          @click="onAdvanceClear"
                        />
                        <q-btn
                          style="width: 20%;"
                          outline
                          color="negative"
                          label="Close"
                          class="btnRounded"
                          no-caps
                          @click="() => { showFilter = false; }"
                        />
                      </div>
                    </q-card>
                  </q-menu>
                </div>
              </div>
              <q-menu v-model="showMultiSelectOptions" anchor="bottom right" self="top right" persistent no-parent-event style="width: 300px;">
                <q-card class="q-pa-sm">
                  <div class="text-subtitle2 q-mt-sm q-mb-sm">Click one of the options below</div><q-separator />
                  <q-list style="min-width: 200px">
                    <q-item
                      v-for="opt in selectedFieldOptions"
                      :key="opt.value"
                      clickable
                      :active="selectedField === opt.value"
                      active-class="bg-primary text-white"
                      @click="selectedField = opt.value"
                    >
                      <q-item-section avatar>
                        <q-icon
                          :name="opt.icon"
                          size="xs"
                          class="cursor-pointer"
                          :color="selectedField === opt.value ? 'primary' : 'grey-7'"
                        />
                      </q-item-section>
                      <q-item-section>{{ opt.label }}</q-item-section>
                    </q-item>
                  </q-list>
                </q-card>
              </q-menu>
              <div class="q-ml-xs">
                <q-btn
                  v-if="!isViewer"
                  color="primary"
                  :class="routeName === 'project-tast-activities'? 'hidden' : ''"
                  outline
                  label="Fill Daily Plan"
                  type="button"
                  no-caps
                  class="btnRounded q-mr-sm q-px-lg"
                  :disabled="ActivityIds.length === 0 || rows.some(project => project.activities.some(r => ActivityIds.includes(r.id) && !r.active))"
                  @click="onSendDailyPlan"
                />
                <q-btn
                  v-if="!isViewer"
                  color="primary"
                  :class="routeName === 'project-tast-activities'? 'hidden' : ''"
                  outline
                  label="Fill Timesheet"
                  type="button"
                  no-caps
                  class="btnRounded q-px-lg"
                  :disabled="ActivityIds.length === 0 || rows.some(project => project.activities.some(r => ActivityIds.includes(r.id) && !r.active))"
                  @click="onSendTimesheet"
                />
                <q-btn
                  icon="o_checklist"
                  outline
                  no-caps
                  class="text-primary btnRounded q-ml-sm"
                  :disabled="ActivityIds.length === 0 || hasNonEditableSelectedActivity"
                  @click.stop="showMultiSelectOptions = !showMultiSelectOptions"
                >
                  <q-badge
                    v-if="ActivityIds?.length > 0"
                    :label="ActivityIds.length"
                    class="primary"
                    floating
                  />
                  <q-tooltip>
                    {{
                      isViewer && hasNonEditableSelectedActivity
                        ? "Some selected activities do not have edit permission."
                        : "Multi Actions"
                    }}
                  </q-tooltip>
                </q-btn>
                <q-btn
                  v-if="ActivityIds.length > 0"
                  icon="o_restart_alt"
                  outline
                  no-caps
                  class="text-primary btnRounded q-ml-sm"
                  @click="setDefaultsForMultiSelects()"
                >
                  <q-tooltip>Unselect All Activities</q-tooltip>
                </q-btn>
                <!-- Button to Open Sorting Dialog -->
                <q-btn
                  color="primary"
                  icon="o_sort"
                  class="btnRounded q-ml-sm"
                  @click="showSortDialog = true"
                >
                  <q-badge v-if="selectedSortCount > 0" color="green" floating class="q-ml-xs">
                    {{ selectedSortCount }}
                  </q-badge>
                  <q-tooltip>Sort</q-tooltip>
                </q-btn>
              </div>
            </div>
          </div>
        </div>
      </q-card-section>
      <q-separator />
      <q-separator />
      <q-table
        ref="tableRef"
        v-model:pagination="pagination"
        :class="rows.length === 0 ? 'Custom-DataTable' : 'Custom-DataTable my-sticky-header-table'"
        :rows-per-page-options="[20, 50, 100, 200, 500]"
        :loading="loading"
        :rows="rows"
        :columns="columns.filter(col => col.hidden)"
        row-key="project.id"
        separator="cell"
        no-data-label="No data available"
        binary-state-sort
        @request="getProjectActivities"
      >
        <template #loading>
          <q-inner-loading showing color="primary">
            <q-spinner-ios size="40px" class="q-mt-xl" />
          </q-inner-loading>
        </template>
        <template #header="props">
          <q-tr :props="props" class="bg-primary text-white">
            <q-th
              v-for="col in props.cols"
              :key="col.name"
              :props="props"
            >
              {{ col.label }}
            </q-th>
          </q-tr>
        </template>
        <template #body="props">
          <q-tr
            :props="props"
          >
            <q-td style="width: 100%;" class="hoverable-cell">
              <div class="row items-center">
                <!-- Expand / Collapse Icon -->
                <q-icon
                  :name="isExpanded(props.row.project.id) ? '-' : '+'"
                  class="cursor-pointer custom-plus-minus-icon q-mr-sm"
                  @click.stop="toggleExpand(props.row.project.id)"
                >
                  <q-tooltip>{{ isExpanded(props.row.project.id) ? 'Collapse' : 'Expand' }}</q-tooltip>
                </q-icon>

                <!-- Project Name -->
                <span v-if="props.row.project?.name" @click="onProjectView(props.row.project.id)">
                  {{ props.row.project.name }}
                  <q-tooltip>View Project</q-tooltip>
                </span>
                <div class="row items-center q-gutter-sm q-ml-sm" style="flex-shrink: 0;">
                  <q-icon
                    name="o_task" size="xs"
                    class="cursor-pointer"
                    @click="setActiveRowIdInLocalStorage(props.row.project.id); $router.push({ path: `/all-project-planner`, state: {projectId: props.row.project.id } })"
                  >
                    <q-tooltip>Project Task Planner</q-tooltip>
                  </q-icon>
                  <q-icon
                    name="o_radio_button_checked" size="xs"
                    class="cursor-pointer"
                    @click="setActiveRowIdInLocalStorage(props.row.id); $router.push({ path: '/project-center', state: { projectId: props.row.project.id } })"
                  >
                    <q-tooltip>Project Center</q-tooltip>
                  </q-icon>
                  <q-icon
                    v-if="!isViewer || props.row.activities?.some(
                      activity => activity.isEditable === true && activity.project?.id === props.row.project?.id
                    )"
                    name="o_developer_board" size="xs"
                    class="cursor-pointer hidden"
                    @click="setActiveRowIdInLocalStorage(props.row.id); $router.push({ path: '/project-planning/workboard', state: {projectId: props.row.project.id } })"
                  >
                    <q-tooltip>Work Board</q-tooltip>
                  </q-icon>
                  <q-badge
                    v-if="getSelectedActivitiesCount(props.row.project.id) > 0"
                    color="primary"
                    class="rounded-full text-center flex items-center justify-center q-pa-none"
                    style="width: 20px; height: 20px;"
                  >
                    {{ getSelectedActivitiesCount(props.row.project.id) }}
                  </q-badge>
                </div>
              </div>
            </q-td>
          </q-tr>

          <!-- Expanded Row (all other columns) -->
          <q-tr v-if="isExpanded(props.row.project.id)" class="expanded-row">
            <q-td colspan="100%" style="padding: 0;">
              <div class="q-table__expanded-row bg-primary">
                <q-table
                  :pagination="projectActivityPagination[props.row.project.id]"
                  :rows="props.row.activities"
                  :rows-per-page-options="[20, 50, 100, 200, 500]"
                  :columns="columns.filter(col => !col.hidden)"
                  flat
                  bordered
                  separator="cell"
                  class="q-pa-sm"
                  @update:pagination="val => {
                    projectActivityPagination = {
                      ...projectActivityPagination,
                      [props.row.project.id]: { ...val }
                    }
                  }"
                >
                  <!-- @update:pagination="val => projectActivityPagination[props.row.project.id] = val" -->
                  <template #header="headerProps">
                    <q-tr :props="headerProps" class="bg-grey-4 text-black">
                      <q-th
                        auto-width
                        class="text-center"
                        :class="routeName === 'project-tast-activities'? 'hidden' : ''"
                      />
                      <q-th
                        v-for="col in headerProps.cols"
                        :key="col.name"
                      >
                        {{ col.label }}
                        <!-- Sort icon only -->
                        <q-icon
                          v-if="col.sortable"
                          :name=" projectActivityPagination[props.row.project.id]?.sortBy === col.name ? ( projectActivityPagination[props.row.project.id]?.descending ? 'o_arrow_downward' : 'o_arrow_upward' ) : 'o_unfold_more' "
                          size="16px"
                          class="cursor-pointer q-ml-sm"
                          @click.stop="sortActivityColumn(col, props.row.project.id)"
                        >
                          <q-tooltip>
                            {{
                              projectActivityPagination[props.row.project.id]?.sortBy === col.name
                                ? (
                                    projectActivityPagination[props.row.project.id]?.descending
                                      ? 'Sort Ascending'
                                      : 'Sort Descending'
                                  )
                                : 'Sort'
                            }}
                          </q-tooltip>
                        </q-icon>
                      </q-th>
                      <q-th auto-width class="text-center">Actions</q-th>
                    </q-tr>
                  </template>
                  <template #body="activityProps">
                    <q-tr
                      :props="activityProps"
                      :class="[
                        highlightedId == activityProps.row.id ? 'highlight' : '',
                        activityProps.row.hasCurrentWeek ? 'current-week' : '',
                        // (
                        //   activityProps.row.activityStatus?.dropDownValue?.toLowerCase() !== 'open' &&
                        //   activityProps.row.activityStatus?.dropDownValue?.toLowerCase() !== 'completed'
                        // ) ||
                        // activityProps.row.isDescription
                        // ? 'bg-light-red'
                        // : ''
                        activityProps.row.hasCurrentWeek
                          ? 'current-week'
                          : (
                              (
                                activityProps.row.activityStatus?.dropDownValue?.toLowerCase() !== 'open' &&
                                activityProps.row.activityStatus?.dropDownValue?.toLowerCase() !== 'completed'
                              ) ||
                              activityProps.row.isDescription
                            )
                            ? 'bg-light-red'
                            : ''
                      ]"
                    >
                      <!-- <q-tooltip v-if="activityProps.row.activityStatus?.dropDownValue?.toLowerCase() !== 'open' || activityProps.row.isDescription ">
                        Please add activity details and open the task activity to start filling the timesheet and daily plan for this activity.
                      </q-tooltip> -->
                      <!-- Active / Checkbox -->
                      <q-td
                        class="text-center"
                        style="width: 5%;"
                      >
                        <div
                          v-if="!isViewer || activityProps.row.isEditable"
                          :class="['dot-circle q-mr-xs hoverable-cell', activityProps.row.active ? 'dot-active' : 'dot-inactive']"
                          @click="() => { onSubmitProjectTaskActivityStatus(activityProps.row, refreshProjectTaskActivityList) }"
                        >
                          <q-tooltip v-if="!activityProps.row.active">Set Active?</q-tooltip>
                          <q-tooltip v-else>Set Inactive?</q-tooltip>
                        </div>
                        <q-checkbox
                          v-if="activityProps.row.assignedToId === user?.employeeId"
                          v-model="activityProps.row.checkboxStatus"
                          @update:model-value="onSelectCheckbox(
                            activityProps.row.id,
                            activityProps.row.active,
                            activityProps.row.activityStatus.dropDownValue,
                            $event,
                            activityProps.row.isEditable
                          )"
                        />
                      </q-td>
                      <!-- Project Module -->
                      <q-td
                        style="overflow-wrap: break-word; word-wrap: break-word; white-space: normal; width: 15%;"
                        class="hoverable-cell"
                      >
                        <span
                          v-if="activityProps.row.showModuleName"
                          @click.stop="() => {
                            onProjectModuleView(activityProps.row.projectModule.id);
                            setActiveRowIdInLocalStorage(activityProps.row.id);
                          }"
                        >
                          {{ activityProps.row.projectModule.name }}
                          <q-tooltip>View Project Module</q-tooltip>
                        </span>
                      </q-td>

                      <!-- Requirement -->
                      <q-td
                        style="overflow-wrap: break-word; word-wrap: break-word; white-space: normal; width: 10%;"
                        class="text-left hoverable-cell"
                      >
                        <span
                          v-if="activityProps.row.showRequirement && activityProps.row.task.requirement?.title"
                          @click="setActiveRowIdInLocalStorage(activityProps.row.id);
                          $router.push({ path: '/requirement-center', state: { requirementId: activityProps.row.task.requirement?.id } })"
                        >
                          {{ activityProps.row.task.requirement.title }}
                          <q-tooltip>Requirement Center</q-tooltip>
                        </span>
                      </q-td>

                      <q-td
                        style="overflow-wrap: break-word; word-wrap: break-word; white-space: normal; width: 5%;"
                        class="text-right hoverable-cell"
                      >
                        <span v-if="activityProps.row.showTaskNumber"
                          @click.stop="() => {
                            onProjectTaskView(
                              activityProps.row.task.id,
                              refreshProjectTaskActivityList
                            );
                            setActiveRowIdInLocalStorage(activityProps.row.id);
                          }"
                        >
                          {{ activityProps.row.task.projectTaskNumber }}
                          <q-tooltip>View Project Task</q-tooltip>
                        </span>
                      </q-td>

                      <!-- Task Name -->
                      <q-td style="width: 20%; white-space: normal;" class="hoverable-cell">
                        <div class="row no-wrap items-center justify-between">
                          <span style="flex: 1; word-break: break-word; white-space: normal;">
                            <!-- <span v-if="preProjectTaskName !== props.row.task.name" :set="preProjectTaskName = props.row.task.name" @click="onViewTask(props.row.task.id)"> -->
                            <span
                              v-if="activityProps.row.showTaskNameAndIcons"
                              @click.stop="() => {
                                onProjectTaskView(
                                  activityProps.row.task.id,
                                  refreshProjectTaskActivityList
                                );
                                setActiveRowIdInLocalStorage(activityProps.row.id);
                              }"
                            >
                              {{ activityProps.row.task.name }}</span>
                              <q-tooltip>View Project Task</q-tooltip>
                          </span>
                        </div>
                      </q-td>

                      <!-- Week Dates -->
                      <q-td style="overflow-wrap: break-word; word-wrap: break-word; white-space: normal; width: 5%;">
                        <div v-if="activityProps.row.weekDates?.length" class="col-9 flex justify-center TaskActivity">
                          <!-- <span
                            v-for="(d, idx) in activityProps.row.weekDates"
                            :key="idx"
                            class="hoverable-cell"
                            :class="{ 'current-week': d.isCurrentWeek }"
                            style="cursor: pointer;"
                            @click="openPlan(d, activityProps.row.id)"
                          >
                            {{ d.text }}
                            <q-tooltip>View Weekly Project Plan</q-tooltip>
                          </span> -->
                          <template
                            v-for="(d, index) in activityProps.row.weekDates"
                            :key="index"
                          >
                            <template v-if="isWeeklyPlanExpanded(activityProps.row.id) || index < 3">
                              <span
                                class="hoverable-cell"
                                :class="{ 'bg-blue-1 text-blue-9 text-weight-bold': d.isCurrentWeek }"
                                style="cursor: pointer;"
                                @click="openPlan(d, activityProps.row.id)"
                              >
                                {{ d.text }}
                                <q-tooltip>View Weekly Project Plan</q-tooltip>
                              </span>

                              <span v-if="index < activityProps.row.weekDates.length - 1">
                                ,
                              </span>
                            </template>
                          </template>

                          <span
                            v-if="activityProps.row.weekDates?.length > 3 && !isWeeklyPlanExpanded(activityProps.row.id)"
                             class="text-primary cursor-pointer text-h3 text-weight-bold"
                            @click="toggleWeeklyPlanExpansion(activityProps.row.id)"
                          >
                            ...
                            <q-tooltip>View More</q-tooltip>
                          </span>

                          <span
                            v-if="activityProps.row.weekDates?.length > 3 && isWeeklyPlanExpanded(activityProps.row.id)"
                            class="text-primary cursor-pointer text-h3 text-weight-bold"
                            @click="toggleWeeklyPlanExpansion(activityProps.row.id)"
                          >
                            -
                            <q-tooltip>View Less</q-tooltip>
                          </span>
                        </div>
                      </q-td>
                      <!-- Activity Type -->
                      <!-- <q-td style="width: 10%;">
                        {{ activityProps.row.name }}
                        <q-icon
                          v-if="activityProps.row.activityNameDescription"
                          name="o_info"
                          size="17px"
                          class="q-ml-xs"
                        >
                          <q-tooltip v-if="activityProps.row.activityNameDescription" class="text-wrap break-words" max-width="300px">
                            <div v-safe-html="activityProps.row.activityNameDescription" />
                          </q-tooltip>
                        </q-icon>
                      </q-td> -->
                      <q-td
                        class="common-q-td hidden"
                        :class="{ 'hoverable-cell' : true }"
                        @click="activeEdit = { rowId: activityProps.row.id, field: 'name' }"
                        style="width: 10%;"
                      >
                        <quickEditSingleSelect
                          field="name"
                          :row-id="activityProps.row.id"
                          :value="activityProps.row.id"
                          :editable="true"
                          :display-value="activityProps.row.name"
                          :options="projectTaskActivityNameForDropdownSingleSelect.list.value"
                          :active-edit="activeEdit"
                          :show-history="false"
                          @cancel="activeEdit = { rowId: null, field: null }"
                          @submit="({ rowId, value }) => onSubmitActivityType(activityProps.row, value, refreshProjectTaskActivityList)"
                        />
                      </q-td>

                      <!-- Assigned To -->
                      <q-td style="width: 5%;">
                        <!-- {{ activityProps.row.assignedTo.person.fullName || " " }} -->
                        <div
                          class="flex item-center justify-end"
                          :class="activityProps.row.assignedTo?.person?.firstName ? 'TaskActivity' : ''"
                        >
                         <div v-if="activityProps.row.assignedTo?.person?.fullName !== '' && activityProps.row.assignedTo?.person?.fullName !== ' '">
                          <span
                            class="Person"
                            :style="{ background: activityProps.row.assignedTo.person.bgColor, color: activityProps.row.assignedTo.person.color }"
                          >
                            {{ (activityProps.row.assignedTo?.person?.firstName?.[0] || '') + (activityProps.row.assignedTo?.person?.lastName?.[0] || '') }}
                          </span>
                          <q-tooltip v-if="activityProps.row.assignedTo?.person">
                            <div>
                              <q-icon name="o_person" color="white" size="xs" class="q-mr-xs" />
                              <span>
                                {{ activityProps.row.assignedTo?.person?.firstName }} {{ activityProps.row.assignedTo?.person?.lastName }}
                              </span>
                            </div>
                          </q-tooltip>
                        </div>
                        </div>
                      </q-td>

                      <!-- Activity Status -->
                      <q-td style="width: 5%;" class="hidden">
                        <q-select
                          v-if="!isViewer || (isViewer && activityProps.row.isEditable)"
                          v-model="activityProps.row.activityStatus.id"
                          outlined
                          stack-label
                          hide-bottom-space
                          :dense="true"
                          :options="statusOptions(activityProps.row)"
                          class="task-activity-status-list"
                          option-value="value"
                          option-label="text"
                          option-disable="disable"
                          emit-value
                          map-options
                          :bg-color="getStatusColor(activityProps.row.activityStatus.dropDownValue)"
                          :disable="isClose"
                          @update:model-value="onChangeActivityStatus(activityProps.row.id, activityProps.row.activityStatus.id)"
                        />

                      <span v-else>
                        {{ activityProps.row.activityStatus.dropDownValue }}
                      </span>
                      </q-td>

                      <!-- Estimate Hours -->
                      <!-- <q-td style="width: 5%;" class="text-right">
                        <span v-if="activityProps.row.showTaskNameAndIcons">
                          {{ activityProps.row.task.estimateTime }}
                        </span>
                      </q-td> -->

                      <!-- Actions -->
                      <q-td style="width: 5%;" class="text-center actions">
                        <q-icon
                          v-if="!isViewer || (isViewer && activityProps.row.isEditable)"
                          name="o_note_add"
                          size="xs"
                          :class="[
                            'cursor-pointer q-mr-sm'
                          ]"
                          @click="handleDescriptionClick(activityProps.row)"
                        >
                          <!-- <q-tooltip>{{ activityProps.row.isDescription ? 'Add Description' : 'Update Activity Description' }}</q-tooltip> -->
                           <q-tooltip>Add Description</q-tooltip>
                          <q-popup-edit
                            v-model="activityProps.row.description"
                            anchor="center middle"
                            self="center middle"
                            persistent
                            class="instruction-popup"
                            :buttons="false"
                          >
                            <template #default="scope">
                              <div class="popup-container q-pa-sm" @mouseenter="activeScope = scope">
                                <q-btn
                                  icon="o_close"
                                  flat
                                  round
                                  dense
                                  size="sm"
                                  class="absolute-top-right"
                                  @click="scope.cancel"
                                />
                                <div class="text-subtitle2 q-mb-xs">Activity Description<span class="required">*</span></div>
                                <div class="editor-wrapper relative-position">
                                  <q-editor
                                    v-model="activityProps.row.description"
                                    :dense="$q.screen.lt.md"
                                    :toolbar="toolbar"
                                    :fonts="fonts"
                                    class="fixed-editor"
                                  />
                                  <q-inner-loading
                                    v-if="activityProps.row.isLoadingDescription"
                                    showing
                                    class="absolute-full"
                                    color="primary"
                                    size="30px"
                                  />
                                </div>
                                <div class="q-mt-md flex justify-center">
                                  <q-btn
                                    label="Cancel"
                                    flat
                                    class="q-ml-sm"
                                    @click="scope.cancel"
                                  />
                                  <q-btn
                                    label="Save"
                                    text-color="blue"
                                    unelevated
                                    :loading="processing"
                                    :disable="processing"
                                    @click="async () => {
                                      const success = await handleDescriptionSave(
                                        activityProps.row,
                                        activityProps.row.description
                                      );
                                      if (success) {
                                        scope.cancel(); // Close ONLY if successful
                                      }
                                    }"
                                  />
                                </div>
                              </div>
                            </template>
                          </q-popup-edit>
                        </q-icon>
                        <a
                          v-if="!isViewer || (isViewer && (activityProps.row.isEditable || activityProps.row.isNotes))"
                          style="position: relative;"
                          class="q-icon notranslate cursor-pointer q-ml-sm q-mr-sm"
                          @click="onNoteAdd(activityProps.row.id, 'project Activities', activityProps.row.project.id, activityProps.row.project.name, activityProps.row.name, '', refreshProjectTaskActivityList)"
                        >
                          <q-tooltip anchor="bottom middle" self="top middle">
                            <!-- {{ activityProps.row.isDescription ? 'Please Add Description First' : 'Note' }} -->
                              Note
                          </q-tooltip>
                          <q-icon name="o_assignment" />
                          <q-badge
                            v-if="activityProps.row.activitiesCount > 0"
                            style="position: absolute; right: -16px; top: -15px;"
                            color="green"
                            text-color="white"
                            :label="activityProps.row.activitiesCount"
                          />
                        </a>
                        <q-btn
                          dense
                          flat
                          icon="o_more_vert"
                          color="primary"
                          @click.stop="setActiveRowIdInLocalStorage(activityProps.row.id)"
                        >
                          <q-tooltip>More Options</q-tooltip>
                          <q-menu auto-close>
                            <q-list style="min-width: 180px">
                              <q-item
                                v-ripple clickable
                                @click="() => {
                                  setActiveRowIdInLocalStorage(activityProps.row.id);
                                  onProjectTaskActivityView(activityProps.row.id);
                                }"
                              >
                                <q-item-section avatar><q-icon name="o_visibility" size="xs" /></q-item-section>
                                <q-item-section>View</q-item-section>
                              </q-item>
                              <q-item
                                v-if="!isViewer || (isViewer && activityProps.row.isEditable)"
                                v-ripple clickable
                                @click="() => {
                                  setActiveRowIdInLocalStorage(activityProps.row.id);
                                  onProjectTaskActivityEdit(
                                    activityProps.row.id,
                                    activityProps.row.project.id,
                                    activityProps.row.projectModule.id,
                                    activityProps.row.task.name,
                                    activityProps.row.project.name,
                                    activityProps.row.projectModule.name,
                                    true,
                                    refreshProjectTaskActivityList
                                  );
                                }"
                              >
                                <q-item-section avatar><q-icon name="o_edit" size="xs" /></q-item-section>
                                <q-item-section>Edit</q-item-section>
                              </q-item>
                              <q-item
                                clickable
                                @click.stop="onActivityMenuClick(activityProps.row.id)"
                              >
                                <q-item-section avatar>
                                  <q-icon name="o_flag" size="xs" />
                                </q-item-section>

                                <q-item-section>
                                  <q-item-label>Activity Status</q-item-label>
                                </q-item-section>

                                <q-menu
                                  anchor="top right"
                                  self="top left"
                                  @click.stop
                                >
                                  <q-list style="min-width: 200px">
                                    <q-item
                                      v-for="status in statusOptions(activityProps.row)"
                                      :key="status.value"
                                      clickable
                                      :disable="status.disable"
                                      v-close-popup
                                      @click.stop="() => {
                                        setActiveRowIdInLocalStorage(activityProps.row.id);
                                        onChangeActivityStatus(activityProps.row.id, status.value);
                                      }"
                                    >
                                      <q-item-section avatar>
                                        <q-icon
                                          v-if="activityProps.row.activityStatus?.id === status.value"
                                          name="o_task_alt"
                                          color="primary"
                                          size="xs"
                                        />
                                        <q-icon
                                          v-else
                                          name="o_radio_button_unchecked"
                                          color="secondary"
                                          size="xs"
                                        />
                                      </q-item-section>

                                      <q-item-section>
                                        {{ status.text }}
                                      </q-item-section>
                                    </q-item>
                                  </q-list>
                                </q-menu>
                              </q-item>
                              <q-item
                                v-if="!isViewer || (isViewer && activityProps.row.isEditable)"
                                v-ripple clickable
                                class="hidden"
                                @click="onStartProjectTaskActivityTimer(activityProps.row, startNewTask)"
                              >
                                <q-item-section avatar><q-icon name="o_timer" size="xs" /></q-item-section>
                                <q-item-section>Start Task Timer</q-item-section>
                              </q-item>
                              <q-item
                                v-if="!isViewer || (isViewer && activityProps.row.isEditable)"
                                v-ripple
                                clickable
                                @click="onSubmitProjectTaskActivityStatus(activityProps.row, refreshProjectTaskActivityList)"
                              >
                                <q-item-section avatar>
                                  <q-icon
                                    :name="activityProps.row.active ? 'o_block' : 'o_check_circle_outline'"
                                    :color="activityProps.row.active ? 'negative' : 'positive'" class="cursor-pointer"
                                    size="xs"
                                  />
                                </q-item-section>
                                <q-item-section>{{ activityProps.row.active ? 'Make Inactive' : 'Set Active' }}</q-item-section>
                              </q-item>
                            </q-list>
                          </q-menu>
                        </q-btn>
                      </q-td>
                      <q-dialog v-model="showPopup[activityProps.row.id]" class="customDialog" persistent full-height position="right" @hide="onDialogHide">
                        <q-card class="q-dialog-plugin PersonMain card-header with-tools headerBasic" style="width:1200px !important; max-width: 100vw !important;">
                          <q-card-section class="card-header with-tools bg-primary stickyHeader">
                            <div class="text-h2 text-white">Weekly Project Plan</div>
                            <q-btn v-close-popup icon="o_close" class="close" color="white" flat round dense />
                          </q-card-section>
                          <q-separator />
                          <q-card-section v-if="selectedDate">
                            <weeklyProjectPlan
                              :project-id="activityProps.row.project.id"
                              :project-task-id="activityProps.row.task.id"
                              :week-end-date="selectedDate"
                            />
                          </q-card-section>
                        </q-card>
                      </q-dialog>
                    </q-tr>
                  </template>
                  <template #bottom-row>
                    <q-tr class="bg-grey-2 text-black hidden">
                      <q-td colspan="7" class="text-right text-weight-bold">
                        Total Hours:
                      </q-td>

                      <q-td class="text-right text-weight-bold">
                        {{
                          paginatedTotalHours(
                            props.row.activities,
                            projectActivityPagination[props.row.project.id]
                          )
                        }}
                      </q-td>
                      <q-td />
                    </q-tr>
                  </template>
                </q-table>
              </div>
            </q-td>
          </q-tr>
        </template>
        <template #bottom-row>
          <q-tr class="bg-grey-3 text-black hidden">
            <q-td colspan="100%">
              <div class="row items-center">
                <div
                  class="col-xxl-10 col-lg-10 col-md-9 col-sm-10 col-xs-10
                 text-right text-weight-bold"
                >
                  Total Hours:
                </div>
                <div
                  class="col-xxl-1 col-lg-1 col-md-2 col-sm-1 col-xs-1
                 q-pr-lg text-right text-weight-bold"
                >
                  {{ outerTotalHours || 0 }}
                </div>
                <div class="col-xxl-1 col-lg-1 col-md-1 col-sm-1 col-xs-1 q-pl-lg" />
              </div>
            </q-td>
          </q-tr>
        </template>
      </q-table>
    </q-card>
  </q-page>
  <!-- Multi-Column Level Sorting -->
  <multiColumnSortingDialog
    v-model="showSortDialog"
    :columns="columns"
    :multi-sort="multiSort"
    :exclude-columns="['Week']"
    @add="addSortLevel"
    @remove="removeSortLevel"
    @apply="applyMultiSort"
  />
</template>

<script setup>
import { ref, onMounted, computed, watch, inject, onBeforeUnmount } from "vue";
import { useQuasar, useDialogPluginComponent } from "quasar";
import { useRoute } from "vue-router";
import { useAuthStore } from "stores/auth";
import { notifySuccess, notifyError, notifyWarning } from "assets/utils";

import useFilters from "composables/useFilters";

import projectActivitiesService from "modules/project-tasks-activities/projectTasksActivities.service";
import editDailyplanner from "modules/my-daily-planner/components/addEdit.vue";
import editTimesheet from "modules/timesheet/components/addEdit.vue";
import weeklyProjectPlan from "modules/project-center/components/_weeklyPlannerTab.vue";
import selectMultiTaskActivity from "modules/project-tasks-activities/components/_multiTaskActivityQuickActions.vue";

// SOP Change :- Shared Dropdowns
import projectTaskModule from "src/modules/project-tasks/utils/dropdowns.js";
import projectTasksActivities from "src/modules/project-tasks-activities/utils/dropdowns.js";
import projectModuleOfProjectModule from "src/modules/project-modules/utils/dropdowns.js";
import employeeModule from "src/modules/employee/utils/dropdowns.js";
import projectModule from "src/modules/project/utils/dropdowns.js";
import { getEditorConfig } from "src/composables/form-inputs/useEditorSettings.js";
import useSiteTableState from "composables/dataTable/useSiteTableState.js";
import useMultiSort from "composables/dataTable/useMultiSort.js";
import requirementModule from "src/modules/requirement/utils/dropdowns.js";

// Shared DataTable Views
import searchFilterBar from "src/components/dataTable/_searchFilterBar.vue";
import multiColumnSortingDialog from "src/components/dataTable/_multiColumnSortingDialog.vue";

// Shared Inputs
import multiSelectDropdown from "src/components/form-inputs/_multiSelectDropdown.vue";

// Shared DataTable Views
import quickEditSingleSelect from "src/components/dataTable/_quickEditSingleSelect.vue";

// Shared Project Dialogs
import {
  initProjectDialogs,
  onProjectView
} from "src/modules/project/utils/dialogs.js";

// Shared Project Module Dialogs
import {
  initProjectModuleDialogs,
  onProjectModuleView
} from "src/modules/project-modules/utils/dialogs.js";

// Shared Project Task Dialogs
import {
  initProjectTaskDialogs,
  onProjectTaskView
} from "src/modules/project-tasks/utils/dialogs.js";

// Shared Project Task Activity
import {
  initProjectTaskActivityDialogs,
  onProjectTaskActivityView,
  onProjectTaskActivityEdit
} from "src/modules/project-tasks-activities/utils/dialogs.js";

// Shared Notes Dialogs
import {
  initCommonDialogs,
  onNoteAdd
} from "src/modules/common/utils/dialogs.js";

// Shared Project Task Activity Actions
import {
  initProjectTaskActivityActions,
  onSubmitProjectTaskActivityDelete,
  onSubmitProjectTaskActivityStatus,
  onStartProjectTaskActivityTimer,
  onSubmitActivityType
} from "src/modules/project-tasks-activities/utils/actions.js";

// --------------------------------------------------------------------------------------------------------------------------------------------------
// Common variables
// --------------------------------------------------------------------------------------------------------------------------------------------------

const $q = useQuasar();
const { fonts, toolbar } = getEditorConfig($q);
const showFilter = ref(false);
const searchLoader = ref(false);
const route = useRoute();
const routeName = route.params.type;
const authStore = useAuthStore();
const user = authStore.user;
const startNewTask = inject("startNewTask");
const { toDate } = useFilters();
const showPopup = ref({});
const selectedDate = ref("");
const { onDialogHide } = useDialogPluginComponent();
const showMultiSelectOptions = ref(false);
const selectedField = ref(null);
const showSortDialog = ref(false);
const activeScope = ref(null);
const processing = ref(false);
const activeEdit = ref({ rowId: null, field: null });
const isViewer = user?.roles?.some(r => r?.toLowerCase() === "viewer") ?? false;

function openPlan (d, rowId) {
  selectedDate.value = d.text || "";
  showPopup.value[rowId] = true;
}

const siteId = computed(() => authStore.user?.siteId);

const defaultSearch = {
  searchText: "",
  projectTaskNumber: 0,
  projectIds: [],
  projectModuleIds: [],
  requirementIds: [],
  projectTaskIds: [],
  assignedToIds: user?.employeeId ? [user.employeeId] : [],
  activityNameIds: [],
  activityStatusIds: [],
  statusIds: [],
  activeStatus: "Active",
  sprintWeekEndDate: ""
};

const defaultPagination = {
  sortBy: "project.name",
  descending: false,
  rowsPerPage: 20,
  page: 1
};

const {
  search,
  pagination,
  activeRowId,
  sorts,
  saveDataTableState,
  getTableState
} = useSiteTableState({
  storageKey: "my-Task-And-Activities-Index",
  siteId,
  defaultSearch,
  defaultPagination,
  defaultSorts: {}
});

const tableState = getTableState();
const lsSorts = sorts.value || null;
const expandedRows = ref(
  Array.isArray(tableState?.expandedRows)
    ? [...tableState.expandedRows]
    : []
);

const projectActivityPagination = ref(
  typeof tableState?.rowPagination === "object" &&
  !Array.isArray(tableState?.rowPagination)
    ? { ...tableState.rowPagination }
    : {}
);

const highlightedId = computed(() => activeRowId.value);

function setActiveRowIdInLocalStorage(id) {
  activeRowId.value = id;
  saveDataTableState({
    activeRowId: id
  });
}
// ----------------------------------------------------------------------------------------------------------------
// DataTable:- Columns
// ----------------------------------------------------------------------------------------------------------------
const loading = ref(true);
const rows = ref([]);
const columns = ref([
  { name: "project.name", label: "Project Name", field: "project.name", align: "left", sortable: true, hidden: true },
  { name: "projectModule.name", label: "Project Module", field: "projectModule.name", align: "left", sortable: true },
  { name: "task.requirement.title", label: "Requirement", field: "task.requirement.title", align: "left", sortable: true },
  { name: "task.projectTaskNumber", label: "Task No", field: "task.projectTaskNumber", align: "right", sortable: true },
  { name: "task.name", label: "Task Name", field: "task.name", align: "left", sortable: true },
  { name: "weekDates", label: "Week", field: row => row.weekDates.join(", "), align: "center", sortable: false },
  // { name: "task.status.dropDownValue", label: "Task Status", field: "task.status.dropDownValue", align: "left", sortable: true, style: "display: none", headerStyle: "display: none" },
  // { name: "name", label: "Activity Type", field: "name", align: "left", sortable: true },
  { name: "assignedTo.person.firstname", label: "Owner", field: "assignedTo.person.firstname", align: "left", sortable: true }
  // { name: "activityStatus.dropDownValue", label: "Activity Status", field: "activityStatus.dropDownValue", align: "left", sortable: true }
  // { name: "task.estimateTime", label: "Task Est. Hrs", field: "task.estimateTime", align: "left", sortable: true }
  // { name: "estimateHours", label: "Est. Hrs", field: "estimateHours", align: "right", sortable: true }
]);

// ----------------------------------------------------------------------------------------------------------------
// DataTable:- Get All Project Tasks Activities
// ----------------------------------------------------------------------------------------------------------------

const getProjectActivities = (props) => {
  const { page, rowsPerPage, sortBy, descending } = props.pagination;
  loading.value = true;
  if (search.value.sprintWeekEndDate === "" || search.value.sprintWeekEndDate === null || search.value.sprintWeekEndDate === undefined) {
    search.value.sprintWeekEndDate = null;
  } else {
    search.value.sprintWeekEndDate = toDate(search.value.sprintWeekEndDate);
  }
  // sanitize task number
  const taskNumber = (search.value.projectTaskNumber || "").replace(/[^0-9]/g, "").replace(/^0+(?!$)/, "");
  search.value.projectTaskNumber = taskNumber || "0";

  const validSorts = multiSort.value.filter(s => s.column && s.direction);
  // convert multi-sort array into the key-value object in dictionary
  const sortsObj = Object.fromEntries(validSorts.map(s => [s.column, s.direction]));
  const payload = { page, pageSize: rowsPerPage, sortBy, sorts: sortsObj, descending, ...search.value };

  // const storedActivityIds = localStorage.getItem("selectedActivityIds");
  // ActivityIds.value = storedActivityIds ? storedActivityIds.split(",") : [];
  const storedActivityIds = getStoredActivityIds();
  ActivityIds.value = storedActivityIds;

  projectActivitiesService.getAllProjectActivitiesForExpandCollapse(payload).then((resp) => {
    rows.value = resp.data;
    rows.value = resp.data.map(project => {
      return {
        ...project,
        activities: project.activities.map((activity, idx, arr) => {
          const prevActivity = arr[idx - 1];
          const hasCurrentWeek = false;
          const currentUserManage =
              activity.project?.currentUserManage ?? false;
          const currentUserNotes =
              activity.project?.currentUserNotes ?? false;

          return {
            ...activity,
            description: activity.description || "",
            checkboxStatus: ActivityIds.value.includes(activity.id),
            isEditable: currentUserManage,
            isNotes: currentUserNotes,
            hasCurrentWeek: activity.task?.projectWeeklyPlanDatesLines?.some(m => isCurrentWeek(m.projectWeeklyPlanDates?.weekDate)) || false,
            weekDates: activity.task?.projectWeeklyPlanDatesLines
              ? activity.task.projectWeeklyPlanDatesLines.map(m => ({
                value: String(m.projectWeeklyPlanDates?.id),
                text: toDate(m.projectWeeklyPlanDates?.weekDate) || null,
                isCurrentWeek: isCurrentWeek(m.projectWeeklyPlanDates?.weekDate)
              }))
              : [],

            showModuleName:
              idx === 0 ||
              !prevActivity ||
              prevActivity.projectModule.id !== activity.projectModule.id,

            showRequirement:
              idx === 0 ||
              !prevActivity ||
              prevActivity.projectModule.id !== activity.projectModule.id ||
              prevActivity.task.requirement?.id !== activity.task.requirement?.id,

            showTaskNameAndIcons:
              idx === 0 ||
              !prevActivity ||
              prevActivity.projectModule.id !== activity.projectModule.id ||
              prevActivity.task.id !== activity.task.id,

           showTaskNumber:
              idx === 0 ||
              !prevActivity ||
              prevActivity.projectModule.id !== activity.projectModule.id ||
              prevActivity.task.projectTaskNumber !== activity.task.projectTaskNumber
          };
        })
      };
    });

    const selectedActivities = rows.value
      .flatMap(project => project.activities || [])
      .filter(activity => ActivityIds.value.includes(activity.id));

    selectedActivities.forEach(activity => {
      multiSelectTaskActivityStatusMap.value[activity.id] =
        activity.activityStatus?.dropDownValue;

      multiSelectTaskActivityActiveMap.value[activity.id] =
        activity.active;

      multiSelectTaskActivityEditableMap.value[activity.id] =
        activity.isEditable === true;
    });

    Object.assign(pagination.value, {
      page,
      rowsPerPage,
      sortBy,
      descending,
      rowsNumber: resp.total
    });

    saveDataTableState({
      search: search.value,

      pagination: {
        ...pagination.value,
        page,
        rowsPerPage,
        sortBy,
        descending,
        rowsNumber: resp.total
      },

      activeRowId: activeRowId.value,
      sorts: sortsObj
    });
  }).finally(() => {
    loading.value = false;
    searchLoader.value = false;
  });
};

const isCurrentWeek = (date) => {
  if (!date) return false;

  const weekDate = new Date(date);
  weekDate.setHours(0, 0, 0, 0);

  const today = new Date();
  today.setHours(0, 0, 0, 0);

  // Get next Sunday
  const currentSunday = new Date(today);
  const daysUntilSunday = 7 - today.getDay();

  currentSunday.setDate(today.getDate() + daysUntilSunday);

  // Current weekly plan ends on Saturday
  const currentSaturday = new Date(currentSunday);
  currentSaturday.setDate(currentSunday.getDate() + 6);
  currentSaturday.setHours(23, 59, 59, 999);

  return weekDate >= currentSunday && weekDate <= currentSaturday;
};

const sortActivityColumn = (col, projectId) => {
  if (!col.sortable) return;
  // Get pagination for this project
  const currentPagination =
    projectActivityPagination.value[projectId] || {
      page: 1,
      rowsPerPage: 20,
      sortBy: null,
      descending: false
    };
  if (currentPagination.sortBy === col.name) {
    // Same column -> toggle sorting direction
    currentPagination.descending = !currentPagination.descending;
  } else {
    // New column -> ascending
    currentPagination.sortBy = col.name;
    currentPagination.descending = false;
  }
  // Reset to first page when sorting changes
  currentPagination.page = 1;
  // Update pagination for this project
  projectActivityPagination.value = {
    ...projectActivityPagination.value,
    [projectId]: {
      ...currentPagination
    }
  };
  // Refresh activities
  refreshProjectTaskActivityList(projectId);
};

const expandedWeeklyPlanRows = ref([]);
const isWeeklyPlanExpanded = (id) =>
  expandedWeeklyPlanRows.value.includes(id);

const toggleWeeklyPlanExpansion = (id) => {
  if (isWeeklyPlanExpanded(id)) {
    expandedWeeklyPlanRows.value =
      expandedWeeklyPlanRows.value.filter(x => x !== id);
  } else {
    expandedWeeklyPlanRows.value.push(id);
  }
};
// ------------------------------------------------------------------------------------
// DataTable:- Initialization Of Dialogs, Actions (SOP Change)
// ------------------------------------------------------------------------------------

initProjectDialogs(activeRowId);
initProjectModuleDialogs(activeRowId);
initProjectTaskDialogs(activeRowId);
initProjectTaskActivityDialogs(activeRowId);
initCommonDialogs(activeRowId);

initProjectTaskActivityActions(activeRowId);

// ----------------------------------------------------------------------------------------------------------------
// Advance Filter:- Search and Clear
// ----------------------------------------------------------------------------------------------------------------

// Search records as per parameters
const onSearch = () => {
  refreshProjectTaskActivityList();
  // ActivityIds.value = [];
};

// Clear search
const onAdvanceClear = () => {
  search.value.projectTaskNumber = "";
  search.value.activeStatus = defaultSearch.activeStatus;
  search.value.projectIds = [];
  search.value.projectModuleIds = [];
  search.value.requirementIds = [];
  search.value.projectTaskIds = [];
  search.value.activityNameIds = [];
  search.value.activityStatusIds = [];
  search.value.statusIds = [];
  search.value.assignedToIds = user?.employeeId ? [user.employeeId] : [];
  search.value.sprintWeekEndDate = "";
  saveDataTableState({
    search: {
      ...defaultSearch
    },

    pagination: {
      ...defaultPagination
    },

    activeRowId: null,
    sorts: {}
  });
  onSearch();
};

const refreshProjectTaskActivityList = () => {
  getProjectActivities({ pagination: pagination.value });
};

// Only allow Sundays and today/future
const isSunday = (dateStr) => {
  const day = new Date(dateStr);
  const todayStart = new Date();
  todayStart.setHours(0, 0, 0, 0);

  return (
    day.getDay() === 0 // && day >= todayStart
  );
};

// ------------------------------------------------------------------------------------
// Advance Filter :- All Dropdowns (SOP Change)
// ------------------------------------------------------------------------------------
const { projectNameDropdown } = projectModule();
const {
  projectTaskActivityNameForDropdownSingleSelect,
  projectTaskActivityNameDropdown,
  projectTaskActivityStatusDropdown
} = projectTasksActivities();
const { projectModulesByProjectIdForDropdown } = projectModuleOfProjectModule();
const { activeEmployeesDropdown } = employeeModule();
const { projectTaskStatusForDropdown, projectTasksByProjectIdAndModuleIdForDropdown } = projectTaskModule();
const { requirementsByProjectModuleIdForDropdown } = requirementModule();

const convertProjectIdsAndModuleIds = (projectIds, moduleIds, requirementIds) => {
  const projectId = Array.isArray(projectIds) ? projectIds.join(",") : projectIds || null;
  const projectModuleId = Array.isArray(moduleIds) ? moduleIds.join(",") : moduleIds || null;
  const requirementId = Array.isArray(requirementIds) ? requirementIds.join(",") : requirementIds || null;
  return {
    projectId: projectId || null,
    projectModuleId: projectModuleId || null,
    requirementId: requirementId || null
  };
};

//  --------------------------------------------------------------------------------------------------------------------------------------------------
// Dropdowns
// --------------------------------------------------------------------------------------------------------------------------------------------------

// Active/Inactive statusList
const statusList = ref(["Active", "Inactive"]);

// // Get all activity status list
// const activityStatusList = ref([]);
// // const activityStatusListForFilter = ref([]);
// const activityStatusFilter = ref([]);
// function getAllActivityStatusListForDropDown (typeName) {
//   commonService.getDropDown(typeName).then((resp) => {
//     const responseData = resp
//       .map((item) => ({ text: item.dropdownValue, value: item.id }))
//       .sort((a, b) => a.text.localeCompare(b.text));
//     // activityStatusListForFilter.value = responseData;
//     activityStatusFilter.value = responseData;

//     // disable only "Close"
//     // activityStatusList.value = responseData
//     //   .map(item => ({
//     //     ...item,
//     //     disable: item.text.toLowerCase() === "close"
//     //   }));
//     activityStatusList.value = responseData
//       .filter(item => item.text.toLowerCase() !== "close"
//       );
//   });
// }

// Added colors for task status dropdown list
function getStatusColor (statusText) {
  if (statusText) {
    switch (statusText) {
    case "Open":
      return "purple-4";
    case "Close":
      return "grey-4";
    case "Completed":
      return "green-4";
    case "In Development":
      return "yellow-4";
    case "In QA":
      return "cyan-4";
    case "In UAT":
      return "deep-orange-4";
    case "New":
      return "blue-4";
    case "On Hold":
      return "brown-4";
    case "Test Site":
      return "blue-grey-4";
    case "UAT passed":
      return "green-9";
    default:
      return "#ffffff";
    }
  }
}

// Returns count of selected activities for a given project
const getSelectedActivitiesCount = (projectId) => {
  return ActivityIds.value.filter(id => {
    const allActivities = rows.value.flatMap(r => r.activities || []);
    const activity = allActivities.find(a => a.id === id);
    return activity?.projectId === projectId;
  }).length;
};

// const isExpanded = (projectId) => expandedRows.value.includes(projectId);
const expandedRowsMap = computed(() => {
  return new Set(expandedRows.value);
});

const toggleExpand = (projectId) => {
  const rows = [...expandedRows.value];

  const index = rows.indexOf(projectId);

  if (index > -1) {
    rows.splice(index, 1);
  } else {
    rows.push(projectId);
  }

  expandedRows.value = rows;

  // saveState({
  //   expandedRows: rows
  // });
};

const isExpanded = (projectId) => {
  return expandedRowsMap.value.has(projectId);
};

// // const startTaskActivityTimer = (activity) => {
// //   const timer = ref({
// //     taskId: activity.task.id,
// //     taskName: activity.task.name,
// //     activityId: activity.id,
// //     activityName: activity.name
// //   });

// //   // Start timer
// //   startNewTask(timer.value);
// // };

const handleDocumentClick = (event) => {
  // Do not clear highlight when interacting with an action menu or popup
  const isPopupClick = event.target.closest(
    ".q-menu, .q-dialog, .q-popup-edit, .q-popup-proxy"
  );

  if (isPopupClick) return;

  const highlightElement = document.querySelector(".highlight");

  if (highlightElement && !highlightElement.contains(event.target)) {
    activeRowId.value = null;

    saveDataTableState({
      activeRowId: null
    });
  }
};

const handleDescriptionClick = async (row) => {
  // Cancel only if switching rows
  if (activeScope.value && activeRowId.value !== row.id) {
    activeScope.value.cancel();
  }
  activeRowId.value = row.id;
  row.isLoadingDescription = true;
  // Fetch the description
  try {
    const resp = await projectActivitiesService.getProjectActivityDescriptionById(row.id);
    row.description = resp?.description || "";
  } catch (error) {
    console.error("Failed to fetch activity description");
    row.description = "";
  } finally {
    row.isLoadingDescription = false;
  }
};

// add description action
async function handleDescriptionSave (row, description) {
  row.description = description;
  return await onSaveDescription(row.id, description);
}

const onSaveDescription = async (id, description) => {
  if (!stripHtml(description) && !hasImage(description)) {
    notifyError({ message: "Description is required." });
    return false;
  }
  const payload = { description };
  processing.value = true;
  try {
    await projectActivitiesService.updateDescription(id, payload);
    notifySuccess({ message: "Description is saved successfully." });
    refreshProjectTaskActivityList();
    return true;
  } catch (err) {
    notifyError({ message: "Failed to save description." });
  } finally {
    setTimeout(() => (processing.value = false), 1000);
  }
};

function onActivityMenuClick(id) {
  activeRowId.value = id;
  saveDataTableState({ activeRowId: id });
}
// onChangeActivityStatus
// function onChangeActivityStatus (id, activityStatusId) {
//   highlightedId.value = id;
//   const payload = {
//     activityIds: [id],
//     activityStatusId
//   };
//   setTimeout(function () {
//     projectActivitiesService.updateTaskActivityStatus(payload).then(resp => {
//       notifySuccess({ message: "Activity status is saved successfully." });
//       getProjectActivities({ pagination: pagination.value });
//     });
//   });
// }
function onChangeActivityStatus(id, activityStatusId) {
  activeRowId.value = id;

  const payload = {
    activityIds: [id],
    activityStatusId
  };

  projectActivitiesService.updateTaskActivityStatus(payload)
    .then(() => {
      notifySuccess({
        message: "Activity status is saved successfully."
      });

      getProjectActivities({ pagination: pagination.value });
    })
    .catch(() => {
      notifyError({
        message: "Failed to save activity status."
      });
    });
}
// const ActivityIds = ref([]);
// const multiSelectTaskActivityStatusMap = ref({});
// const multiSelectTaskActivityActiveMap = ref({});
// const multiSelectTaskActivityEditableMap = ref({});
// const getStoredActivityIds = () => {
//   try {
//     return JSON.parse(localStorage.getItem("selectedActivityIds") || "[]");
//   } catch {
//     return [];
//   }
// };
const getStoredActivityIds = () => {
  try {
    const stored = JSON.parse(
      localStorage.getItem("selectedActivityIds") || "[]"
    );

    return Array.isArray(stored) ? stored : [];
  } catch {
    return [];
  }
};

const ActivityIds = ref(getStoredActivityIds());
const multiSelectTaskActivityStatusMap = ref({});
const multiSelectTaskActivityActiveMap = ref({});
const multiSelectTaskActivityEditableMap = ref({});

const hasNonEditableSelectedActivity = computed(() => {
  // Apply isEditable restriction only to Viewers
  if (!isViewer) return false;

  return ActivityIds.value.some(
    id => multiSelectTaskActivityEditableMap.value[id] !== true
  );
});

// const onSelectCheckbox = (itemId, isActive, activityStatus, flag, isEditable) => {
//   if (flag === true) {
//     // Add the itemId to the ProjectIds array if it's not already present
//     if (!ActivityIds.value.includes(itemId)) {
//       ActivityIds.value.push(itemId);
//       multiSelectTaskActivityStatusMap.value[itemId] = activityStatus;
//       multiSelectTaskActivityActiveMap.value[itemId] = isActive;
//       multiSelectTaskActivityEditableMap.value[itemId] = isEditable === true;
//     }
//   } else {
//     // Find the index of the itemId in the ProjectIds array and remove it
//     const index = ActivityIds.value.indexOf(itemId);
//     if (index !== -1) {
//       ActivityIds.value.splice(index, 1); // Remove the item at the found index
//     }
//     delete multiSelectTaskActivityStatusMap.value[itemId];
//     delete multiSelectTaskActivityActiveMap.value[itemId];
//     delete multiSelectTaskActivityEditableMap.value[itemId];
//   }
//   // localStorage.setItem("selectedActivityIds", ActivityIds.value);
//   localStorage.setItem(
//     "selectedActivityIds",
//     JSON.stringify(ActivityIds.value)
//   );
// };
const onSelectCheckbox = (
  itemId,
  isActive,
  activityStatus,
  flag,
  isEditable
) => {
  if (flag === true) {
    if (!ActivityIds.value.includes(itemId)) {
      ActivityIds.value.push(itemId);

      multiSelectTaskActivityStatusMap.value[itemId] =
        activityStatus;

      multiSelectTaskActivityActiveMap.value[itemId] =
        isActive;

      multiSelectTaskActivityEditableMap.value[itemId] =
        isEditable === true;
    }
  } else {
    const index = ActivityIds.value.indexOf(itemId);

    if (index !== -1) {
      ActivityIds.value.splice(index, 1);
    }

    delete multiSelectTaskActivityStatusMap.value[itemId];
    delete multiSelectTaskActivityActiveMap.value[itemId];
    delete multiSelectTaskActivityEditableMap.value[itemId];
  }

  localStorage.setItem(
    "selectedActivityIds",
    JSON.stringify(ActivityIds.value)
  );
};

const onSendDailyPlan = () => {
  activeRowId.value = ActivityIds.value;
  const selectedActivities = rows.value.flatMap(project => project.activities).filter(activity => ActivityIds.value.includes(activity.id));
  if (!selectedActivities.length) return;

  const hasDisallowedStatus = selectedActivities.some(activity =>
    // activity.activityStatus.dropDownValue.toLowerCase() !== "open" || activity.isDescription
    activity.activityStatus.dropDownValue.toLowerCase() !== "open"
  );

  if (hasDisallowedStatus) {
    notifyWarning({ message: "Please open the task activity before filling the daily plan." });
    return;
  }

  $q.dialog({
    component: editDailyplanner,
    componentProps: { activityIds: ActivityIds.value, isMyTaskActivity: true }
  }).onOk(() => {
    // Clear ActivityIds after the dialog closes successfully
    ActivityIds.value = [];
    localStorage.removeItem("selectedActivityIds");
    getProjectActivities({ pagination: pagination.value });
  }).onCancel(() => {
  }).onDismiss(() => {
    activeRowId.value = null;
  });
};

const onSendTimesheet = () => {
  activeRowId.value = ActivityIds.value;
  const selectedActivities = rows.value.flatMap(project => project.activities).filter(activity => ActivityIds.value.includes(activity.id));
  if (!selectedActivities.length) return;

  const hasDisallowedStatus = selectedActivities.some(activity =>
    // activity.activityStatus.dropDownValue.toLowerCase() !== "open" || activity.isDescription
    activity.activityStatus.dropDownValue.toLowerCase() !== "open"
  );

  if (hasDisallowedStatus) {
    notifyWarning({ message: "Please open the task activity before filling the timesheet." });
    return;
  }
  $q.dialog({
    component: editTimesheet,
    componentProps: { activityIds: ActivityIds.value, isMyTaskActivity: true }
  }).onOk(() => {
    // Clear ActivityIds after the dialog closes successfully
    ActivityIds.value = [];
    localStorage.removeItem("selectedActivityIds");
    getProjectActivities({ pagination: pagination.value });
  }).onCancel(() => {
  }).onDismiss(() => {
    activeRowId.value = null;
  });
};

const selectedFieldOptions = [
  { label: "Change Status", value: "Status", icon: "o_flag" },
  { label: "Active/Inactive", value: "Active/Inactive Status", icon: "o_toggle_on" }
];

const onSelectMultiOptions = () => {
  if (isViewer && hasNonEditableSelectedActivity.value) {
    notifyWarning({
      message: "Some selected activities do not have edit permission."
    });

    selectedField.value = null;
    showMultiSelectOptions.value = false;
    return;
  }

  activeRowId.value = ActivityIds.value;

  const selectedActivities = rows.value
    .flatMap(project => project.activities)
    .filter(activity => ActivityIds.value.includes(activity.id));

  if (!selectedActivities.length) return;

  const missingDescriptionOrNotOpenCount = selectedActivities.filter(
    activity =>
      // activity.isDescription ||
    activity.activityStatus?.dropDownValue?.toLowerCase() !== "open"
  ).length;
  if (selectedField.value === "Status" && missingDescriptionOrNotOpenCount > 0) {
    notifyWarning({
      message: `${missingDescriptionOrNotOpenCount} ${
        missingDescriptionOrNotOpenCount > 1 ? "activities" : "activity"
      // } missing description or not in Open status. Please add description and update status to Open.`
      } not in Open status. Please update status to Open.`
    });
    selectedField.value = null;
    return;
  }

  // Open the multi-select dialog
  $q.dialog({
    component: selectMultiTaskActivity,
    componentProps: { activityIds: ActivityIds.value, selectedField: selectedField.value }
  }).onOk(() => {
    setDefaultsForMultiSelects();
    getProjectActivities({ pagination: pagination.value });
  }).onCancel(() => {
    selectedField.value = null;
  }).onDismiss(() => {
    activeRowId.value = null;
  });
};

function setDefaultsForMultiSelects () {
  ActivityIds.value = [];
  multiSelectTaskActivityStatusMap.value = {};
  multiSelectTaskActivityActiveMap.value = {};
  multiSelectTaskActivityEditableMap.value = {};
  selectedField.value = null;
  showMultiSelectOptions.value = false;

  localStorage.removeItem("selectedActivityIds");

 rows.value.forEach(row => {
  row.activities?.forEach(activity => {
    activity.checkboxStatus = false;
  });
});
}
// function paginatedTotalHours(activities, pagination) {
//   if (!activities?.length || !pagination) return "00:00";

//   const { page, rowsPerPage } = pagination;

//   const start = (page - 1) * rowsPerPage;
//   const end = rowsPerPage === 0
//     ? activities.length
//     : start + rowsPerPage;

//   const pageRows = activities.slice(start, end);

//   let totalMinutes = 0;

//   pageRows.forEach(row => {
//     if (row.task.estimateTime) {
//       const value = row.task.estimateTime.toString().trim();

//       if (/^\d{1,2}:\d{2}$/.test(value)) {
//         const [hours, minutes] = value.split(":");

//         totalMinutes +=
//           parseInt(hours, 10) * 60 +
//           parseInt(minutes, 10);
//       }
//     }
//   });
//   const hours = Math.floor(totalMinutes / 60);
//   const minutes = totalMinutes % 60;

//   return `${hours.toString().padStart(2, "0")}:${minutes
//     .toString()
//     .padStart(2, "0")}`;
// }
function paginatedTotalHours(activities, pagination) {
  if (!activities?.length || !pagination) {
    return "00:00";
  }

  const page = Number(pagination.page) || 1;
  const rowsPerPage = Number(pagination.rowsPerPage);

  const start = (page - 1) * rowsPerPage;

  const pageRows =
    rowsPerPage === 0
      ? activities
      : activities.slice(start, start + rowsPerPage);

  // Get unique tasks from current page
  const uniqueTasks = new Map();

  pageRows.forEach(activity => {
    const task = activity?.task;

    if (!task) return;

    // Use task.id as the unique task identifier
    if (!uniqueTasks.has(task.id)) {
      uniqueTasks.set(task.id, task);
    }
  });

  let totalMinutes = 0;

  uniqueTasks.forEach(task => {
    const estimateTime = String(task.estimateTime ?? "").trim();

    if (!estimateTime) return;

    // HH:mm
    if (/^\d{1,3}:\d{2}$/.test(estimateTime)) {
      const [hours, minutes] = estimateTime.split(":").map(Number);

      totalMinutes += (hours * 60) + minutes;
    }
  });

  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  return `${String(hours).padStart(2, "0")}:${String(minutes).padStart(2, "0")}`;
}

// const outerTotalHours = computed(() => {
//   let totalMinutes = 0;

//   rows.value.forEach(project => {
//     project.activities?.forEach(act => {
//       if (act.task.estimateTime) {
//         const value = act.task.estimateTime.toString().trim();

//         if (/^\d{1,2}:\d{2}$/.test(value)) {
//           const [hours, minutes] = value.split(":");

//           totalMinutes +=
//             parseInt(hours, 10) * 60 +
//             parseInt(minutes, 10);
//         }
//       }
//     });
//   });

//   const hours = Math.floor(totalMinutes / 60);
//   const minutes = totalMinutes % 60;

//   return `${hours.toString().padStart(2, "0")}:${minutes
//     .toString()
//     .padStart(2, "0")}`;
// });
const outerTotalHours = computed(() => {
  let totalMinutes = 0;
  const uniqueTasks = new Map();

  rows.value.forEach(project => {
    project.activities?.forEach(activity => {
      const task = activity?.task;

      if (!task) return;

      // Count each task only once
      if (!uniqueTasks.has(task.id)) {
        uniqueTasks.set(task.id, task);
      }
    });
  });

  uniqueTasks.forEach(task => {
    const value = String(task.estimateTime ?? "").trim();

    if (!/^\d{1,3}:\d{2}$/.test(value)) {
      return;
    }

    const [hours, minutes] = value.split(":").map(Number);

    totalMinutes += (hours * 60) + minutes;
  });

  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;

  return `${String(hours).padStart(2, "0")}:${String(minutes).padStart(2, "0")}`;
});

const stripHtml = (html) => {
  if (!html) return "";
  return html.replace(/<[^>]*>/g, "").replace(/&nbsp;/g, " ").trim();
};

const hasImage = (html) => {
  if (!html) return false;
  return /<img\s+[^>]*src=/i.test(html);
};

// updateTaskStatus
// function onSubmit (id, taskId, statusId) {
//   setTimeout(function () {
//     projectTaskService.updateTaskStatus(id, taskId, statusId).then(resp => {
//       notifySuccess({ message: "Task status is saved successfully." });
//       getProjectActivities({ pagination: pagination.value });
//     });
//   });
// }

// ----------------------------
// Applied Filter Labels.
// ----------------------------

const mapFilterToLabel = (ids, list, label) => {
  if (!Array.isArray(ids) || !ids.length) return {};

  const text = ids
    .map(id => {
      const match = list.value.find(item => item.value === id);
      return match ? match.text : id;
    })
    .join(", ");

  return { [label]: text };
};

const mapSingleFilterToLabel = (id, list, label) => {
  if (id == null || id === "") return {};
  const match = list.value.find(item => item.value === id);
  const text = match ? match.text : id;
  return { [label]: text };
};

const appliedFilters = computed(() => ({
  // ...mapSingleFilterToLabel(search.value.activeStatus, projectTaskActivityActiveInActiveDropdown.list, "Active/Inactive"),
  ...(search.value.projectTaskNumber > 0 ? { "Task Number": search.value.projectTaskNumber } : {}),
  ...mapSingleFilterToLabel(search.value.activeStatus, statusList, "Active/Inactive"),
  ...mapFilterToLabel(search.value.projectIds, projectNameDropdown.list, "Project Name"),
  ...mapFilterToLabel(search.value.projectModuleIds, projectModulesByProjectIdForDropdown.list, "Project Module"),
  ...mapFilterToLabel(search.value.requirementIds, requirementsByProjectModuleIdForDropdown.list, "Requirement"),
  ...mapFilterToLabel(search.value.projectTaskIds, projectTasksByProjectIdAndModuleIdForDropdown.list, "Task Name"),
  ...mapFilterToLabel(search.value.assignedToIds, activeEmployeesDropdown.list, "Owner"),
  ...mapFilterToLabel(search.value.activityNameIds, projectTaskActivityNameDropdown.list, "Activity Type"),
  ...mapFilterToLabel(search.value.activityStatusIds, projectTaskActivityStatusDropdown.list, "Activity Status"),
  ...mapFilterToLabel(search.value.statusIds, projectTaskStatusForDropdown.list, "Task Status"),
  ...(search.value.sprintWeekEndDate ? { "Sprint Week End Date": search.value.sprintWeekEndDate } : {})
}));

function onClearFilters (key) {
  if (key === "Task Number") {
    search.value.projectTaskNumber = "";
  } else if (key === "Active/Inactive") {
    search.value.activeStatus = null;
  } else if (key === "Project Name") {
    search.value.projectIds = [];
  } else if (key === "Project Module") {
    search.value.projectModuleIds = [];
  } else if (key === "Requirement") {
    search.value.requirementIds = [];
  } else if (key === "Task Name") {
    search.value.projectTaskIds = [];
  } else if (key === "Owner") {
    search.value.assignedToIds = [];
  } else if (key === "Activity Type") {
    search.value.activityNameIds = [];
  } else if (key === "Activity Status") {
    search.value.activityStatusIds = [];
  } else if (key === "Task Status") {
    search.value.statusIds = [];
  } else if (key === "Sprint Week End Date") {
    search.value.sprintWeekEndDate = "";
  }
  delete appliedFilters.value[key];
  getProjectActivities({ pagination: pagination.value });
}

function getFilterCount (key) {
  switch (key) {
  case "Project Name": return search.value.projectIds?.length || 0;
  case "Project Module": return search.value.projectModuleIds?.length || 0;
  case "Requirement": return search.value.requirementIds?.length || 0;
  case "Task Name": return search.value.projectTaskIds?.length || 0;
  case "Owner": return search.value.assignedToIds?.length || 0;
  case "Activity Type": return search.value.activityNameIds?.length || 0;
  case "Activity Status": return search.value.activityStatusIds?.length || 0;
  case "Task Status": return search.value.statusIds?.length || 0;
  default: return null; // For single-value filters like Year, Status
  }
}

// if the status is Close then disable dropdown
const isClose = computed(() => {
  return (projectTaskStatusForDropdown.list.value.find(item => item.value === rows.value.statusId)?.text === "Close") || false;
});

const statusOptions = (row) => {
  return projectTaskActivityStatusDropdown.list.value.map(option => {
    if (option.text === "Open") {
      return { ...option, disable: false };
    }
    if (option.text === "New" && row.activityStatus.dropDownValue === "Open") {
      return { ...option, disable: true };
    }
    return { ...option, disable: false };
  });
};

// --------------------------------------------------------------------------------------------------------------------------------------------------
// Sort Filter:- Search and Clear
// --------------------------------------------------------------------------------------------------------------------------------------------------

const {
  multiSort,
  addSortLevel,
  removeSortLevel,
  applyMultiSort,
  selectedSortCount
} = useMultiSort({
  lsSorts,
  saveDataTableState,
  onApplySort: () => {
    refreshProjectTaskActivityList();
  }
});

// ----------------------------
// Save static search into localstorage.
// ----------------------------

watch(() => search.value.searchText, () => {
  searchLoader.value = true;
  refreshProjectTaskActivityList();
});

// watch(() => search.value.projectIds, async (newValue, oldValue) => {
//   if (search.value?.projectIds?.length === 0 || newValue === oldValue) return;

//   search.value.projectModuleIds = [];
//   await projectModulesByProjectIdForDropdown.load(false, false, search.value.projectIds);
// }, { immediate: true });

watch(
  () => search.value.projectIds,
  async (newValue, oldValue) => {
    if (oldValue !== undefined) {
      search.value.projectModuleIds = [];
      search.value.requirementIds = [];
      search.value.projectTaskIds = [];
    }

    if (!newValue?.length) {
      projectModulesByProjectIdForDropdown.list.value = [];
      return;
    }

    await projectModulesByProjectIdForDropdown.load(
      false,
      false,
      newValue
    );
  }
);

watch(
  () => search.value.projectModuleIds,
  async (newValue, oldValue) => {
    if (oldValue !== undefined) {
      search.value.requirementIds = [];
      search.value.projectTaskIds = [];
    }

    if (!newValue?.length) {
      requirementsByProjectModuleIdForDropdown.list.value = [];
      projectTasksByProjectIdAndModuleIdForDropdown.list.value = [];
      return;
    }

    await requirementsByProjectModuleIdForDropdown.load(newValue);
  }
);

// watch(() => search.value.projectModuleIds, async (newValue, oldValue) => {
//   search.value.projectTaskIds = [];

//   if(!search.value.requirementIds) {
//     search.value.projectTaskIds = [];
//   }

//   if (!newValue || newValue.length === 0) {
//     projectTasksByProjectIdAndModuleIdForDropdown.list.value = [];
//     return;
//   }

//   const { projectId, projectModuleId } = convertProjectIdsAndModuleIds(search.value.projectIds, newValue);
//   await projectTasksByProjectIdAndModuleIdForDropdown.load(false, projectId, projectModuleId);
// }, { immediate: true });

// watch(() => search.value.requirementIds, async (newValue, oldValue) => {
//   search.value.projectTaskIds = [];
// }, { immediate: true });
watch(
  () => search.value.requirementIds,
  async (newValue, oldValue) => {
    if (oldValue !== undefined) {
      search.value.projectTaskIds = [];
    }

    if (!newValue?.length) {
      projectTasksByProjectIdAndModuleIdForDropdown.list.value = [];
      return;
    }

    const {
      projectId,
      projectModuleId,
      requirementId
    } = convertProjectIdsAndModuleIds(
      search.value.projectIds,
      search.value.projectModuleIds,
      newValue
    );

    await projectTasksByProjectIdAndModuleIdForDropdown.load(
      search.value.isTemplate,
      projectId,
      projectModuleId,
      requirementId
    );
  }
);

watch(selectedField, (newVal) => {
  if (newVal) {
    showMultiSelectOptions.value = false;
    onSelectMultiOptions(); // This opens the dialog for the selected action
  }
});

watch(ActivityIds, () => {
  if (ActivityIds.value.length === 0) {
    showMultiSelectOptions.value = false;
  }
}, { deep: true });

watch(
  projectActivityPagination,
  (val) => {
    saveDataTableState({
      rowPagination: JSON.parse(JSON.stringify(val))
    });
  },
  { deep: true }
);

onBeforeUnmount(() => {
  document.removeEventListener("click", handleDocumentClick);
});

// ----------------------------------------------------------------------------------------------------------------
// Expanded Rows Save
// ----------------------------------------------------------------------------------------------------------------
watch(
  expandedRows,
  (val) => {
    saveDataTableState({
      expandedRows: [...val]
    });
  },
  { deep: true }
);
// ----------------------------------------------------------------------------------------------------------------
// Expanded Rows Load
// ----------------------------------------------------------------------------------------------------------------

onMounted(async () => {
  try {
    // Load independent dropdowns
    await Promise.all([
      projectNameDropdown.load(),
      activeEmployeesDropdown.load(user.siteId),
      projectTaskActivityNameDropdown.load("Project Activities"),
      projectTaskStatusForDropdown.load("Task Status"),
      projectTaskActivityNameForDropdownSingleSelect.load("Project Activities"),
      projectTaskActivityStatusDropdown.load("Activity Status")
    ]);

    // Restore default owner if none is selected
    if (!search.value.assignedToIds?.length) {
      search.value.assignedToIds = [user.employeeId];
    }

    // Load Project Modules for saved Projects
    if (search.value.projectIds?.length) {
      await projectModulesByProjectIdForDropdown.load(
        false,
        false,
        search.value.projectIds
      );
    }

    // Load Requirements for saved Project Modules
    if (search.value.projectModuleIds?.length) {
      await requirementsByProjectModuleIdForDropdown.load(
        search.value.projectModuleIds
      );
    }

    // Load Tasks for saved Requirements
    if (search.value.requirementIds?.length) {
      const {
        projectId,
        projectModuleId,
        requirementId
      } = convertProjectIdsAndModuleIds(
        search.value.projectIds,
        search.value.projectModuleIds,
        search.value.requirementIds
      );

      await projectTasksByProjectIdAndModuleIdForDropdown.load(
        search.value.isTemplate,
        projectId,
        projectModuleId,
        requirementId
      );
    }

    // Set default activity statuses
    const activityStatus =
      projectTaskActivityStatusDropdown.getValuesByLabels([
        "New",
        "Open",
        "On Hold"
      ]);

    if (activityStatus.length && !search.value.activityStatusIds?.length) {
      search.value.activityStatusIds = activityStatus;
    }

    document.addEventListener("click", handleDocumentClick);

    // Fetch table only after saved filter dependencies are loaded
    await refreshProjectTaskActivityList();

  } catch (error) {
    console.error("Error initializing task activity page:", error);
  }
});

</script>
<style>
.bg-light-red {
  background-color: #FDECEA !important; /* Bootstrap-like light red */
}
.edges-bordered-table {
  border: 1px solid #ccc;
}
.my-sticky-header-table thead tr {
  z-index: 5;
}

.q-table__expanded-row .q-table thead tr {
  z-index: 1;
}
.current-week{
  background-color: #e0f7fa !important;
}
.highlight-current-week {
  background-color: #e3f2fd;
  color: #1565c0;
  font-weight: 600;
  padding: 2px 5px;
  border-radius: 4px;
}
</style>
