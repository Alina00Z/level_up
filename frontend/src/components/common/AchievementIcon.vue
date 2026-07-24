<script setup>
import { computed } from 'vue'
import { getAchievementIconComponent } from '../../utils/achievementIcons'

const props = defineProps({
  icon: {
    type: String,
    default: '',
  },
})

const iconComponent = computed(() => getAchievementIconComponent(props.icon))
</script>

<template>
  <component :is="iconComponent" />
</template>

<style>
.achievement-svg {
  width: 1.35em;
  height: 1.35em;
  display: block;
  stroke: currentColor;
  stroke-width: 1.9;
  stroke-linecap: round;
  stroke-linejoin: round;
}
</style>
