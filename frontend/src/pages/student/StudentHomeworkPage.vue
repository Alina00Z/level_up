<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import CodeEditor from '../../components/common/CodeEditor.vue'
import { getCurrentUser } from '../../api/authApi'
import { getStudentHomeworkSubmissions, submitHomework } from '../../api/homeworkApi'
import {
  canSubmitHomework,
  getHomeworkAttempts,
  getHomeworkStateText,
  getLatestHomeworkSubmission,
  isHomeworkReadonly,
  loadStudentLearningData,
} from '../../api/studentLearningApi'
import {
  getHomeworkSubmissionStatusLabel,
  normalizeHomeworkSubmissionStatus,
} from '../../utils/statusLabels'
import { formatDateTime } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const route = useRoute()
const homeworkItems = ref([])
const homeworkAnswers = ref({})
const selectedHomeworkId = ref('')
const filter = ref('all')
const loading = ref(false)
const savingHomeworkId = ref('')
const error = ref('')
const message = ref('')

const filteredHomework = computed(() =>
  homeworkItems.value.filter((item) => {
    const latest = getLatestHomeworkSubmission(item)
    const status = normalizeHomeworkSubmissionStatus(latest?.status) || 'NotSubmitted'

    if (filter.value === 'all') return true
    if (filter.value === 'todo') return status === 'NotSubmitted'
    if (filter.value === 'submitted') return status === 'Submitted'
    if (filter.value === 'revision') return status === 'NeedsRevision'
    if (filter.value === 'checked') return status === 'Checked'

    return true
  })
)

const selectedHomework = computed(() =>
  homeworkItems.value.find((item) => String(item.assignment.id) === String(selectedHomeworkId.value)) ||
  filteredHomework.value[0] ||
  null
)

const filters = [
  { id: 'all', label: 'Все' },
  { id: 'todo', label: 'Нужно сдать' },
  { id: 'submitted', label: 'Ожидает проверки' },
  { id: 'revision', label: 'Нужно исправить' },
  { id: 'checked', label: 'Проверено' },
]

function initHomeworkAnswer(item) {
  const latest = getLatestHomeworkSubmission(item)

  homeworkAnswers.value[item.assignment.id] = {
    answerText: latest?.answerText || '',
    answerCode: latest?.answerCode || item.assignment.starterCode || '',
  }
}

function chooseInitialHomework() {
  const queryHomeworkId = route.query.homeworkId
  const fromQuery = queryHomeworkId
    ? homeworkItems.value.find((item) => String(item.assignment.id) === String(queryHomeworkId))
    : null

  if (fromQuery) {
    filter.value = 'all'
    selectedHomeworkId.value = fromQuery.assignment.id
    return
  }

  selectedHomeworkId.value = filteredHomework.value[0]?.assignment.id || homeworkItems.value[0]?.assignment.id || ''
}

async function loadHomework() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentLearningData(currentUser.value.id, currentUser.value)
    homeworkItems.value = data.homeworkItems

    for (const item of homeworkItems.value) {
      initHomeworkAnswer(item)
    }

    chooseInitialHomework()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить домашние задания.'
  } finally {
    loading.value = false
  }
}

async function sendHomework(item) {
  const draft = homeworkAnswers.value[item.assignment.id] || { answerText: '', answerCode: '' }
  const answerText = draft.answerText?.trim()
  const answerCode = draft.answerCode?.trim()

  error.value = ''
  message.value = ''

  if (!answerText && !answerCode) {
    error.value = 'Введите ответ на домашнее задание.'
    return
  }

  savingHomeworkId.value = item.assignment.id

  try {
    await submitHomework({
      homeworkAssignmentId: Number(item.assignment.id),
      answerText,
      answerCode,
    })

    const submissions = await getStudentHomeworkSubmissions(item.assignment.id, currentUser.value.id)
    item.submissions = submissions || []
    initHomeworkAnswer(item)
    message.value = 'Работа отправлена.'
  } catch (err) {
    error.value = err.message || 'Не удалось отправить домашнее задание.'
  } finally {
    savingHomeworkId.value = ''
  }
}

function selectHomework(item) {
  selectedHomeworkId.value = item.assignment.id
}

watch(
  () => route.query.homeworkId,
  () => {
    if (homeworkItems.value.length) {
      chooseInitialHomework()
    }
  }
)

onMounted(loadHomework)
</script>

<template>
  <main class="student-page">
    <p v-if="loading" class="muted">Загрузка домашних заданий...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>
    <p v-if="message" class="success-message">{{ message }}</p>

    <template v-if="!loading && !error">
      <nav class="filter-tabs" aria-label="Фильтр домашних заданий">
        <button
          v-for="item in filters"
          :key="item.id"
          type="button"
          :class="{ active: filter === item.id }"
          @click="filter = item.id"
        >
          {{ item.label }}
        </button>
      </nav>

      <article v-if="!homeworkItems.length" class="empty-panel">
        Домашних заданий пока нет.
      </article>

      <section v-else class="homework-layout">
        <aside class="homework-list">
          <button
            v-for="item in filteredHomework"
            :key="item.assignment.id"
            type="button"
            :class="['homework-card', { active: selectedHomework?.assignment.id === item.assignment.id }]"
            @click="selectHomework(item)"
          >
            <span class="status-pill">
              {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(item)?.status) }}
            </span>
            <strong>{{ item.assignment.title }}</strong>
            <small>
              {{ item.group?.course?.title || 'Курс' }} · {{ item.group?.name || 'Группа' }}
            </small>
            <small v-if="item.assignment.dueDate">Срок: {{ formatDateTime(item.assignment.dueDate) }}</small>
            <small>
              {{ getLatestHomeworkSubmission(item)?.pointsAwarded ?? 0 }} / {{ item.assignment.maxPoints }} XP
            </small>
          </button>

          <article v-if="!filteredHomework.length" class="empty-panel">
            Нет заданий в этом фильтре.
          </article>
        </aside>

        <section v-if="selectedHomework" class="homework-details">
          <div class="details-heading">
            <div>
              <span class="status-pill">
                {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(selectedHomework)?.status) }}
              </span>
              <h2>{{ selectedHomework.assignment.title }}</h2>
              <p>
                {{ selectedHomework.group?.course?.title || 'Курс' }} ·
                {{ selectedHomework.group?.name || 'Группа' }}
              </p>
            </div>
            <strong>{{ getLatestHomeworkSubmission(selectedHomework)?.pointsAwarded ?? 0 }} / {{ selectedHomework.assignment.maxPoints }} XP</strong>
          </div>

          <p>{{ selectedHomework.assignment.studentText || 'Описание задания пока не добавлено.' }}</p>
          <small v-if="selectedHomework.assignment.dueDate">
            Срок сдачи: {{ formatDateTime(selectedHomework.assignment.dueDate) }}
          </small>

          <article v-if="getLatestHomeworkSubmission(selectedHomework)" class="feedback-panel">
            <strong>
              Последняя попытка {{ getLatestHomeworkSubmission(selectedHomework).attemptNumber }} ·
              {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(selectedHomework).status) }}
            </strong>
            <p v-if="getHomeworkStateText(selectedHomework)">
              {{ getHomeworkStateText(selectedHomework) }}
            </p>
            <p v-if="getLatestHomeworkSubmission(selectedHomework).teacherComment">
              {{ getLatestHomeworkSubmission(selectedHomework).teacherComment }}
            </p>
          </article>

          <template v-if="selectedHomework.assignment.requiresSubmission">
            <form class="homework-submit" @submit.prevent="sendHomework(selectedHomework)">
              <label>
                <span>Текстовый ответ, если нужен</span>
                <textarea
                  v-model="homeworkAnswers[selectedHomework.assignment.id].answerText"
                  rows="4"
                  :readonly="isHomeworkReadonly(selectedHomework)"
                ></textarea>
              </label>

              <label
                v-if="
                  selectedHomework.assignment.codeLanguage ||
                  selectedHomework.assignment.starterCode ||
                  homeworkAnswers[selectedHomework.assignment.id]?.answerCode
                "
              >
                <span>Код</span>
                <small v-if="selectedHomework.assignment.codeLanguage">
                  Язык: {{ selectedHomework.assignment.codeLanguage }}
                </small>
                <CodeEditor
                  v-model="homeworkAnswers[selectedHomework.assignment.id].answerCode"
                  :language="selectedHomework.assignment.codeLanguage || 'python'"
                  :readonly="isHomeworkReadonly(selectedHomework)"
                  height="320px"
                />
              </label>

              <button
                v-if="canSubmitHomework(selectedHomework)"
                type="submit"
                class="primary-button"
                :disabled="savingHomeworkId === selectedHomework.assignment.id"
              >
                {{ savingHomeworkId === selectedHomework.assignment.id ? 'Отправка...' : 'Отправить ответ' }}
              </button>
            </form>
          </template>

          <p v-else class="muted">
            Задание проверяется очно преподавателем.
          </p>

          <div v-if="getHomeworkAttempts(selectedHomework).length > 1" class="attempt-list">
            <h3>История попыток</h3>
            <article v-for="attempt in getHomeworkAttempts(selectedHomework)" :key="attempt.id">
              <strong>
                Попытка {{ attempt.attemptNumber }} ·
                {{ getHomeworkSubmissionStatusLabel(attempt.status) }}
              </strong>
              <span v-if="attempt.pointsAwarded !== null && attempt.pointsAwarded !== undefined">
                {{ attempt.pointsAwarded }} / {{ selectedHomework.assignment.maxPoints }} XP
              </span>
              <small v-if="attempt.submittedAt">{{ formatDateTime(attempt.submittedAt) }}</small>
            </article>
          </div>
        </section>
      </section>
    </template>
  </main>
</template>

<style scoped>
.student-page,
.homework-list,
.homework-details,
.homework-submit,
.attempt-list {
  display: grid;
  gap: 16px;
}

.details-heading,
.attempt-list article {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.course-label,
.muted,
p,
small,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2,
h3,
strong {
  color: #172331;
}

.course-label {
  color: #2f7c72;
}

.filter-tabs {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  padding: 8px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.filter-tabs button {
  min-height: 38px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  background: transparent;
  color: #607080;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.filter-tabs button.active {
  background: #245c55;
  color: #ffffff;
}

.homework-layout {
  display: grid;
  grid-template-columns: minmax(260px, 0.34fr) minmax(0, 1fr);
  gap: 16px;
  align-items: start;
}

.homework-list,
.homework-details,
.empty-panel,
.feedback-panel {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.homework-list {
  position: sticky;
  top: 96px;
  align-self: start;
  max-height: calc(100vh - 120px);
  overflow-y: auto;
  overscroll-behavior: contain;
}

.homework-details {
  align-self: start;
  max-height: calc(100vh - 120px);
  overflow-y: auto;
  overscroll-behavior: contain;
}

.homework-card {
  display: grid;
  gap: 7px;
  width: 100%;
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
  text-align: left;
  cursor: pointer;
}

.homework-card.active {
  border-color: #245c55;
  background: #eef8f6;
  box-shadow: inset 3px 0 0 #245c55;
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

label {
  display: grid;
  gap: 7px;
}

textarea {
  width: 100%;
  min-height: 110px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  padding: 10px 11px;
  resize: vertical;
  font: inherit;
}

textarea[readonly] {
  background: #f4f7f6;
  color: #607080;
}

.primary-button {
  width: fit-content;
  min-height: 42px;
  padding: 0 14px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

.primary-button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.success-message {
  color: #227047;
  font-weight: 850;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 980px) {
  .homework-layout {
    grid-template-columns: 1fr;
  }

  .homework-list {
    position: static;
    max-height: none;
  }

  .homework-details {
    max-height: none;
    overflow: visible;
  }
}
</style>
