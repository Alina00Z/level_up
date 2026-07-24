<script setup>
import { RouterLink } from 'vue-router'
import { getGroupStatusLabel } from '../../utils/statusLabels'
import { formatFullDate, formatTeacherName } from '../../utils/formatters'

defineProps({
  course: {
    type: Object,
    required: true,
  },
  groups: {
    type: Array,
    default: () => [],
  },
})
</script>

<template>
  <section class="groups-panel">
    <article class="groups-card">
      <div class="section-heading">
        <div>
          <span class="kicker">Группы курса</span>
          <h1>{{ course.title }}</h1>
        </div>
        <RouterLink class="primary-button" :to="`/teacher/groups/create?courseId=${course.id}`">
          Создать группу
        </RouterLink>
      </div>

      <article v-if="!groups.length" class="empty-panel">
        Группы пока не созданы.
      </article>

      <div v-else class="group-list">
        <RouterLink
          v-for="group in groups"
          :key="group.id"
          class="group-row"
          :to="`/teacher/groups/${group.id}`"
        >
          <div>
            <span class="course-label">{{ getGroupStatusLabel(group.status) }}</span>
            <h3>{{ group.name }}</h3>
            <p>
              {{ formatFullDate(group.startDate) }} -
              {{ formatFullDate(group.endDate) }} ·
              {{ group.maxStudents }} мест
            </p>
            <small>{{ formatTeacherName(group.teacher) || 'Преподаватель не указан' }}</small>
          </div>
        </RouterLink>
      </div>
    </article>
  </section>
</template>

<style scoped>
.groups-panel,
.groups-card,
.group-list {
  display: grid;
  gap: 16px;
}

.groups-card,
.empty-panel,
.group-row {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.section-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.group-row {
  color: inherit;
  text-decoration: none;
}

.group-row:hover {
  border-color: #245c55;
}

.kicker,
.course-label,
p,
small {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.course-label {
  color: #2f7c72;
}

h1,
h3 {
  color: #172331;
}

.primary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 42px;
  padding: 0 14px;
  border-radius: 8px;
  border: 0;
  background: #245c55;
  color: #ffffff;
  font-weight: 750;
  text-decoration: none;
}
</style>
