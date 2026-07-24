<script setup>
import { computed } from 'vue'
import { formatDateTime } from '../../utils/formatters'

const props = defineProps({
  events: {
    type: Array,
    default: () => [],
  },
})

const visibleEvents = computed(() => props.events.slice(0, 5))

function getIcon(event) {
  const icons = {
    xp: '+',
    achievement: '★',
    topic: '✓',
  }

  return icons[event.type] || icons.xp
}
</script>

<template>
  <section class="growth-events">
    <div class="section-heading">
      <span class="eyebrow">Динамика</span>
      <h2>События роста</h2>
    </div>

    <article v-if="!visibleEvents.length" class="empty-state">
      Событий роста пока нет.
    </article>

    <div v-else class="event-list">
      <article v-for="event in visibleEvents" :key="`${event.type}-${event.createdAt}-${event.title}`" class="event-row">
        <span class="event-icon" aria-hidden="true">{{ getIcon(event) }}</span>
        <div>
          <strong>{{ event.title }}</strong>
          <p>{{ event.description || 'Событие' }}</p>
          <small>{{ formatDateTime(event.createdAt) }}</small>
        </div>
        <b v-if="event.xpAmount">{{ event.xpAmount > 0 ? '+' : '' }}{{ event.xpAmount }} XP</b>
      </article>
    </div>
  </section>
</template>

<style scoped>
.growth-events {
  display: grid;
  gap: 14px;
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.section-heading {
  display: grid;
  gap: 4px;
}

.eyebrow,
p,
small {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2,
p {
  margin: 0;
}

h2,
strong {
  color: #172331;
}

.event-list {
  display: grid;
  gap: 10px;
}

.event-row {
  display: grid;
  grid-template-columns: 38px minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  padding: 10px;
  border-radius: 8px;
  background: #f7faf9;
}

.event-icon {
  display: grid;
  width: 38px;
  height: 38px;
  place-items: center;
  border-radius: 8px;
  background: #eef6f4;
  color: #245c55;
  font-weight: 950;
}

b {
  color: #245c55;
  font-size: 13px;
}

.empty-state {
  padding: 14px;
  border-radius: 8px;
  background: #f3f7f5;
  color: #334155;
  font-size: 14px;
  font-weight: 800;
}
</style>
