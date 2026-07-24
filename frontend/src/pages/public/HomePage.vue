<script setup>
import { onMounted, ref } from 'vue'
import PublicCourseCard from '../../components/public/PublicCourseCard.vue'
import { getPublicCourses } from '../../api/coursesApi'

const courses = ref([])
const loading = ref(false)
const error = ref('')

async function loadCourses() {
  loading.value = true
  error.value = ''

  try {
    courses.value = await getPublicCourses()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курсы.'
  } finally {
    loading.value = false
  }
}

function scrollToCourses() {
  document.getElementById('public-courses')?.scrollIntoView({ behavior: 'smooth' })
}

onMounted(loadCourses)
</script>

<template>
  <main class="public-page">
    <section class="public-hero">
      <div class="public-hero-content">
        <span class="hero-kicker">Level Up</span>
        <h1>Геймификация очного обучения</h1>
        <p>
          Система помогает ученикам видеть прогресс, уровни, достижения и группы,
          а преподавателям вести курсы, занятия и посещаемость.
        </p>

        <div class="hero-actions">
          <!-- <button type="button" class="primary-button" @click="scrollToCourses">
            Посмотреть курсы
          </button> -->
          <!-- <RouterLink class="secondary-button" to="/login">Войти</RouterLink> -->
          <!-- <RouterLink class="primary-button" to="/register">Регистрация</RouterLink> -->
        </div>
      </div>
    </section>

    <section id="public-courses" class="public-section">
      <div class="section-heading">
        <h2>Курсы</h2>
        <span>{{ courses.length }} доступно</span>
      </div>

      <p v-if="error" class="error-message">{{ error }}</p>
      <p v-else-if="loading" class="muted">Загрузка курсов...</p>

      <div v-else-if="courses.length" class="public-course-grid">
        <PublicCourseCard v-for="course in courses" :key="course.id" :course="course" />
      </div>

      <article v-else class="public-empty">
        <h3>Пока нет опубликованных курсов</h3>
        <p>Когда преподаватели опубликуют курсы, они появятся здесь.</p>
      </article>
    </section>
  </main>
</template>

<style scoped>
.public-page {
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  color: #1d2733;
  padding: 24px 32px 44px;
}

.public-hero,
.public-section {
  width: min(1180px, 100%);
  margin: 0 auto;
}

.public-hero {
  min-height: 360px;
  display: grid;
  align-items: center;
  padding: 42px 0 30px;
}

.public-hero-content {
  width: min(720px, 100%);
}

.hero-kicker {
  color: #2f7c72;
  font-size: 14px;
  font-weight: 850;
}

h1 {
  color: #13202d;
  font-size: 52px;
  font-weight: 900;
  line-height: 1.05;
  margin: 12px 0 18px;
}

.public-hero p,
.public-empty p,
.muted {
  color: #607080;
  line-height: 1.55;
}

.hero-actions,
.section-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
  margin-bottom: 8px;
}

.hero-actions {
  justify-content: flex-start;
}

.public-course-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.public-empty {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.88);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
  padding: 18px;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 44px;
  padding: 0 16px;
  border-radius: 8px;
  font-weight: 750;
  text-decoration: none;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.secondary-button {
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

button {
  cursor: pointer;
  font: inherit;
}

@media (max-width: 900px) {
  .public-course-grid {
    grid-template-columns: 1fr;
  }

  h1 {
    font-size: 38px;
  }
}
</style>
