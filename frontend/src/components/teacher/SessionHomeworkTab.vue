<script setup>
import CodeEditor from '../common/CodeEditor.vue'
import HomeworkReviewPanel from './HomeworkReviewPanel.vue'

defineProps({
  homework: {
    type: Object,
    default: null,
  },
  homeworkForm: {
    type: Object,
    required: true,
  },
  codeLanguages: {
    type: Array,
    required: true,
  },
  homeworkRows: {
    type: Array,
    required: true,
  },
  offlineDrafts: {
    type: Object,
    required: true,
  },
  reviewDrafts: {
    type: Object,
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
  savingHomework: {
    type: Boolean,
    default: false,
  },
  savingHomeworkStudentId: {
    type: [String, Number],
    default: '',
  },
  reviewingSubmissionId: {
    type: [String, Number],
    default: '',
  },
  homeworkMessage: {
    type: String,
    default: '',
  },
  homeworkError: {
    type: String,
    default: '',
  },
})

const emit = defineEmits([
  'submit-assignment',
  'open-submission',
  'save-offline',
  'review-submission',
])
</script>

<template>
  <section class="homework-tab">
    <form class="assignment-form" @submit.prevent="emit('submit-assignment')">
      <div class="section-heading">
        <div>
          <span class="kicker">Задание</span>
          <h2>Домашнее задание</h2>
        </div>
        <button type="submit" class="primary-button" :disabled="savingHomework">
          {{ savingHomework ? 'Сохранение...' : homework?.id ? 'Сохранить задание' : 'Создать задание' }}
        </button>
      </div>

      <div class="form-grid">
        <label>
          <span>Название</span>
          <input v-model="homeworkForm.title" type="text" />
        </label>

        <label>
          <span>Максимум баллов</span>
          <input v-model.number="homeworkForm.maxPoints" type="number" min="0" />
        </label>
      </div>

      <div class="form-grid">
        <label>
          <span>Срок сдачи</span>
          <input v-model="homeworkForm.dueDate" type="datetime-local" />
        </label>

        <label class="checkbox-label">
          <input v-model="homeworkForm.requiresSubmission" type="checkbox" />
          <span>Ученик отправляет ответ через сайт</span>
        </label>
      </div>

      <label class="checkbox-label">
        <input v-model="homeworkForm.isRequired" type="checkbox" />
        <span>Обязательное для прохождения темы</span>
      </label>

      <div class="form-grid">
        <label>
          <span>Текст для преподавателя</span>
          <textarea v-model="homeworkForm.teacherText" rows="5"></textarea>
        </label>

        <label>
          <span>Текст для учеников</span>
          <textarea v-model="homeworkForm.studentText" rows="5"></textarea>
        </label>
      </div>

      <label>
        <span>Язык программирования</span>
        <select v-model="homeworkForm.codeLanguage">
          <option v-for="language in codeLanguages" :key="language.value" :value="language.value">
            {{ language.label }}
          </option>
        </select>
      </label>

      <label>
        <span>Стартовый код</span>
        <CodeEditor
          v-model="homeworkForm.starterCode"
          :language="homeworkForm.codeLanguage || 'python'"
          height="260px"
        />
      </label>

      <p v-if="homeworkMessage" class="success-message">{{ homeworkMessage }}</p>
      <p v-if="homeworkError" class="error-message">{{ homeworkError }}</p>
    </form>

    <article v-if="!homework?.id" class="empty-panel">
      Создайте домашнее задание, чтобы проверять работы учеников.
    </article>

    <HomeworkReviewPanel
      v-else
      :homework="homework"
      :rows="homeworkRows"
      :offline-drafts="offlineDrafts"
      :review-drafts="reviewDrafts"
      :selected-submission="selectedSubmission"
      :submission-attempts="submissionAttempts"
      :saving-homework-student-id="savingHomeworkStudentId"
      :reviewing-submission-id="reviewingSubmissionId"
      @open-submission="emit('open-submission', $event)"
      @save-offline="emit('save-offline', $event)"
      @review-submission="emit('review-submission')"
    />
  </section>
</template>

<style scoped>
.homework-tab,
.assignment-form {
  display: grid;
  gap: 16px;
}

.assignment-form,
.empty-panel {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.section-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.kicker,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2 {
  color: #172331;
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

.checkbox-label {
  display: flex;
  align-items: center;
  align-self: end;
  min-height: 42px;
}

.checkbox-label input {
  width: auto;
}

input,
select,
textarea {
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
  min-height: 110px;
  padding: 10px 11px;
  resize: vertical;
}

.primary-button {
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
  font-weight: 900;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 760px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
