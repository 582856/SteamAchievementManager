<script setup>
defineProps({ navText: String, active: Boolean, count: Number })
</script>
<template>
  <button class="nav-link" :title="navText" :aria-label="navText" :class="{ active }" :aria-pressed="active">
    <span class="icon-shape"><slot name="icon" /></span>
    <span class="nav-link-text">{{ navText }}</span>
    <small v-if="count != null">{{ count }}</small>
  </button>
</template>
