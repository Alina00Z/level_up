<script setup>
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { formatDateTime } from '../../utils/formatters'

const props = defineProps({
  action: {
    type: Object,
    default: null,
  },
})

const router = useRouter()

const actionType = computed(() => props.action?.type || 'done')

function goToTarget() {
  if (!props.action?.targetUrl) return
  router.push(props.action.targetUrl)
}
</script>

<template>
  <section :class="['next-action', `type-${actionType}`]">
    <div class="action-copy">
      <span class="eyebrow">Следующий шаг</span>
      <h2>{{ action?.title || 'Сегодня всё завершено 🎉' }}</h2>
      <p v-if="action?.subtitle">{{ action.subtitle }}</p>

      <div v-if="actionType !== 'done'" class="action-meta">
        <span v-if="action?.courseTitle">{{ action.courseTitle }}</span>
        <span v-if="action?.groupName">{{ action.groupName }}</span>
        <span v-if="action?.dueDate">Срок: {{ formatDateTime(action.dueDate) }}</span>
        <strong v-if="action?.rewardXp">{{ action.rewardXp }} XP</strong>
      </div>
    </div>

    <button type="button" class="primary-button" @click="goToTarget">
      {{ action?.buttonText || 'К курсам' }}
    </button>
  </section>
</template>

<style scoped>
.next-action {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 18px;
  padding: 20px;
  border: 1px solid #dce6e2;
  border-left: 5px solid #2f7c72;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 30px rgba(28, 56, 52, 0.08);
}

.next-action.type-homework {
  border-left-color: #d48b2a;
}

.next-action.type-topic {
  border-left-color: #2f80ed;
}

.action-copy {
  display: grid;
  gap: 8px;
}

.eyebrow,
p,
.action-meta span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2,
p {
  margin: 0;
}

h2 {
  color: #172331;
  font-size: 24px;
}

.action-meta {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
}

.action-meta span,
.action-meta strong {
  padding: 6px 9px;
  border-radius: 8px;
  background: #f3f7f5;
}

.action-meta strong {
  color: #245c55;
  font-size: 13px;
  font-weight: 950;
}

.primary-button {
  min-height: 42px;
  padding: 0 16px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 900;
  cursor: pointer;
  white-space: nowrap;
}

@media (max-width: 760px) {
  .next-action {
    display: grid;
  }

  .primary-button {
    width: 100%;
  }
}
</style>
