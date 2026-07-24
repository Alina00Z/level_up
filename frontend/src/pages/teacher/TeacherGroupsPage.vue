<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { getCurrentUser } from '../../api/authApi'
import { getMyCourses } from '../../api/coursesApi'
import { getGroups } from '../../api/groupsApi'
import { getGroupStatusLabel } from '../../utils/statusLabels'
import { formatFullDate, formatTeacherName } from '../../utils/formatters'

const router = useRouter()
const currentUser = ref(getCurrentUser())
const courses = ref([])
const groups = ref([])
const loading = ref(false)
const error = ref('')

const coursesById = computed(() => {
  const items = new Map()
  for (const course of courses.value) {
    items.set(Number(course.id), course)
  }
  return items
})

const editableGroups = computed(() => {
  const courseIds = new Set(courses.value.map((course) => Number(course.id)))
  const teacherId = Number(currentUser.value?.id)

  return groups.value
    .filter((group) => Number(group.teacherId) === teacherId || courseIds.has(Number(group.courseId)))
    .map((group) => ({
      ...group,
      course: group.course || coursesById.value.get(Number(group.courseId)),
    }))
})

async function loadGroups() {
  loading.value = true
  error.value = ''

  try {
    const [coursesData, groupsData] = await Promise.all([
      getMyCourses(),
      getGroups(),
    ])

    courses.value = coursesData || []
    groups.value = groupsData || []
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить группы.'
  } finally {
    loading.value = false
  }
}

function openGroup(group) {
  router.push(`/teacher/groups/${group.id}`)
}

onMounted(loadGroups)
</script>

<template>
  <main class="teacher-section">
    <header class="page-heading">
      <div>
        <h1>Мои группы</h1>
        <p>Группы, где вы ответственный преподаватель или преподаватель курса.</p>
      </div>
    </header>

    <p v-if="loading" class="muted">Загрузка групп...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <article v-else-if="!editableGroups.length" class="empty-panel">
      Групп пока нет.
    </article>

    <section v-else class="group-grid">
      <article
        v-for="group in editableGroups"
        :key="group.id"
        class="group-card"
        @click="openGroup(group)"
      >
        <div class="card-heading">
          <span class="status-pill">{{ getGroupStatusLabel(group.status) }}</span>
          <h2>{{ group.name }}</h2>
          <p>{{ group.course?.title || 'Курс не указан' }}</p>
        </div>

        <dl>
          <div>
            <dt>Преподаватель</dt>
            <dd>{{ formatTeacherName(group.teacher) || 'Не указан' }}</dd>
          </div>
          <div>
            <dt>Ученики</dt>
            <dd>{{ group.studentsCount ?? group.groupStudents?.length ?? 0 }}</dd>
          </div>
          <div>
            <dt>Период</dt>
            <dd>{{ formatFullDate(group.startDate) }} - {{ formatFullDate(group.endDate) }}</dd>
          </div>
        </dl>
      </article>
    </section>
  </main>
</template>

<style scoped>
.teacher-section,
.group-grid,
.group-card,
dl {
  display: grid;
  gap: 16px;
}

.page-heading {
  display: flex;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.kicker,
.muted,
p,
dt {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1 {
  color: #13202d;
  font-size: 38px;
  line-height: 1.08;
  margin: 6px 0;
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
  color: #607080;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.group-card {
  cursor: pointer;
}

.group-card:hover {
  border-color: #2f7c72;
}

.card-heading {
  display: grid;
  gap: 8px;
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
