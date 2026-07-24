<script setup>
defineProps({
  items: {
    type: Array,
    required: true,
  },
})
</script>

<template>
  <nav class="breadcrumbs" aria-label="Путь">
    <template v-for="(item, index) in items" :key="`${item.label}-${index}`">
      <RouterLink v-if="item.to && index < items.length - 1" :to="item.to">
        {{ item.label }}
      </RouterLink>
      <span v-else class="breadcrumb-current">{{ item.label }}</span>
      <span v-if="index < items.length - 1" class="separator">/</span>
    </template>
  </nav>
</template>

<style scoped>
.breadcrumbs {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  color: #607080;
  font-size: 20px;
  font-weight: 800;
}

.breadcrumbs a {
  color: #245c55;
  text-decoration: none;
}

.breadcrumbs a:hover {
  text-decoration: underline;
}
.breadcrumb-current {
  font-weight: 700;
  color: #111827;
}
.separator {
  color: #9aabb6;
}
</style>
