
<template>
  <q-dialog
    ref="dialogRef"
    class="customDialog DialogContainer"
    persistent
    full-height
    position="right"
    @hide="onDialogHide"
  >
    <q-card
      class="q-dialog-plugin PersonMain card-header with-tools headerBasic"
      style="width:1200px !important; max-width:100vw !important;"
    >
      <q-card-section class="card-header with-tools bg-primary stickyHeader">
        <div class="text-h2 text-white">{{ copyOrMove }} Task</div>

        <q-btn
          v-close-popup
          icon="o_close"
          class="close"
          color="white"
          flat
          round
          dense
        />
      </q-card-section>

      <q-separator />

      <q-form greedy @submit.prevent.stop="onSubmit">
        <div class="q-pa-md cardTable">
          <div class="q-gutter-y-md">
            <fieldset>
              <!-- Target Module -->
              <div class="row q-col-gutter-x-md q-mb-md">
                <formSingleSelectDropdown
                  v-model="model.projectModuleId"
                  label="Destination Project Module"
                  :options="availableProjectModules"
                  :filter="projectModulesByProjectIdForDropdownSingleSelect.filter"
                  :error="v$.projectModuleId.$error"
                  :error-message="v$.projectModuleId.$errors[0]?.$message"
                  :onBlur="() => v$.projectModuleId.$touch()"
                />
              </div>
              <!-- Move Information -->
              <q-banner
                v-if="isMoveMode"
                class="bg-orange-1 text-orange-10 rounded-borders q-mb-md"
                dense
              >
                <template #avatar>
                  <q-icon name="o_info" color="orange-9" size="sm" />
                </template>

                <strong>Move:</strong>
                The task will be moved to the destination module. All existing activities and associated timesheet entries will also be transferred to the new task.
              </q-banner>

              <!-- Copy Information -->
              <q-banner
                v-else
                class="bg-blue-1 text-blue-10 rounded-borders q-mb-md"
                dense
              >
                <template #avatar>
                  <q-icon name="o_info" color="blue-9" size="sm" />
                </template>

                <strong>Copy:</strong>
                A new task will be created in the destination module.
                Existing activities will be copied only if you select the
                Copy Activities option. Existing timesheet entries will not be copied.
              </q-banner>
              <!-- Include Activities - Copy Only -->
              <div v-if="!isMoveMode" class="q-mb-md">
                <q-checkbox
                  v-model="model.includeActivities"
                  label="Copy activities along with the task"
                  color="primary"
                />
              </div>

              <!-- Task Information -->
              <label class="label q-mb-xs text-black">
                Task
                <span class="required">*</span>
              </label>

              <q-table
                ref="tableRef"
                v-model:pagination="pagination"
                flat
                bordered
                :loading="loading"
                :rows="projectTasks"
                :columns="columns"
                row-key="id"
                separator="cell"
                binary-state-sort
                hide-pagination
                :rows-per-page-options="[20, 50, 100, 200, 500]"
                @request="getProjectTasks"
              >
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
                    :class="activeRowId == props.row.id ? 'highlight' : ''"
                  >
                    <q-td
                      style="overflow-wrap:break-word; white-space:normal; width:15%;"
                    >
                      {{ props.row.name }}
                    </q-td>

                    <q-td style="width:5%;">
                      {{ toDate(props.row.startDate) }}
                    </q-td>

                    <q-td style="width:5%;">
                      {{ toDate(props.row.endDate) }}
                    </q-td>
                  </q-tr>
                </template>
              </q-table>
            </fieldset>
          </div>
        </div>

        <q-card-actions
          align="center"
          class="stickyFooter q-gutter-sm justify-center"
        >
          <q-btn
            color="grey-4"
            push
            outline
            label="Close"
            type="button"
            class="text-grey-9 actionBtn"
            no-caps
            @click="onDialogCancel"
          />

          <q-btn
            color="primary"
            push
            outline
            label="Save"
            type="submit"
            class="actionBtn"
            :loading="processing"
            :disable="processing"
            no-caps
          />
        </q-card-actions>
      </q-form>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { useDialogPluginComponent } from "quasar";
import useVuelidate from "@vuelidate/core";
import { ref, onMounted, computed } from "vue";
import { notifySuccess, notifyError } from "assets/utils";
import taskService from "modules/project-tasks/projectTasks.service";
import useFilters from "composables/useFilters";
import { required, helpers } from "@vuelidate/validators";

import formSingleSelectDropdown from "src/components/form-inputs/_formSingleSelectDropdown.vue";
import projectModuleOfProjectModule from "src/modules/project-modules/utils/dropdowns.js";

// ------------------------------------------------
// PROPS
// ------------------------------------------------

const props = defineProps({
  id: { type: String, default: "" },
  name: { type: String, default: "" },
  projectId: { type: String, default: "" },
  projectModuleId: { type: String, default: "" },
  isMove: { type: [String, Boolean], default: false },
  isCopy: { type: [String, Boolean], default: false },
  requirementId: { type: String, default: "" }
});

// ------------------------------------------------
// COMMON VARIABLES
// ------------------------------------------------

const processing = ref(false);
const loading = ref(false);

const { toDate } = useFilters();

const projectTaskId = props.id;
const projectId = props.projectId;
const requirementId = props.requirementId;

// Support both boolean and string props.
const isMoveMode = computed(() => {
  return props.isMove === true ||
    props.isMove === "true" ||
    props.isMove === "isMove";
});

const isCopyMode = computed(() => {
  return !isMoveMode.value;
});

const copyOrMove = computed(() =>
  isMoveMode.value ? "Move" : "Copy"
);

// ------------------------------------------------
// DIALOG
// ------------------------------------------------
defineEmits([...useDialogPluginComponent.emits]);

const {
  dialogRef,
  onDialogOK,
  onDialogHide,
  onDialogCancel
} = useDialogPluginComponent();

// ------------------------------------------------
// MODEL
// ------------------------------------------------

const model = ref({
  projectModuleId: "",
  projectId: projectId,
  taskId: projectTaskId,
  requirementId: requirementId,
  isMove: isMoveMode.value,
  includeActivities: false
});

// ------------------------------------------------
// DROPDOWN
// ------------------------------------------------

const { projectModulesByProjectIdForDropdownSingleSelect } =
  projectModuleOfProjectModule();

// ------------------------------------------------
// TABLE
// ------------------------------------------------

const projectTasks = ref([]);

const pagination = ref({
  sortBy: "createdOnUtc",
  descending: true,
  rowsPerPage: 20,
  page: 1
});

const columns = ref([
  {
    name: "name",
    label: "Task Name",
    field: "name",
    align: "left"
  },
  {
    name: "startDate",
    label: "Start Date",
    field: "startDate",
    align: "left"
  },
  {
    name: "endDate",
    label: "End Date",
    field: "endDate",
    align: "left"
  }
]);

const availableProjectModules = computed(() => {
  return (
    projectModulesByProjectIdForDropdownSingleSelect.list.value || []
  ).filter(module => module.value !== props.projectModuleId);
});
// ------------------------------------------------
// GET PROJECT TASKS
// ------------------------------------------------

const getProjectTasks = async (tableProps) => {
  const {
    page,
    rowsPerPage,
    sortBy,
    descending
  } = tableProps.pagination;

  loading.value = true;

  try {
    const payload = {
      page,
      pageSize: rowsPerPage,
      sortBy,
      descending,
      projectTaskId,
      projectModuleId: props.projectModuleId
    };

    const resp = await taskService.getProjectTaskForCopy(payload);

    projectTasks.value = (resp.data || []).map(task => ({
      ...task,
      checkboxStatus: false,
      activity: task.projectActivities
        ? task.projectActivities.map(activity => ({ ...activity }))
        : []
    }));

    pagination.value = {
      ...pagination.value,
      page,
      rowsPerPage,
      sortBy,
      descending,
      rowsNumber: resp.total
    };
  } catch (error) {
    console.error("Error loading project tasks:", error);
    notifyError({
      message: "Unable to load project tasks."
    });
  } finally {
    loading.value = false;
  }
};

// ------------------------------------------------
// VALIDATION
// ------------------------------------------------

const rules = {
  projectModuleId: {
    required: helpers.withMessage(
      "Project Module is required",
      required
    )
  }
};

const v$ = useVuelidate(rules, model, {
  $lazy: true,
  $autoDirty: true
});

// ------------------------------------------------
// SUBMIT
// ------------------------------------------------

const onSubmit = async () => {
  if (processing.value) return;

  const isValid = await v$.value.$validate();

  if (!isValid) return;

  processing.value = true;

  try {
    // Always send the backend's expected property names.
    const payload = {
      taskId: props.id,
      projectModuleId: model.value.projectModuleId,
      requirementId: props.requirementId,
      isMoved: isMoveMode.value,
      includeActivities: isCopyMode.value
        ? model.value.includeActivities
        : false
    };

    const resp = await taskService.copyTaskToProjectModules(payload);

    // Duplicate task response.
    if (resp.data?.alreadyExists) {
      notifyError({
        message: resp.data.message ||
          "Task already exists in the selected module."
      });
      return;
    }

    if (resp.data?.success === false) {
      notifyError({
        message: resp.data.message ||
          "Unable to process the task."
      });
      return;
    }

    notifySuccess({
      message: resp.data?.message ||
        (isMoveMode.value
          ? "Project task moved successfully."
          : "Project task copied successfully.")
    });

    onDialogOK();

  } catch (error) {
    console.error("Error submitting task:", error);

    notifyError({
      message:
        error.response?.data?.message ||
        error.response?.data?.error ||
        "An error occurred while processing the task."
    });
  } finally {
    processing.value = false;
  }
};

// ------------------------------------------------
// ON MOUNTED
// ------------------------------------------------

onMounted(async () => {
  // Load target modules.
  if(projectId) projectModulesByProjectIdForDropdownSingleSelect.load(false, false, projectId);

  // Load task information.
  await getProjectTasks({
    pagination: pagination.value
  });
});
</script>

<style>
.q-dialog__inner--minimized > div{
  max-height: calc(100vh) !important;
}
.q-dialog__inner--minimized{
  padding: 0;
}
.edit_projectModule .q-select__dropdown-icon{
  display: none;
}
.add-icon {
  border: 2px solid;
  padding: 4px;
  display: flex;
}
</style>
