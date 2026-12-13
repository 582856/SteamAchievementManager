<script setup>
defineProps({ title: String, value: [String, Number], color: String })
</script>
<template>
  <VCard class="card-body">
    <div class="numbers">
      <p>{{ title }}</p>
      <strong>{{ value }}</strong>
      <slot />
    </div>
    <div class="icon-shape" :class="`tone-${color}`"><slot name="icon" /></div>
  </VCard>
</template>
