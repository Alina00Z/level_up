<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import CourseTopicsEditor from '../../components/teacher/CourseTopicsEditor.vue'
import { getCourse, updateCourse } from '../../api/coursesApi'
import {
  createTopic,
  deleteTopic,
  getTopicsByCourse,
  updateTopic,
} from '../../api/courseTopicsApi'
import { difficultyLabels } from '../../utils/statusLabels'

const route = useRoute()
const router = useRouter()
const loading = ref(false)
const saving = ref(false)
const error = ref('')

const courseForm = ref({
  title: '',
  description: '',
  ageFrom: 8,
  ageTo: 16,
  difficultyLevel: 1,
})

const topics = ref([])
const courseTitle = ref('')
const originalTopicIds = ref(new Set())
const originalSubtopicIds = ref(new Set())
const originalSubtopicsByTopicId = ref(new Map())

const totalSubtopics = computed(() =>
  topics.value.reduce((sum, topic) => sum + (topic.subtopics || []).length, 0)
)

function normalizeTopic(topic) {
  return {
    id: topic.id,
    courseId: topic.courseId,
    parentTopicId: topic.parentTopicId ?? null,
    title: topic.title || '',
    description: topic.description || '',
    orderIndex: Number(topic.orderIndex) || 1,
    basePoints: Number(topic.basePoints) || 0,
    completionRule: Number(topic.completionRule ?? 1),
    subtopics: (topic.subtopics || []).map((subtopic) => ({
      id: subtopic.id,
      courseId: subtopic.courseId,
      parentTopicId: subtopic.parentTopicId ?? topic.id ?? null,
      title: subtopic.title || '',
      description: subtopic.description || '',
      orderIndex: Number(subtopic.orderIndex) || 1,
      basePoints: Number(subtopic.basePoints) || 0,
      completionRule: Number(subtopic.completionRule ?? 1),
    })),
  }
}

function rememberOriginalTopics(nextTopics) {
  const topicIds = new Set()
  const subtopicIds = new Set()
  const subtopicsByTopicId = new Map()

  for (const topic of nextTopics) {
    if (topic.id) {
      topicIds.add(Number(topic.id))
      subtopicsByTopicId.set(Number(topic.id), [])
    }

    for (const subtopic of topic.subtopics || []) {
      if (subtopic.id) {
        subtopicIds.add(Number(subtopic.id))

        if (topic.id) {
          subtopicsByTopicId.get(Number(topic.id))?.push(Number(subtopic.id))
        }
      }
    }
  }

  originalTopicIds.value = topicIds
  originalSubtopicIds.value = subtopicIds
  originalSubtopicsByTopicId.value = subtopicsByTopicId
}

function getCurrentTopicIds() {
  return new Set(topics.value.filter((topic) => topic.id).map((topic) => Number(topic.id)))
}

function getCurrentSubtopicIds() {
  return new Set(
    topics.value.flatMap((topic) =>
      (topic.subtopics || [])
        .filter((subtopic) => subtopic.id)
        .map((subtopic) => Number(subtopic.id))
    )
  )
}

function getDeletedTopicIds() {
  const currentTopicIds = getCurrentTopicIds()
  return [...originalTopicIds.value].filter((topicId) => !currentTopicIds.has(topicId))
}

function getDeletedSubtopicIds() {
  const currentSubtopicIds = getCurrentSubtopicIds()
  const deletedTopicIds = new Set(getDeletedTopicIds())
  const subtopicsFromDeletedTopics = [...deletedTopicIds].flatMap(
    (topicId) => originalSubtopicsByTopicId.value.get(topicId) || []
  )

  return [...new Set([
    ...[...originalSubtopicIds.value].filter((subtopicId) => !currentSubtopicIds.has(subtopicId)),
    ...subtopicsFromDeletedTopics,
  ])]
}

function validateCourseEditor() {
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

  for (const [topicIndex, topic] of topics.value.entries()) {
    if (!topic.title.trim()) {
      return `Заполните название темы ${topicIndex + 1}.`
    }

    if (Number(topic.basePoints) < 0) {
      return `Баллы темы ${topicIndex + 1} не могут быть меньше 0.`
    }

    for (const [subtopicIndex, subtopic] of (topic.subtopics || []).entries()) {
      if (!subtopic.title.trim()) {
        return `Заполните название подтемы ${subtopicIndex + 1} в теме ${topicIndex + 1}.`
      }

      if (Number(subtopic.basePoints) < 0) {
        return `Баллы подтемы ${subtopicIndex + 1} в теме ${topicIndex + 1} не могут быть меньше 0.`
      }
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
    courseId: Number(courseId),
    parentTopicId,
    title: topic.title.trim(),
    description: topic.description.trim() || null,
    orderIndex: Number(topic.orderIndex) || 1,
    basePoints: Number(topic.basePoints) || 0,
    completionRule: Number(topic.completionRule ?? 1),
  }
}

async function loadCourseEditor() {
  loading.value = true
  error.value = ''

  try {
    const courseId = route.params.id
    const [course, courseTopics] = await Promise.all([
      getCourse(courseId),
      getTopicsByCourse(courseId),
    ])

    courseForm.value = {
      title: course.title || '',
      description: course.description || '',
      ageFrom: course.ageFrom || 8,
      ageTo: course.ageTo || 16,
      difficultyLevel: course.difficultyLevel || 1,
    }
    courseTitle.value = course.title || 'Курс'

    const normalizedTopics = (courseTopics || []).map(normalizeTopic)
    topics.value = normalizedTopics
    rememberOriginalTopics(normalizedTopics)
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курс.'
  } finally {
    loading.value = false
  }
}

async function saveTopicTree(courseId) {
  const deletedSubtopicIds = getDeletedSubtopicIds()
  const deletedTopicIds = getDeletedTopicIds()

  for (const topic of topics.value) {
    let topicId = topic.id

    if (topicId) {
      await updateTopic(topicId, buildTopicPayload(courseId, topic))
    } else {
      const createdTopic = await createTopic(buildTopicPayload(courseId, topic))
      topicId = createdTopic.id
      topic.id = topicId
    }

    for (const subtopic of topic.subtopics || []) {
      if (subtopic.id) {
        await updateTopic(subtopic.id, buildTopicPayload(courseId, subtopic, topicId))
      } else {
        await createTopic(buildTopicPayload(courseId, subtopic, topicId))
      }
    }
  }

  for (const subtopicId of deletedSubtopicIds) {
    await deleteTopic(subtopicId)
  }

  for (const topicId of deletedTopicIds) {
    await deleteTopic(topicId)
  }
}

async function submitCourse() {
  error.value = validateCourseEditor()

  if (error.value) return

  saving.value = true

  try {
    const courseId = route.params.id

    await updateCourse(courseId, buildCoursePayload())
    await saveTopicTree(courseId)

    router.push(`/teacher/courses/${courseId}`)
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить изменения.'
  } finally {
    saving.value = false
  }
}

onMounted(loadCourseEditor)
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <Breadcrumbs
        :items="[
          { label: `${courseTitle || courseForm.title || 'Курс'}`, to: `/teacher/courses/${route.params.id}` },
          { label: 'Редактирование курса' },
        ]"
      />

      <RouterLink class="secondary-button" :to="`/teacher/courses/${route.params.id}`">
        Отмена
      </RouterLink>

      <p v-if="loading" class="muted">Загрузка...</p>

      <form v-else class="builder-form" @submit.prevent="submitCourse">
        <article class="info-panel builder-panel">
          <div>
          </div>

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
          <CourseTopicsEditor v-model:topics="topics" allow-empty />
        </article>

        <article class="info-panel builder-panel">
          <div>
            <span class="kicker">Проверка</span>
            <h2>Сохранение изменений</h2>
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
              <span>После сохранения</span>
              <strong>Вернёмся к курсу</strong>
            </div>
          </div>

          <p v-if="error" class="error-message">{{ error }}</p>

          <div class="form-actions">
            <button type="submit" class="primary-button" :disabled="saving">
              {{ saving ? 'Сохранение...' : 'Сохранить изменения' }}
            </button>

            <RouterLink class="secondary-button" :to="`/teacher/courses/${route.params.id}`">
              Отмена
            </RouterLink>
          </div>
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
.review-grid span,
.muted {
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

.form-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: fit-content;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 8px;
  font: inherit;
  font-weight: 750;
  text-decoration: none;
  cursor: pointer;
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

button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 760px) {
  .review-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 560px) {
  .form-grid,
  .review-grid {
    grid-template-columns: 1fr;
  }
}
</style>
