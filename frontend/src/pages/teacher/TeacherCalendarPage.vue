<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import SessionCalendar from '../../components/teacher/SessionCalendar.vue'
import { getCurrentUser } from '../../api/authApi'
import { getMyCourses } from '../../api/coursesApi'
import { getGroups } from '../../api/groupsApi'
import { getSessionsByGroup } from '../../api/sessionsApi'

const router = useRouter()
const currentUser = ref(getCurrentUser())
const courses = ref([])
const groups = ref([])
const sessions = ref([])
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

async function loadCalendar() {
  loading.value = true
  error.value = ''

  try {
    const [coursesData, groupsData] = await Promise.all([
      getMyCourses(),
      getGroups(),
    ])

    courses.value = coursesData || []
    groups.value = groupsData || []

    const sessionLists = await Promise.all(
      editableGroups.value.map(async (group) => {
        const groupSessions = await getSessionsByGroup(group.id)
        return (groupSessions || []).map((session) => ({
          ...session,
          group: session.group || group,
          course: group.course || coursesById.value.get(Number(group.courseId)),
        }))
      })
    )

    sessions.value = sessionLists.flat()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить календарь.'
  } finally {
    loading.value = false
  }
}

function openSession(session) {
  router.push(`/teacher/sessions/${session.id}?tab=attendance`)
}

onMounted(loadCalendar)
</script>

<template>
  <main class="teacher-section">
    <header class="page-heading">
      <div>
        <h1>Календарь</h1>
        <p>Все занятия по вашим курсам и группам.</p>
      </div>
    </header>

    <p v-if="loading" class="muted">Загрузка календаря...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <article v-else-if="!sessions.length" class="empty-panel">
      Занятий пока нет.
    </article>

    <SessionCalendar
      v-else
      :sessions="sessions"
      mode="teacher"
      @open-session="openSession"
    />
  </main>
</template>

<style scoped>
.teacher-section {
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
p {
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

.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  color: #607080;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}
</style>
