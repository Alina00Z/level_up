<script setup>
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { getPublicCourse } from '../../api/coursesApi'
import { getPublicGroupsByCourse } from '../../api/groupsApi'
import { getDifficultyLabel, getGroupStatusLabel, normalizeStatus } from '../../utils/statusLabels'
import { formatFullDate, formatTeacherName, getTeacherNames } from '../../utils/formatters'

const route = useRoute()
const course = ref(null)
const groups = ref([])
const loading = ref(false)
const error = ref('')

function getCourseTopics() {
  return course.value?.topics || []
}

function getTopicSubtopics(topic) {
  return topic?.subtopics || []
}

async function loadCourse() {
  loading.value = true
  error.value = ''

  try {
    const courseId = route.params.id
    const [courseData, groupData] = await Promise.all([
      getPublicCourse(courseId),
      getPublicGroupsByCourse(courseId),
    ])

    course.value = courseData
    groups.value = (groupData || []).filter((group) => normalizeStatus(group.status) !== 'Archived')
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курс.'
  } finally {
    loading.value = false
  }
}

onMounted(loadCourse)
</script>

<template>
  <main class="page-shell">
    <p v-if="loading" class="muted">Загрузка курса...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <template v-else-if="course">
      <section class="course-hero">
        <RouterLink class="secondary-button" to="/">Назад к курсам</RouterLink>
        <span class="course-label">{{ getDifficultyLabel(course.difficultyLevel) }}</span>
        <h1>{{ course.title }}</h1>
        <p>{{ course.description || 'Описание курса скоро появится.' }}</p>
      </section>

      <div class="content-grid">

        <section class="info-panel">
          <h2>Темы и подтемы</h2>
          <article v-if="!getCourseTopics().length" class="empty-panel">
            Темы пока не добавлены.
          </article>

          <div v-else class="topic-list">
            <article v-for="topic in getCourseTopics()" :key="topic.id" class="topic-card">
              <span class="course-label">
                Тема {{ topic.orderIndex || '' }}
                <template v-if="topic.basePoints !== null && topic.basePoints !== undefined">
                  · {{ topic.basePoints }} баллов
                </template>
              </span>
              <h3>{{ topic.title }}</h3>
              <p v-if="topic.description">{{ topic.description }}</p>

              <div v-if="getTopicSubtopics(topic).length" class="subtopic-list">
                <article v-for="subtopic in getTopicSubtopics(topic)" :key="subtopic.id" class="subtopic-card">
                  <span class="course-label">
                    Подтема {{ topic.orderIndex || '' }}.{{ subtopic.orderIndex || '' }}
                    <template v-if="subtopic.basePoints !== null && subtopic.basePoints !== undefined">
                      · {{ subtopic.basePoints }} баллов
                    </template>
                  </span>
                  <strong>{{ subtopic.title }}</strong>
                  <p v-if="subtopic.description">{{ subtopic.description }}</p>
                </article>
              </div>
            </article>
          </div>
        </section>

        <section class="info-panel">
          <h2>О курсе</h2>
          <dl>
            <div>
              <dt>Возраст</dt>
              <dd>{{ course.ageFrom }}-{{ course.ageTo }} лет</dd>
            </div>
            <div>
              <dt>Сложность</dt>
              <dd>{{ getDifficultyLabel(course.difficultyLevel) }}</dd>
            </div>
            <div>
              <dt>Статус</dt>
              <dd>{{ course.isPublished ? 'Опубликован' : 'Черновик' }}</dd>
            </div>
            <div>
              <dt>Преподаватели</dt>
              <dd>{{ getTeacherNames(course) }}</dd>
            </div>
          </dl>
        </section>

      </div>

      <section class="info-panel groups-panel">
        <div class="section-heading">
          <h2>Группы курса</h2>
          <span>{{ groups.length }} доступно</span>
        </div>

        <article v-if="!groups.length" class="empty-panel">
          Позже здесь появятся группы и расписание.
        </article>

        <div v-else class="group-list">
          <article v-for="group in groups" :key="group.id" class="group-card">
            <span class="course-label">{{ getGroupStatusLabel(group.status) }}</span>
            <h3>{{ group.name }}</h3>
            <p>
              Старт {{ formatFullDate(group.startDate) }} ·
              окончание {{ formatFullDate(group.endDate) }} ·
              {{ group.maxStudents }} мест
            </p>
            <small>
              {{ formatTeacherName(group.teacher) || 'Преподаватель не указан' }}
            </small>
          </article>
        </div>
      </section>
    </template>
  </main>
</template>

<style scoped>
.page-shell {
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  color: #1d2733;
  padding: 32px;
}

.course-hero,
.content-grid,
.groups-panel {
  width: min(1180px, 100%);
  margin: 0 auto;
}

.course-hero {
  display: grid;
  gap: 12px;
  padding: 24px 0;
}

h1 {
  color: #13202d;
  font-size: 44px;
  line-height: 1.08;
  margin: 0;
}

.content-grid {
  display: grid;
  grid-template-columns: 1.5fr 0.5fr;
  gap: 16px;
  align-items: start;
}

.info-panel,
.empty-panel,
.topic-card,
.group-card {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.88);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
  padding: 18px;
}

.course-label {
  color: #2f7c72;
  font-size: 13px;
  font-weight: 850;
}

.muted,
p,
dt {
  color: #607080;
}

dd {
  color: #263645;
  font-weight: 760;
}

.topic-list,
.subtopic-list,
.group-list {
  display: grid;
  gap: 12px;
}

.subtopic-list {
  margin-top: 12px;
  padding-left: 14px;
  border-left: 2px solid #dce6e2;
}

.subtopic-card {
  display: grid;
  gap: 4px;
}

.section-heading {
  display: flex;
  justify-content: space-between;
  gap: 12px;
}

.groups-panel {
  margin-top: 16px;
}

.secondary-button {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 40px;
  padding: 0 14px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font-weight: 750;
  text-decoration: none;
}

.error-message {
  width: min(1180px, 100%);
  margin: 0 auto;
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

small {
  color: #607080;
  font-weight: 750;
}

@media (max-width: 900px) {
  .content-grid {
    grid-template-columns: 1fr;
  }
}
</style>
