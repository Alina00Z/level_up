<template>
  <section id="homework" class="homework-section">
    <div>
      <span class="section-label">Домашнее задание</span>
    </div>

    <article v-if="!orderedHomework.length" class="empty-state">
      Домашнее задание для этой темы пока не назначено.
    </article>

    <p v-if="message" class="success-message">{{ message }}</p>
    <p v-if="error" class="error-message">{{ error }}</p>

    <article
      v-for="item in orderedHomework"
      :key="item.assignment.id"
      :class="[
        'homework-card',
        { highlighted: String(item.assignment.id) === String(highlightedHomeworkId) },
      ]"
    >
      <div class="homework-info">
        <div class="homework-heading">
          <span :class="getHomeworkStatusClass(item)">
            {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(item)?.status) }}
          </span>
          <span :class="['required-pill', { optional: item.assignment.isRequired === false }]">
            {{ item.assignment.isRequired === false ? 'Необязательное' : 'Обязательное' }}
          </span>
          <h3>{{ item.assignment.title }}</h3>
          <p>{{ item.assignment.studentText || 'Описание задания пока не добавлено.' }}</p>
        </div>

        <dl>
          <div>
            <dt>Баллы</dt>
            <dd>{{ item.assignment.maxPoints }} XP</dd>
          </div>
          <div>
            <dt>Срок</dt>
            <dd>{{ formatDateTime(item.assignment.dueDate) }}</dd>
          </div>
          <div v-if="getLatestHomeworkSubmission(item)">
            <dt>Последняя попытка</dt>
            <dd>{{ getLatestHomeworkSubmission(item).attemptNumber }}</dd>
          </div>
        </dl>

        <article v-if="getLatestHomeworkSubmission(item)" class="feedback-panel">
          <strong>{{ getHomeworkStateText(item) || 'Работа уже отправлялась.' }}</strong>
          <p v-if="getLatestHomeworkSubmission(item).pointsAwarded !== null && getLatestHomeworkSubmission(item).pointsAwarded !== undefined">
            {{ getLatestHomeworkSubmission(item).pointsAwarded }} / {{ item.assignment.maxPoints }} XP
          </p>
          <p v-if="getLatestHomeworkSubmission(item).teacherComment">
            {{ getLatestHomeworkSubmission(item).teacherComment }}
          </p>
        </article>
      </div>

      <div v-if="answers[item.assignment.id]" class="homework-answer">
        <template v-if="item.assignment.requiresSubmission">
          <label>
            <span>Текстовый ответ, если нужен</span>
            <textarea
              v-model="answers[item.assignment.id].answerText"
              rows="5"
              :readonly="isHomeworkReadonly(item)"
            ></textarea>
          </label>

          <label
            v-if="
              item.assignment.codeLanguage ||
              item.assignment.starterCode ||
              answers[item.assignment.id]?.answerCode
            "
          >
            <span>Код</span>
            <small v-if="item.assignment.codeLanguage">
              Язык: {{ item.assignment.codeLanguage }}
            </small>
            <CodeEditor
              v-model="answers[item.assignment.id].answerCode"
              :language="item.assignment.codeLanguage || 'python'"
              :readonly="isHomeworkReadonly(item)"
              height="320px"
            />
          </label>

          <div class="homework-actions">
            <button type="button" class="secondary-button" @click="goToChat(item)">
              Обсудить
            </button>
            <button
              v-if="canSubmitHomework(item)"
              type="button"
              class="primary-button"
              :disabled="savingHomeworkId === item.assignment.id"
              @click="sendHomework(item)"
            >
              {{ savingHomeworkId === item.assignment.id ? 'Отправка...' : 'Отправить' }}
            </button>
          </div>
        </template>

        <template v-else>
          <p class="muted">Задание проверяется очно преподавателем.</p>
          <button type="button" class="secondary-button" @click="goToChat(item)">
            Обсудить
          </button>
        </template>

        <!-- <div v-if="getHomeworkAttempts(item).length > 1" class="attempt-list">
          <h4>История попыток</h4>
          <article v-for="attempt in getHomeworkAttempts(item)" :key="attempt.id">
            <strong>
              Попытка {{ attempt.attemptNumber }} ·
              {{ getHomeworkSubmissionStatusLabel(attempt.status) }}
            </strong>
            <small v-if="attempt.submittedAt">{{ formatDateTime(attempt.submittedAt) }}</small>
          </article>
        </div> -->

        <div v-if="getSubmissionVersions(item).length" class="version-history">
          <article v-for="version in getSubmissionVersions(item)" :key="version.id" class="version-row">
            <strong>Версия {{ version.versionNumber }}</strong>
            <small>{{ formatDateTime(version.createdAt) }}</small>
          </article>

          <div v-if="getSubmissionVersions(item).length > 1" class="compare-panel">
            <div class="compare-selects">
              <label>
                <select v-model="getCompareDraft(item).leftId">
                  <option v-for="version in getSubmissionVersions(item)" :key="version.id" :value="version.id">
                    Версия {{ version.versionNumber }}
                  </option>
                </select>
              </label>
              <!-- <label>
                <span>Справа</span>
                <select v-model="getCompareDraft(item).rightId">
                  <option v-for="version in getSubmissionVersions(item)" :key="version.id" :value="version.id">
                    Версия {{ version.versionNumber }}
                  </option>
                </select>
              </label> -->
            </div>

            <div class="version-compare">
              <section>
                <pre>{{ findVersion(item, getCompareDraft(item).leftId)?.answerText || 'Текста нет.' }}</pre>
                <CodeEditor
                  :model-value="findVersion(item, getCompareDraft(item).leftId)?.answerCode || 'Кода нет.'"
                  :language="item.assignment.codeLanguage || 'python'"
                  readonly
                  height="220px"
                />
              </section>
              <!-- <section>
                <span>Текст</span>
                <pre>{{ findVersion(item, getCompareDraft(item).rightId)?.answerText || 'Текста нет.' }}</pre>
                <CodeEditor
                  :model-value="findVersion(item, getCompareDraft(item).rightId)?.answerCode || 'Кода нет.'"
                  :language="item.assignment.codeLanguage || 'python'"
                  readonly
                  height="220px"
                />
              </section> -->
            </div>
          </div>
        </div>
      </div>
      <p v-else class="muted">Подготовка формы ответа...</p>
    </article>
  </section>
</template>

<script setup>
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import CodeEditor from '../common/CodeEditor.vue'
import { getStudentHomeworkSubmissions, submitHomework } from '../../api/homeworkApi'
import { getCurrentUser } from '../../api/authApi'
import {
  canSubmitHomework,
  getHomeworkAttempts,
  getHomeworkStateText,
  getLatestHomeworkSubmission,
  isHomeworkReadonly,
} from '../../api/studentLearningApi'
import {
  getHomeworkSubmissionStatusLabel,
  normalizeHomeworkSubmissionStatus,
} from '../../utils/statusLabels'
import { formatDateTime } from '../../utils/formatters'

const props = defineProps({
  homeworkItems: {
    type: Array,
    default: () => [],
  },
  highlightedHomeworkId: {
    type: [Number, String],
    default: '',
  },
})

const emit = defineEmits(['submitted'])

const router = useRouter()
const currentUser = ref(getCurrentUser())
const answers = ref({})
const savingHomeworkId = ref('')
const message = ref('')
const error = ref('')
const compareDrafts = ref({})

const orderedHomework = computed(() =>
  [...props.homeworkItems].sort((first, second) => {
    if (String(first.assignment.id) === String(props.highlightedHomeworkId)) return -1
    if (String(second.assignment.id) === String(props.highlightedHomeworkId)) return 1

    return new Date(first.assignment.dueDate || 0) - new Date(second.assignment.dueDate || 0)
  })
)

function initAnswers() {
  const drafts = { ...answers.value }

  for (const item of props.homeworkItems) {
    const latest = getLatestHomeworkSubmission(item)

    drafts[item.assignment.id] = {
      answerText: latest?.answerText || drafts[item.assignment.id]?.answerText || '',
      answerCode: latest?.answerCode || drafts[item.assignment.id]?.answerCode || item.assignment.starterCode || '',
    }
  }

  answers.value = drafts
}

async function sendHomework(item) {
  const draft = answers.value[item.assignment.id] || { answerText: '', answerCode: '' }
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

    const submissions = await getStudentHomeworkSubmissions(
      item.assignment.id,
      currentUser.value.id
    )

    item.submissions = submissions || []
    initAnswers()
    message.value = 'Работа отправлена.'
    emit('submitted')
  } catch (err) {
    error.value = err.message || 'Не удалось отправить домашнее задание.'
  } finally {
    savingHomeworkId.value = ''
  }
}

function getHomeworkStatusClass(item) {
  const latest = getLatestHomeworkSubmission(item)
  return `status-pill status-${normalizeHomeworkSubmissionStatus(latest?.status) || 'NotSubmitted'}`
}

function getSubmissionVersions(item) {
  return getHomeworkAttempts(item)
    .flatMap((attempt) =>
      (attempt.versions || []).map((version) => ({
        ...version,
        attemptNumber: attempt.attemptNumber,
        status: attempt.status,
      }))
    )
    .sort((first, second) => new Date(first.createdAt) - new Date(second.createdAt))
}

function getCompareDraft(item) {
  const versions = getSubmissionVersions(item)
  const key = item.assignment.id

  if (!compareDrafts.value[key]) {
    compareDrafts.value[key] = {
      leftId: versions[0]?.id || '',
      rightId: versions[versions.length - 1]?.id || '',
    }
  }

  return compareDrafts.value[key]
}

function findVersion(item, versionId) {
  return getSubmissionVersions(item).find((version) => String(version.id) === String(versionId)) || null
}

function goToChat(item) {
  const homeworkId = item.assignment?.id;
  const groupId = item.group?.id; 

  if (!homeworkId || !groupId) {
    console.error("Не удалось найти homeworkId или groupId для открытия чата:", item);
    return;
  }

  // Переходим по красивому пути /chat/2/1
  router.push(`/chat/${homeworkId}/${groupId}`);
}







watch(() => props.homeworkItems, initAnswers, { immediate: true, deep: true })
</script>

<style scoped>
.homework-section,
.homework-info,
.homework-answer,
.homework-heading,
.attempt-list,
.version-history,
.compare-panel {
  display: grid;
  gap: 16px;
}

.homework-section {
  scroll-margin-top: 92px;
}

.section-label,
.muted,
p,
small,
dt,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2,
h3,
h4,
strong,
dd {
  color: #172331;
}

.empty-state,
.homework-card,
.feedback-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.empty-state {
  color: #334155;
  font-size: 14px;
  font-weight: 800;
  line-height: 1.5;
}

.homework-card {
  display: grid;
  grid-template-columns: minmax(0, 0.9fr) minmax(360px, 1.1fr);
  gap: 18px;
  align-items: start;
}

.homework-card.highlighted {
  border-color: #245c55;
  box-shadow: inset 4px 0 0 #245c55;
}

dl {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

dl div {
  padding: 12px;
  border-radius: 8px;
  background: #f5f8f7;
}

dt,
dd {
  margin: 0;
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

.status-Submitted {
  background: #eaf2ff;
  color: #2d5f9a;
}

.status-Checked {
  background: #e9f7ef;
  color: #24724d;
}

.status-NeedsRevision {
  background: #fff2db;
  color: #9a5a12;
}

.required-pill {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  min-height: 26px;
  padding: 0 9px;
  border-radius: 999px;
  background: #f1f5f9;
  color: #334155;
  font-size: 12px;
  font-weight: 850;
}

.required-pill.optional {
  background: #f7faf9;
  color: #607080;
}

label {
  display: grid;
  gap: 7px;
}

textarea {
  width: 100%;
  min-height: 118px;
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

.homework-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.primary-button,
.secondary-button,
.close-button {
  width: fit-content;
  min-height: 42px;
  padding: 0 14px;
  border-radius: 8px;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.primary-button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.secondary-button,
.close-button {
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
}

.attempt-list article {
  display: grid;
  gap: 4px;
  padding: 10px;
  border-radius: 8px;
  background: #f7faf9;
}

.version-row {
  display: grid;
  gap: 4px;
  padding: 10px;
  border-radius: 8px;
  background: #f7faf9;
}

select {
  min-height: 38px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  padding: 0 10px;
  background: #ffffff;
  color: #172331;
  font: inherit;
}

.version-compare section {
  display: grid;
  gap: 8px;
  min-width: 0;
}

.version-compare span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

pre {
  min-height: 90px;
  max-height: 180px;
  overflow: auto;
  margin: 0;
  padding: 10px;
  border-radius: 8px;
  background: #f4f7f6;
  color: #172331;
  white-space: pre-wrap;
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

@media (max-width: 1100px) {
  .homework-card {
    grid-template-columns: 1fr;
  }

  dl {
    grid-template-columns: 1fr;
  }

  .compare-selects,
  .version-compare {
    grid-template-columns: 1fr;
  }
}
</style>
