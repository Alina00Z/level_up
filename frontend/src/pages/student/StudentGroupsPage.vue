<script setup>
import { computed, onMounted, ref } from 'vue'
import { getCurrentUser } from '../../api/authApi'
import { loadStudentLearningData } from '../../api/studentLearningApi'
import {
  getGroupStatusLabel,
  getGroupStudentStatusLabel,
} from '../../utils/statusLabels'
import { formatFullDate, formatTeacherName } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const groups = ref([])
const memberships = ref([])
const loading = ref(false)
const error = ref('')

const membershipByGroupId = computed(() => {
  const items = new Map()
  for (const membership of memberships.value) {
    items.set(Number(membership.groupId), membership)
  }
  return items
})

async function loadGroups() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentLearningData(currentUser.value.id, currentUser.value)
    groups.value = data.groups
    memberships.value = data.memberships
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить группы.'
  } finally {
    loading.value = false
  }
}

onMounted(loadGroups)
</script>

<template>
  <main class="student-page">
    <p v-if="loading" class="muted">Загрузка групп...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <article v-else-if="!groups.length" class="empty-panel">
      Вы пока не добавлены ни в одну группу.
    </article>

    <section v-else class="group-grid">
      <article v-for="group in groups" :key="group.id" class="group-card">
        <span class="status-pill">{{ getGroupStatusLabel(group.status) }}</span>
        <h2>{{ group.name }}</h2>
        <p>{{ group.course?.title || 'Курс не указан' }}</p>

        <dl>
          <div>
            <dt>Преподаватель</dt>
            <dd>{{ formatTeacherName(group.teacher) || 'Не указан' }}</dd>
          </div>
          <div>
            <dt>Период</dt>
            <dd>{{ formatFullDate(group.startDate) }} - {{ formatFullDate(group.endDate) }}</dd>
          </div>
          <div>
            <dt>Мой статус</dt>
            <dd>{{ getGroupStudentStatusLabel(membershipByGroupId.get(Number(group.id))?.status) }}</dd>
          </div>
        </dl>
      </article>
    </section>
  </main>
</template>

<style scoped>
.student-page,
.group-grid,
.group-card,
dl {
  display: grid;
  gap: 16px;
}

.course-label,
.muted,
p,
dt {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.course-label {
  color: #2f7c72;
}

h2,
dd {
  color: #172331;
}

.group-grid {
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
}

.group-card,
.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.9);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

dl {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.status-pill {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  background: #eef6f4;
  color: #245c55;
  font-size: 13px;
  font-weight: 850;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 760px) {
  dl {
    grid-template-columns: 1fr;
  }
}
</style>
