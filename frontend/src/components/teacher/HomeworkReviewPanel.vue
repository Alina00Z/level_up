<script setup>
import { computed, ref, watch } from 'vue'
import CodeEditor from '../common/CodeEditor.vue'
import {
  getHomeworkSubmissionStatusLabel,
  normalizeHomeworkSubmissionStatus,
} from '../../utils/statusLabels'
import { formatFullDateTime } from '../../utils/formatters'

const props = defineProps({
  homework: {
    type: Object,
    required: true,
  },
  rows: {
    type: Array,
    required: true,
  },
  selectedSubmission: {
    type: Object,
    default: null,
  },
  submissionAttempts: {
    type: Array,
    default: () => [],
  },
  offlineDrafts: {
    type: Object,
    required: true,
  },
  reviewDrafts: {
    type: Object,
    required: true,
  },
  savingHomeworkStudentId: {
    type: [String, Number],
    default: '',
  },
  reviewingSubmissionId: {
    type: [String, Number],
    default: '',
  },
})

const emit = defineEmits(['open-submission', 'save-offline', 'review-submission'])

const selectedOfflineStudentId = ref('')
const versionCompare = ref({
  leftId: '',
  rightId: '',
})

const selectedOfflineRow = computed(() => {
  if (!props.rows.length) return null

  return props.rows.find((row) => {
    const studentId = row.student?.id || row.groupStudent.studentId
    return String(studentId) === String(selectedOfflineStudentId.value)
  }) || props.rows[0]
})

const selectedReviewDraft = computed(() => {
  if (!props.selectedSubmission?.id) return null
  return props.reviewDrafts[props.selectedSubmission.id]
})

const selectedVersions = computed(() =>
  props.submissionAttempts
    .flatMap((attempt) =>
      (attempt.versions || []).map((version) => ({
        ...version,
        attemptNumber: attempt.attemptNumber,
      }))
    )
    .sort((first, second) => new Date(first.createdAt) - new Date(second.createdAt))
)

const leftVersion = computed(() =>
  selectedVersions.value.find((version) => String(version.id) === String(versionCompare.value.leftId)) || null
)

const rightVersion = computed(() =>
  selectedVersions.value.find((version) => String(version.id) === String(versionCompare.value.rightId)) || null
)

watch(
  () => props.rows,
  (rows) => {
    if (!rows.length) {
      selectedOfflineStudentId.value = ''
      return
    }

    const exists = rows.some((row) => {
      const studentId = row.student?.id || row.groupStudent.studentId
      return String(studentId) === String(selectedOfflineStudentId.value)
    })

    if (!exists) {
      const first = rows[0]
      selectedOfflineStudentId.value = String(first.student?.id || first.groupStudent.studentId)
    }
  },
  { immediate: true }
)

watch(
  selectedVersions,
  (versions) => {
    versionCompare.value = {
      leftId: versions[0]?.id || '',
      rightId: versions[versions.length - 1]?.id || '',
    }
  },
  { immediate: true }
)

function getStudentId(row) {
  return row.student?.id || row.groupStudent.studentId
}

function getHomeworkStatusClass(status) {
  return `homework-status homework-status-${normalizeHomeworkSubmissionStatus(status) || 'NotSubmitted'}`
}

function getPointsLabel(submission) {
  if (!submission || submission.pointsAwarded === null || submission.pointsAwarded === undefined) {
    return `0 / ${props.homework.maxPoints} XP`
  }

  return `${submission.pointsAwarded} / ${props.homework.maxPoints} XP`
}
</script>

<template>
  <section class="review-layout">
    <aside class="student-column">
      <div class="column-heading">
        <h3>Ученики</h3>
        <span>{{ rows.length }}</span>
      </div>

      <article v-if="!rows.length" class="empty-panel">
        В группе пока нет учеников.
      </article>

      <template v-else>
        <button
          v-for="row in rows"
          :key="row.groupStudent.id"
          type="button"
          :class="[
            'student-review-card',
            {
              active: homework.requiresSubmission
                ? selectedSubmission?.studentId === getStudentId(row)
                : String(getStudentId(row)) === String(selectedOfflineStudentId),
            },
          ]"
          @click="
            homework.requiresSubmission
              ? row.submission && emit('open-submission', row)
              : selectedOfflineStudentId = String(getStudentId(row))
          "
        >
          <strong>{{ row.student?.name }} {{ row.student?.surname }}</strong>
          <span :class="getHomeworkStatusClass(row.submission?.status)">
            {{ row.submission ? getHomeworkSubmissionStatusLabel(row.submission.status) : 'Не сдано' }}
          </span>
          <small>Попытка: {{ row.submission?.attemptNumber || 0 }}</small>
          <small>{{ getPointsLabel(row.submission) }}</small>
          <small v-if="row.submission?.submittedAt">
            {{ formatFullDateTime(row.submission.submittedAt) }}
          </small>
        </button>
      </template>
    </aside>

    <section class="work-column">
      <template v-if="!homework.requiresSubmission">
        <article v-if="selectedOfflineRow" class="work-panel">
          <div class="work-heading">
            <div>
              <span class="kicker">Очная проверка</span>
              <h3>{{ selectedOfflineRow.student?.name }} {{ selectedOfflineRow.student?.surname }}</h3>
            </div>
            <span :class="getHomeworkStatusClass(selectedOfflineRow.submission?.status)">
              {{
                selectedOfflineRow.submission
                  ? getHomeworkSubmissionStatusLabel(selectedOfflineRow.submission.status)
                  : 'Не сдано'
              }}
            </span>
          </div>

          <p class="assignment-text">{{ homework.studentText || 'Текст задания не добавлен.' }}</p>

          <div class="form-grid">
            <label>
              <span>Баллы</span>
              <input
                v-model.number="offlineDrafts[getStudentId(selectedOfflineRow)].pointsAwarded"
                type="number"
                min="0"
                :max="homework.maxPoints"
              />
            </label>
          </div>

          <label>
            <span>Комментарий преподавателя</span>
            <textarea
              v-model="offlineDrafts[getStudentId(selectedOfflineRow)].teacherComment"
              rows="6"
            ></textarea>
          </label>

          <button
            type="button"
            class="primary-button"
            :disabled="savingHomeworkStudentId === getStudentId(selectedOfflineRow)"
            @click="emit('save-offline', selectedOfflineRow)"
          >
            {{ selectedOfflineRow.submission ? 'Сохранить проверку' : 'Проверено' }}
          </button>
        </article>
      </template>

      <template v-else>
        <article v-if="!selectedSubmission" class="empty-panel">
          Выберите ученика слева, чтобы открыть работу.
        </article>

        <article v-else class="work-panel">
          <div class="work-heading">
            <div>
              <span class="kicker">Проверка</span>
              <h3>{{ selectedSubmission.student?.name }} {{ selectedSubmission.student?.surname }}</h3>
            </div>
            <span :class="getHomeworkStatusClass(selectedSubmission.status)">
              {{ getHomeworkSubmissionStatusLabel(selectedSubmission.status) }}
            </span>
          </div>

          <section class="answer-box">
            <span>Текст задания</span>
            <p>{{ homework.studentText || 'Текст задания не добавлен.' }}</p>
          </section>

          <section class="answer-box">
            <span>Текстовый ответ</span>
            <p>{{ selectedSubmission.answerText || 'Ответ пустой.' }}</p>
          </section>

          <section class="answer-box">
            <span>Код ученика</span>
            <CodeEditor
              :model-value="selectedSubmission.answerCode || 'Код не отправлен.'"
              :language="homework.codeLanguage || 'python'"
              readonly
              height="320px"
            />
          </section>

          <div v-if="submissionAttempts.length > 1" class="attempt-list">
            <h4>Попытки</h4>
            <article v-for="attempt in submissionAttempts" :key="attempt.id">
              <strong>Попытка {{ attempt.attemptNumber }}</strong>
              <span :class="getHomeworkStatusClass(attempt.status)">
                {{ getHomeworkSubmissionStatusLabel(attempt.status) }}
              </span>
              <small>{{ getPointsLabel(attempt) }}</small>
            </article>
          </div>

          <div v-if="selectedVersions.length" class="version-history">
            <h4>Версии кода</h4>
            <article v-for="version in selectedVersions" :key="version.id">
              <strong>Версия {{ version.versionNumber }}</strong>
              <small>Попытка {{ version.attemptNumber }} · {{ formatFullDateTime(version.createdAt) }}</small>
            </article>

            <div v-if="selectedVersions.length > 1" class="compare-panel">
              <div class="compare-selects">
                <label>
                  <span>Слева</span>
                  <select v-model="versionCompare.leftId">
                    <option v-for="version in selectedVersions" :key="version.id" :value="version.id">
                      Версия {{ version.versionNumber }}
                    </option>
                  </select>
                </label>
                <label>
                  <span>Справа</span>
                  <select v-model="versionCompare.rightId">
                    <option v-for="version in selectedVersions" :key="version.id" :value="version.id">
                      Версия {{ version.versionNumber }}
                    </option>
                  </select>
                </label>
              </div>

              <div class="version-compare">
                <section>
                  <span>Текст</span>
                  <pre>{{ leftVersion?.answerText || 'Текста нет.' }}</pre>
                  <CodeEditor
                    :model-value="leftVersion?.answerCode || 'Кода нет.'"
                    :language="homework.codeLanguage || 'python'"
                    readonly
                    height="240px"
                  />
                </section>
                <section>
                  <span>Текст</span>
                  <pre>{{ rightVersion?.answerText || 'Текста нет.' }}</pre>
                  <CodeEditor
                    :model-value="rightVersion?.answerCode || 'Кода нет.'"
                    :language="homework.codeLanguage || 'python'"
                    readonly
                    height="240px"
                  />
                </section>
              </div>
            </div>
          </div>

          <div v-if="selectedReviewDraft" class="review-form">
            <div class="form-grid">
              <label>
                <span>Баллы</span>
                <input
                  v-model.number="selectedReviewDraft.pointsAwarded"
                  type="number"
                  min="0"
                  :max="homework.maxPoints"
                />
              </label>
            </div>

            <label>
              <span>Комментарий преподавателя</span>
              <textarea v-model="selectedReviewDraft.teacherComment" rows="6"></textarea>
            </label>

            <button
              type="button"
              class="primary-button"
              :disabled="reviewingSubmissionId === selectedSubmission.id"
              @click="emit('review-submission')"
            >
              {{ reviewingSubmissionId === selectedSubmission.id ? 'Сохранение...' : 'Сохранить проверку' }}
            </button>
          </div>
        </article>
      </template>
    </section>
  </section>
</template>

<style scoped>
.review-layout {
  display: grid;
  grid-template-columns: minmax(260px, 0.34fr) minmax(0, 1fr);
  gap: 16px;
  align-items: start;
}

.student-column,
.work-column,
.work-panel,
.review-form,
.attempt-list,
.version-history,
.compare-panel {
  display: grid;
  gap: 12px;
}

.student-column,
.work-panel,
.empty-panel {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.student-column {
  position: sticky;
  top: 96px;
  max-height: calc(100vh - 128px);
  overflow: auto;
}

.column-heading,
.work-heading,
.attempt-list article,
.version-history > article {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.student-review-card {
  display: grid;
  gap: 6px;
  width: 100%;
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
  text-align: left;
  cursor: pointer;
}

.student-review-card.active {
  border-color: #245c55;
  background: #eef8f6;
  box-shadow: inset 3px 0 0 #245c55;
}

.student-review-card:disabled {
  cursor: default;
  opacity: 0.72;
}

.kicker,
small,
label span,
.answer-box span,
.assignment-text {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h3,
h4,
strong {
  color: #172331;
}

.answer-box {
  display: grid;
  gap: 8px;
}

.answer-box p {
  margin: 0;
  color: #172331;
  white-space: pre-wrap;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

label {
  display: grid;
  gap: 7px;
}

input,
textarea {
  width: 100%;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

input {
  height: 42px;
  padding: 0 11px;
}

textarea {
  min-height: 132px;
  padding: 10px 11px;
  resize: vertical;
}

select {
  width: 100%;
  height: 38px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
}

.compare-selects,
.version-compare {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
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
  min-height: 92px;
  max-height: 180px;
  overflow: auto;
  margin: 0;
  padding: 10px;
  border-radius: 8px;
  background: #f4f7f6;
  color: #172331;
  white-space: pre-wrap;
}

.homework-status {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 13px;
  font-weight: 850;
}

.homework-status-NotSubmitted {
  background: #eef6f4;
  color: #245c55;
}

.homework-status-Submitted {
  background: #e8f1ff;
  color: #245aa8;
}

.homework-status-Checked {
  background: #e8f7ed;
  color: #227047;
}

.homework-status-NeedsRevision {
  background: #fff4ce;
  color: #87620f;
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

@media (max-width: 980px) {
  .review-layout,
  .form-grid,
  .compare-selects,
  .version-compare {
    grid-template-columns: 1fr;
  }

  .student-column {
    position: static;
    max-height: none;
  }
}
</style>
