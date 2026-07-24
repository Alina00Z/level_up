<script setup>
import { computed, ref } from 'vue'
import { useRouter } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import CourseTopicsEditor from '../../components/teacher/CourseTopicsEditor.vue'
import { createCourse } from '../../api/coursesApi'
import { createTopic } from '../../api/courseTopicsApi'
import { difficultyLabels } from '../../utils/statusLabels'

const router = useRouter()
const saving = ref(false)
const error = ref('')

const courseForm = ref({
  title: '',
  description: '',
  ageFrom: 8,
  ageTo: 16,
  difficultyLevel: 1,
})

const topics = ref([
  {
    title: '',
    description: '',
    orderIndex: 1,
    basePoints: 0,
    completionRule: 1,
    subtopics: [],
  },
])

const totalSubtopics = computed(() =>
  topics.value.reduce((sum, topic) => sum + topic.subtopics.length, 0)
)

function validateCourseBuilder() {
  if (!courseForm.value.title.trim()) {
    return 'Введите название курса.'
  }

  if (!courseForm.value.ageFrom || !courseForm.value.ageTo) {
    return 'Укажите возраст от и до.'
  }

  if (Number(courseForm.value.ageFrom) > Number(courseForm.value.ageTo)) {
    return 'Минимальный возраст не может быть больше максимального.'
  }

  if (Number(courseForm.value.difficultyLevel) < 1 || Number(courseForm.value.difficultyLevel) > 5) {
    return 'Сложность должна быть от 1 до 5.'
  }

  if (!topics.value.length) {
    return 'Добавьте хотя бы одну тему.'
  }

  const emptyTopicIndex = topics.value.findIndex((topic) => !topic.title.trim())

  if (emptyTopicIndex !== -1) {
    return `Заполните название темы ${emptyTopicIndex + 1}.`
  }

  for (const [topicIndex, topic] of topics.value.entries()) {
    const emptySubtopicIndex = topic.subtopics.findIndex((subtopic) => !subtopic.title.trim())

    if (emptySubtopicIndex !== -1) {
      return `Заполните название подтемы ${emptySubtopicIndex + 1} в теме ${topicIndex + 1}.`
    }
  }

  return ''
}

function buildCoursePayload() {
  return {
    title: courseForm.value.title.trim(),
    description: courseForm.value.description.trim() || null,
    ageFrom: Number(courseForm.value.ageFrom),
    ageTo: Number(courseForm.value.ageTo),
    difficultyLevel: Number(courseForm.value.difficultyLevel),
  }
}

function buildTopicPayload(courseId, topic, parentTopicId = null) {
  return {
    courseId,
    parentTopicId,
    title: topic.title.trim(),
    description: topic.description.trim() || null,
    orderIndex: Number(topic.orderIndex),
    basePoints: Number(topic.basePoints) || 0,
    completionRule: Number(topic.completionRule ?? 1),
  }
}

async function submitCourse() {
  error.value = validateCourseBuilder()

  if (error.value) return

  saving.value = true

  try {
    const course = await createCourse(buildCoursePayload())

    for (const topic of topics.value) {
      const createdTopic = await createTopic(buildTopicPayload(course.id, topic))

      for (const subtopic of topic.subtopics) {
        await createTopic(buildTopicPayload(course.id, subtopic, createdTopic.id))
      }
    }

    router.push(`/teacher/courses/${course.id}`)
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить курс.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <Breadcrumbs
        :items="[
          { label: 'Создание курса' },
        ]"
      />

      <RouterLink class="secondary-button" to="/teacher/courses">Назад</RouterLink>

      <form class="builder-form" @submit.prevent="submitCourse">
        <article class="info-panel builder-panel">

          <div class="course-form">
            <label>
              <span>Название</span>
              <input v-model="courseForm.title" type="text" />
            </label>

            <label>
              <span>Описание</span>
              <textarea v-model="courseForm.description" rows="4"></textarea>
            </label>

            <div class="form-grid">
              <label>
                <span>Возраст от</span>
                <input v-model.number="courseForm.ageFrom" type="number" min="1" max="100" />
              </label>

              <label>
                <span>Возраст до</span>
                <input v-model.number="courseForm.ageTo" type="number" min="1" max="100" />
              </label>
            </div>

            <label>
              <span>Сложность</span>
              <select v-model.number="courseForm.difficultyLevel">
                <option v-for="(label, value) in difficultyLabels" :key="value" :value="Number(value)">
                  {{ label }}
                </option>
              </select>
            </label>
          </div>
        </article>

        <article class="info-panel builder-panel">
          <CourseTopicsEditor v-model:topics="topics" />
        </article>

        <article class="info-panel builder-panel">
          <div>
            <span class="kicker">Проверка</span>
            <h2>Сохранение курса</h2>
          </div>

          <div class="review-grid">
            <div>
              <span>Курс</span>
              <strong>{{ courseForm.title || 'Название не указано' }}</strong>
            </div>
            <div>
              <span>Темы</span>
              <strong>{{ topics.length }}</strong>
            </div>
            <div>
              <span>Подтемы</span>
              <strong>{{ totalSubtopics }}</strong>
            </div>
            <div>
              <span>Статус</span>
              <strong>Черновик</strong>
            </div>
          </div>

          <p v-if="error" class="error-message">{{ error }}</p>

          <button type="submit" class="primary-button" :disabled="saving">
            {{ saving ? 'Сохранение...' : 'Сохранить курс' }}
          </button>
        </article>
      </form>
    </section>
  </main>
</template>

<style scoped>
.builder-form {
  display: grid;
  gap: 16px;
  width: min(920px, 100%);
  margin-top: 16px;
}

.builder-panel {
  display: grid;
  gap: 16px;
}

.course-form {
  display: grid;
  gap: 16px;
}

.kicker,
label span,
.review-grid span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1,
h2 {
  color: #13202d;
}

label {
  display: grid;
  gap: 7px;
}

input,
textarea,
select {
  width: 100%;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

input,
select {
  height: 42px;
  padding: 0 11px;
}

textarea {
  resize: vertical;
  min-height: 88px;
  padding: 10px 11px;
}

.form-grid,
.review-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.review-grid {
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.review-grid div {
  min-height: 82px;
  padding: 14px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
}

.review-grid strong {
  display: block;
  margin-top: 8px;
  color: #172331;
  font-size: 18px;
  font-weight: 850;
  overflow-wrap: anywhere;
}

.primary-button,
.secondary-button {
  width: fit-content;
  height: 42px;
  padding: 0 16px;
  border-radius: 8px;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
  text-decoration: none;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

@media (max-width: 760px) {
  .form-grid,
  .review-grid {
    grid-template-columns: 1fr;
  }
}
</style>
