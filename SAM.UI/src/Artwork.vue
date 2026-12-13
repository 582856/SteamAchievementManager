<script setup>
import { computed, ref, watch } from 'vue'
import { Gamepad2 } from 'lucide-vue-next'
const props = defineProps({ game: Object, hero: Boolean })
const index = ref(0)
const sources = computed(() => {
  const base = `https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/${props.game.id}/`
  return [props.hero && base + 'library_hero.jpg', props.game.cover, base + 'header.jpg'].filter(Boolean)
})
watch(
  () => props.game,
  () => (index.value = 0),
)
</script>
<template>
  <div class="art" :style="{ '--hue': (game.id * 7.71) % 360 }">
    <Gamepad2 :size="hero ? 120 : 36" v-if="!sources[index]" />
    <img
      v-else
      :key="sources[index]"
      :src="sources[index]"
      :loading="hero ? 'eager' : 'lazy'"
      alt=""
      @error="index++"
    />
  </div>
</template>
