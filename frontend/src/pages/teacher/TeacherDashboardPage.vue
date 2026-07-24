<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import TeacherCourseCard from '../../components/teacher/TeacherCourseCard.vue'
import { getCurrentUser } from '../../api/authApi'
import { getMyCourses, publishCourse, unpublishCourse } from '../../api/coursesApi'

const router = useRouter()
const currentUser = ref(getCurrentUser())
const courses = ref([])
const loading = ref(false)
const actionCourseId = ref(null)
const error = ref('')

function ensureTeacherAccess() {
  if (!currentUser.value?.token) {
    router.push('/login')
    return false
  }

  if (currentUser.value.role !== 'Teacher') {
    router.push('/')
    return false
  }

  return true
}

async function loadCourses() {
  if (!ensureTeacherAccess()) return

  loading.value = true
  error.value = ''

  try {
    courses.value = await getMyCourses()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курсы.'
  } finally {
    loading.value = false
  }
}

function openCourse(course) {
  router.push(`/teacher/courses/${course.id}`)
}

function createCourse() {
  router.push('/teacher/courses/create')
}

async function publish(course) {
  actionCourseId.value = course.id
  error.value = ''

  try {
    await publishCourse(course.id)
    await loadCourses()
  } catch (err) {
    error.value = err.message || 'Не удалось опубликовать курс.'
  } finally {
    actionCourseId.value = null
  }
}

async function unpublish(course) {
  actionCourseId.value = course.id
  error.value = ''

  try {
    await unpublishCourse(course.id)
    await loadCourses()
  } catch (err) {
    error.value = err.message || 'Не удалось снять курс с публикации.'
  } finally {
    actionCourseId.value = null
  }
}

onMounted(loadCourses)
</script>

<template>
  <main class="teacher-page">
    <section class="page-container">
      <header class="dashboard-header">
        <div>
          <h1>Кабинет преподавателя</h1>
          <p v-if="currentUser">
            {{ currentUser.name }} {{ currentUser.surname }}
          </p>
        </div>

        <button type="button" class="primary-button" @click="createCourse">
          Создать курс
        </button>
      </header>

      <section class="summary-grid" aria-label="Сводка курсов">
        <article class="summary-card">
          <span>Курсы</span>
          <strong>{{ courses.length }}</strong>
        </article>
        <article class="summary-card">
          <span>Опубликовано</span>
          <strong>{{ courses.filter((course) => course.isPublished).length }}</strong>
        </article>
        <article class="summary-card">
          <span>Черновики</span>
          <strong>{{ courses.filter((course) => !course.isPublished).length }}</strong>
        </article>
      </section>

      <div class="section-heading">
        <h2>Мои курсы</h2>
        <span>{{ courses.length }} всего</span>
      </div>

      <p v-if="loading" class="muted">Загрузка курсов...</p>
      <p v-else-if="error" class="error-message">{{ error }}</p>

      <section v-else-if="courses.length" class="course-list">
        <TeacherCourseCard
          v-for="course in courses"
          :key="course.id"
          :course="course"
          :loading-action="actionCourseId === course.id"
          @open="openCourse"
          @publish="publish"
          @unpublish="unpublish"
        />
      </section>

      <article v-else class="empty-panel">
        <h3>Курсов пока нет</h3>
        <p>Создайте первый курс, чтобы добавить темы, группы и расписание.</p>
        <button type="button" class="primary-button" @click="createCourse">
          Создать курс
        </button>
      </article>
    </section>
  </main>
</template>

<style scoped>
.teacher-page {
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  color: #1d2733;
  padding: 32px;
}

.page-container {
  width: min(1180px, 100%);
  margin: 0 auto;
}

.dashboard-header,
.section-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.dashboard-header {
  padding: 18px 0 24px;
}

.kicker,
.section-heading span,
.summary-card span,
.muted {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1 {
  color: #13202d;
  font-size: 38px;
  font-weight: 900;
  line-height: 1.08;
  margin: 6px 0;
}

.dashboard-header p,
.empty-panel p {
  color: #607080;
}

.summary-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 24px;
}

.summary-card,
.empty-panel {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.9);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
  padding: 18px;
}

.summary-card strong {
  display: block;
  color: #172331;
  font-size: 30px;
  font-weight: 900;
  line-height: 1.1;
  margin-top: 8px;
}

.course-list {
  display: grid;
  gap: 14px;
}

.empty-panel {
  display: grid;
  gap: 12px;
  margin-top: 14px;
}

.primary-button {
  width: fit-content;
  height: 42px;
  padding: 0 16px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 760px) {
  .teacher-page {
    padding: 20px;
  }

  .summary-grid {
    grid-template-columns: 1fr;
  }
}
</style>
