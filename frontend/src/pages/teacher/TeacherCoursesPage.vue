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

async function loadCourses() {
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
  <main class="teacher-section">
    <header class="page-heading">
      <div>
        <h1>Мои курсы</h1>
      </div>

      <RouterLink class="primary-button" to="/teacher/courses/create">
        Создать курс
      </RouterLink>
    </header>

    <section class="summary-grid" aria-label="Сводка курсов">
      <article>
        <span>Курсы</span>
        <strong>{{ courses.length }}</strong>
      </article>
      <article>
        <span>Опубликовано</span>
        <strong>{{ courses.filter((course) => course.isPublished).length }}</strong>
      </article>
      <article>
        <span>Черновики</span>
        <strong>{{ courses.filter((course) => !course.isPublished).length }}</strong>
      </article>
    </section>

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
      <h2>Курсов пока нет</h2>
      <p>Создайте первый курс, чтобы добавить темы, группы и расписание.</p>
      <RouterLink class="primary-button" to="/teacher/courses/create">
        Создать курс
      </RouterLink>
    </article>
  </main>
</template>

<style scoped>
.teacher-section,
.course-list {
  display: grid;
  gap: 16px;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.kicker,
.muted,
.summary-grid span,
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

h2,
strong {
  color: #172331;
}

.summary-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.summary-grid article,
.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.9);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.summary-grid strong {
  display: block;
  font-size: 30px;
  margin-top: 8px;
}

.empty-panel {
  display: grid;
  gap: 12px;
}

.primary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: fit-content;
  min-height: 42px;
  padding: 0 16px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 750;
  text-decoration: none;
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
  .summary-grid {
    grid-template-columns: 1fr;
  }
}
</style>
