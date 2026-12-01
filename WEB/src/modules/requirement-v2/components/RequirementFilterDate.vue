<template>
  <requirement-filter-row :label="label">
    <div class="input-group q-mx-sm w-100 h-auto">
      <q-input v-model="text" dense mask="##/##/####" :aria-label="label" @blur="onBlur">
        <template #append>
          <q-icon name="o_calendar_month" class="cursor-pointer">
            <q-popup-proxy ref="popup" transition-show="scale" transition-hide="scale">
              <q-date :model-value="model || ''" mask="MM/DD/YYYY" :options="inRange" @update:model-value="pick" />
            </q-popup-proxy>
          </q-icon>
        </template>
      </q-input>
    </div>
  </requirement-filter-row>
</template>

<script setup>
// A date filter as the other lists draw it: a masked MM/DD/YYYY box with a calendar on its icon. The list
// reloads on every change of the filters, so the model is only given a whole, real date (or nothing):
// "06/2" while it is being typed never reaches the server.
import { ref, watch } from "vue";
import { toIsoDate } from "composables/useDateFormat";
import RequirementFilterRow from "modules/requirement-v2/components/RequirementFilterRow.vue";

// "MM/DD/YYYY", or null for no filter.
const model = defineModel({ type: String, default: null });

const props = defineProps({
  label: { type: String, default: "" },
  // A From/To pair: each side is handed the other ("MM/DD/YYYY"), so its calendar only offers days the
  // pair can hold.
  minDate: { type: String, default: "" },
  maxDate: { type: String, default: "" }
});

const popup = ref(null);
const text = ref(model.value || "");

watch(model, (value) => {
  const next = value || "";
  if (next !== text.value) text.value = next;
});

watch(text, (value) => {
  const typed = String(value || "").trim();
  if (!typed) {
    if (model.value) model.value = null;
    return;
  }
  if (toIsoDate(typed) && typed !== model.value) model.value = typed;
});

// Leaving the box with something that is not a date puts back the date that IS filtering the list.
function onBlur () {
  const typed = String(text.value || "").trim();
  if (typed && !toIsoDate(typed)) text.value = model.value || "";
}

// Picking a day closes the calendar; clicking the chosen day again clears the filter.
function pick (value) {
  model.value = value || null;
  popup.value?.hide();
}

// q-date asks about "YYYY/MM/DD".
function inRange (day) {
  const iso = day.replace(/\//g, "-");
  const min = toIsoDate(props.minDate);
  const max = toIsoDate(props.maxDate);
  return !(min && iso < min) && !(max && iso > max);
}
</script>
