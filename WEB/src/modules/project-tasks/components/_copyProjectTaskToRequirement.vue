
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
      <!-- HEADER -->
      <q-card-section
        class="card-header with-tools bg-primary stickyHeader"
      >
        <div class="text-h2 text-white">Copy Task</div>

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
              <!-- COPY INFORMATION -->
              <q-banner
                class="bg-blue-1 text-blue-10 rounded-borders q-mb-md"
                dense
              >
                <template #avatar>
                  <q-icon name="o_info" color="blue-9" size="sm" />
                </template>

                <strong>Copy:</strong>
                A new task will be created in the selected destination
                requirement.
                Existing activities will be copied only if you select
                the Copy Activities option.
              </q-banner>
              <!-- DESTINATION REQUIREMENT -->
              <div
                class="row q-col-gutter-x-md q-mb-md"
              >
                <formSingleSelectDropdown
                  v-model="model.requirementId"
                  label="Destination Requirement"
                  :options="availableRequirements"
                  :filter="requirementByProjectModuleIdForDropdownSingleSelect.filter"
                  :error="v$.requirementId.$error"
                  :error-message="v$.requirementId.$errors[0]?.$message"
                  :onBlur="() => v$.requirementId.$touch()"
                />
                <q-checkbox
                  v-model="model.includeActivities"
                  label="Copy activities along with the task"
                  color="primary"
                />
              </div>

              <!-- TASK INFORMATION -->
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

        <!-- FOOTER -->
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

import formSingleSelectDropdown
  from "src/components/form-inputs/_formSingleSelectDropdown.vue";

// Requirement dropdown utility
import requirementModule
  from "src/modules/requirement/utils/dropdowns.js";

// ------------------------------------------------
// PROPS
// ------------------------------------------------

const props = defineProps({
  id: { type: String, default: "" },
  name: { type: String, default: "" },
  projectId: { type: String, default: "" },
  projectModuleId: { type: String, default: "" },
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

const activeRowId = ref(projectTaskId);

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
  requirementId: "",
  includeActivities: false
});

// ------------------------------------------------
// DROPDOWNS
// ------------------------------------------------
// Requirement dropdown
const { requirementByProjectModuleIdForDropdownSingleSelect } = requirementModule();

// ------------------------------------------------
// AVAILABLE REQUIREMENTS
// ------------------------------------------------

const availableRequirements = computed(() => {
  return (
    requirementByProjectModuleIdForDropdownSingleSelect.list.value || []
  ).filter(requirement => requirement.value !== props.requirementId);
});

// ------------------------------------------------
// TABLE
// ------------------------------------------------

const projectTasks = ref([]);

const tableRef = ref(null);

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

const rules = computed(() => ({
  requirementId: {
    required: helpers.withMessage(
      "Requirement is required",
      required
    )
  }
}));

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

    // Common payload
    const payload = {
      taskId: props.id,
      requirementId: model.value.requirementId,
      includeActivities: model.value.includeActivities
    };

    // Select API based on operation
    const resp = await taskService.copyTaskToRequirement(payload);

    // DUPLICATE VALIDATION
    if (resp.data?.alreadyExists) {
      notifyError({
        message: resp.data.message ||
          "Task already exists in the selected destination."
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
      message: resp.data?.message || ("Project task copied successfully.")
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

  // Load destination dropdown
  model.value.requirementId = "";
  if (props.projectModuleId) {
    await requirementByProjectModuleIdForDropdownSingleSelect.load(
      props.projectModuleId
    );
  }

  // Load task information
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
