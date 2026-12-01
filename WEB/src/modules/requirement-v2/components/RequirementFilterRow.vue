<template>
  <div class="row items-center q-mb-sm">
    <div class="col-lg-5 col-md-5 col-sm-12 col-xs-12">
      <label class="Cutomlabel q-mt-sm fs-13">{{ label }}
        <q-icon v-if="labelTooltip" name="o_info" size="16px" class="q-ml-xs cursor-pointer text-grey-7">
          <q-tooltip anchor="top middle" self="bottom middle" :offset="[0, 6]">
            <div style="max-width: 320px; white-space: normal;">{{ labelTooltip }}</div>
          </q-tooltip>
        </q-icon>
      </label>
    </div>
    <div class="col-lg-7 col-md-7 col-sm-12 col-xs-12">
      <slot />
    </div>
  </div>
</template>

<script setup>
// One line of a filter panel as the other lists draw it (the Project list's filters): the label on the
// left, the control on the right. The standard dropdowns bring this row themselves; this is the same row
// for the controls that are not dropdowns (a text box, a date, a switch).
defineProps({
  label: { type: String, default: "" },
  labelTooltip: { type: String, default: "" }
});
</script>
