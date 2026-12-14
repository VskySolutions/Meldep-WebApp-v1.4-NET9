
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
      style="width: 1200px !important; max-width: 100vw !important;"
    >
      <!-- Header -->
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
              <!-- Move Information -->
              <q-banner
                v-if="isMoveMode"
                class="bg-orange-1 text-orange-10 rounded-borders q-mb-md"
                dense
              >
                <template #avatar>
                  <q-icon name="o_info" color="orange-9" size="sm" />
                </template>

                <strong>Move Task to Project:</strong>
                This task will be moved to the selected project along with its activities.
                If the Timesheet checkbox is checked, its timesheet entries will also be transferred.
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

                <strong>Copy Task to Project:</strong>
                This task will be copied to the selected project.
                If the Activities checkbox is checked, its activities will also be copied.
                The original task will remain unchanged.
              </q-banner>
              <div class="row q-col-gutter-x-md q-mb-md">
                <!-- Destination Project -->
                <formSingleSelectDropdown
                  v-model="model.projectId"
                  label="Destination Project Name"
                  :options="projectNameDropdownSingleSelect.list.value"
                  :filter="projectNameDropdownSingleSelect.filter"
                  :error="v$.projectId.$error"
                  :error-message="v$.projectId.$errors[0]?.$message"
                  :onBlur="() => v$.projectId.$touch()"
                />

                <!-- Move with Timesheet -->
                <q-checkbox
                  v-if="isMoveMode"
                  v-model="model.withTimesheet"
                  label="Move with Timesheet"
                  color="primary"
                />

                <!-- Copy with Activities -->
                <q-checkbox
                  v-else
                  v-model="model.withActivities"
                  label="Copy with Activities"
                  color="primary"
                />
              </div>
              <!-- Task List -->
              <label class="label q-mb-xs text-black">
                Task<span class="required">*</span>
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
                    :class="activeRowId === props.row.id ? 'highlight' : ''"
                  >
                    <q-td
                      style="overflow-wrap: break-word; white-space: normal; width: 15%;"
                    >
                      {{ props.row.name }}
                    </q-td>

                    <q-td style="width: 5%;">
                      {{ toDate(props.row.startDate) }}
                    </q-td>

                    <q-td style="width: 5%;">
                      {{ toDate(props.row.endDate) }}
                    </q-td>
                  </q-tr>
                </template>

                <template #no-data>
                  <div class="full-width row flex-center q-pa-md text-grey-7">
                    No tasks found.
                  </div>
                </template>
              </q-table>
            </fieldset>
          </div>
        </div>

        <!-- Footer -->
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
            :disable="processing"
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

import projectModule from "src/modules/project/utils/dropdowns.js";

// -------------------------------------------------
// DIALOG
// -------------------------------------------------

defineEmits([...useDialogPluginComponent.emits]);

const {
  dialogRef,
  onDialogHide,
  onDialogCancel,
  onDialogOK
} = useDialogPluginComponent();

// -------------------------------------------------
// PROPS
// -------------------------------------------------

const props = defineProps({
  id: {
    type: String,
    default: ""
  },
  name: {
    type: String,
    default: ""
  },
  projectModuleId: {
    type: String,
    default: ""
  },
  requirementId: {
    type: String,
    default: ""
  },
  isMove: {
    type: [String, Boolean],
    default: false
  },
  isCopy: {
    type: [String, Boolean],
    default: false
  }
});

// -------------------------------------------------
// COMMON VARIABLES
// -------------------------------------------------

const processing = ref(false);
const loading = ref(false);

const { toDate } = useFilters();

const {
  projectNameDropdownSingleSelect
} = projectModule();

// -------------------------------------------------
// OPERATION MODE
// -------------------------------------------------

const isMoveMode = computed(() => {
  return (
    props.isMove === true ||
    props.isMove === "true" ||
    props.isMove === "isMove"
  );
});

const isCopyMode = computed(() => !isMoveMode.value);

const copyOrMove = computed(() =>
  isMoveMode.value ? "Move" : "Copy"
);

// -------------------------------------------------
// FORM MODEL
// -------------------------------------------------

const model = ref({
  projectId: "",
  taskId: props.id,
  projectModuleId: props.projectModuleId,
  requirementId: props.requirementId,

  // true = Move, false = Copy
  isMove: isMoveMode.value,

  withTimesheet: false,
  withActivities: false
});

// -------------------------------------------------
// TASK TABLE
// -------------------------------------------------

const tableRef = ref(null);
const projectTasks = ref([]);

const activeRowId = ref(null);

const pagination = ref({
  sortBy: "createdOnUtc",
  descending: true,
  rowsPerPage: 20,
  page: 1,
  rowsNumber: 0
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

// -------------------------------------------------
// GET PROJECT TASKS
// -------------------------------------------------

const getProjectTasks = async (tableProps) => {
  const pageProps = tableProps?.pagination || pagination.value;

  const {
    page,
    rowsPerPage,
    sortBy,
    descending
  } = pageProps;

  loading.value = true;

  try {
    const payload = {
      page,
      pageSize: rowsPerPage,
      sortBy,
      descending,
      projectTaskId: props.id,
      projectModuleId: props.projectModuleId
    };

    const response = await taskService.getProjectTaskForCopy(payload);

    const data = response.data || [];

    projectTasks.value = data.map(task => ({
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
      rowsNumber: response.total ?? data.length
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

// -------------------------------------------------
// VALIDATION
// -------------------------------------------------

const rules = {
  projectId: {
    required: helpers.withMessage(
      "Project is required",
      required
    )
  }
};

const v$ = useVuelidate(
  rules,
  model,
  {
    $lazy: true,
    $autoDirty: true
  }
);

// -------------------------------------------------
// SUBMIT
// -------------------------------------------------

const onSubmit = async () => {
  if (processing.value)
    return;

  const isValid = await v$.value.$validate();

  if (!isValid)
    return;

  if (!model.value.projectId) {
    notifyError({
      message: "Please select a destination project."
    });
    return;
  }

  if (model.value.projectId === "") {
    notifyError({
      message: "Please select a valid destination project."
    });
    return;
  }

  processing.value = true;

  try {
    // API payload matching ProjectTaskModel
    const payload = {
      taskId: props.id,

      // Single destination project
      projectId: model.value.projectId,

      projectModuleId: props.projectModuleId,
      requirementId: props.requirementId,

      // Boolean: true = Move, false = Copy
      isMove: isMoveMode.value,

      // Only applicable to Move
      includeTimesheet: isMoveMode.value
        ? model.value.withTimesheet
        : false,

      // Only applicable to Copy
      includeActivities: isCopyMode.value
        ? model.value.withActivities
        : false
    };

    const response = await taskService.copyTaskToProjects(payload);

    // Handle API response
    const result = response?.data ?? response;

    if (result?.alreadyExists || result?.success === false) {
      notifyError({
        message: result.message ||
          "Task already exists in the selected project."
      });

      return;
    }

    if (result?.success === false) {
      notifyError({
        message: result.message || "Unable to process task."
      });

      return;
    }

    notifySuccess({
      message: result.message ||
        (isMoveMode.value
          ? "Project task moved successfully."
          : "Project task copied successfully.")
    });

    // Trigger parent .onOk() and close dialog
    onDialogOK(result);
  } catch (error) {
    console.error("Error submitting project task:", error);

    notifyError({
      message:
        error?.response?.data?.message ||
        error?.response?.data ||
        "An error occurred while processing the project task."
    });
  } finally {
    processing.value = false;
  }
};

// -------------------------------------------------
// INITIALIZATION
// -------------------------------------------------

onMounted(async () => {
  await projectNameDropdownSingleSelect.load();

  await getProjectTasks({
    pagination: pagination.value
  });
});
</script>

<style>
.q-dialog__inner--minimized > div {
  max-height: calc(100vh) !important;
}

.q-dialog__inner--minimized {
  padding: 0;
}

.edit_projectModule .q-select__dropdown-icon {
  display: none;
}

.add-icon {
  border: 2px solid;
  padding: 4px;
  display: flex;
}
</style>
