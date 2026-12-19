<template>
  <span>{{ text }}</span>
</template>

<script setup>
// A duration in the card's format (duration.js). While `running`, it counts on every second from `seconds`,
// which was measured at `since` (ms); only this text updates, not the page around it.
import { computed, onBeforeUnmount, ref, watch } from "vue";
import { durationText } from "../duration";

const props = defineProps({
  seconds: { type: Number, default: 0 },
  running: { type: Boolean, default: false },
  since: { type: Number, default: 0 }
});

const now = ref(Date.now());
let timer = null;

const text = computed(() => {
  const extra = props.running && props.since ? Math.max(0, Math.floor((now.value - props.since) / 1000)) : 0;
  return durationText((props.seconds || 0) + extra);
});

// A list may reuse this for another line, so the timer follows `running`.
watch(() => props.running, (running) => {
  clearInterval(timer);
  timer = null;
  now.value = Date.now();
  if (running) timer = setInterval(() => { now.value = Date.now(); }, 1000);
}, { immediate: true });

onBeforeUnmount(() => {
  clearInterval(timer);
});
</script>
