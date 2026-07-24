<script setup>
import { onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { getCurrentUser } from '../../api/authApi'
import { loadStudentCoursesData } from '../../api/studentLearningApi'
import {
  getDifficultyLabel,
  getGroupStatusLabel,
  getGroupStudentStatusLabel,
} from '../../utils/statusLabels'
import { formatFullDate, getTeacherNames } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const courses = ref([])
const loading = ref(false)
const error = ref('')

async function loadCourses() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentCoursesData(currentUser.value.id, currentUser.value)
    courses.value = data.courses
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курсы.'
  } finally {
    loading.value = false
  }
}

onMounted(loadCourses)
</script>

<template>
  <main class="student-page">
    <p v-if="loading" class="muted">Загрузка курсов...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <template v-else>
      <article v-if="!courses.length" class="empty-panel">
        Вы пока не добавлены ни в один курс.
      </article>

      <section v-else class="course-grid">
        <RouterLink
          v-for="item in courses"
          :key="item.id"
          class="course-card"
          :to="`/student/courses/${item.course.id}`"
        >
          <div class="card-heading">
            <span class="course-label">{{ getDifficultyLabel(item.course.difficultyLevel) }}</span>
            <h2>{{ item.course.title }}</h2>
            <p>{{ item.course.description || 'Описание курса пока не добавлено.' }}</p>
          </div>

          <dl>
            <div>
              <dt>Группа</dt>
              <dd>{{ item.group.name }}</dd>
            </div>
            <div>
              <dt>Период</dt>
              <dd>{{ formatFullDate(item.group.startDate) }} - {{ formatFullDate(item.group.endDate) }}</dd>
            </div>
            <div>
              <dt>Статус ученика</dt>
              <dd>{{ getGroupStudentStatusLabel(item.membership?.status) }}</dd>
            </div>
            <div>
              <dt>Статус группы</dt>
              <dd>{{ getGroupStatusLabel(item.group.status) }}</dd>
            </div>
            <div>
              <dt>Преподаватели</dt>
              <dd>{{ getTeacherNames(item.course) }}</dd>
            </div>
          </dl>

          <div class="progress-row">
            <span>{{ item.progressPercent }}%</span>
            <div class="progress-track">
              <i :style="{ width: `${item.progressPercent}%` }"></i>
            </div>
          </div>
        </RouterLink>
      </section>
    </template>
  </main>
</template>

<style scoped>
.student-page {
  display: grid;
  gap: 16px;
}

.muted,
.course-label,
p,
dt {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.empty-panel,
.course-card {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.course-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 16px;
}

.course-card {
  display: grid;
  gap: 16px;
  color: inherit;
  text-decoration: none;
  transition: transform 0.16s ease, box-shadow 0.16s ease;
}

.course-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 18px 36px rgba(28, 56, 52, 0.1);
}

.card-heading {
  display: grid;
  gap: 7px;
}

h2,
dd {
  color: #172331;
}

.course-label {
  color: #2f7c72;
}

dl {
  display: grid;
  gap: 9px;
}

dl div {
  display: grid;
  gap: 3px;
}

dt,
dd {
  margin: 0;
}

.progress-row {
  display: grid;
  gap: 7px;
}

.progress-row span {
  color: #245c55;
  font-weight: 900;
}

.progress-track {
  height: 9px;
  overflow: hidden;
  border-radius: 999px;
  background: #e2ece8;
}

.progress-track i {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: #245c55;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}
</style>
