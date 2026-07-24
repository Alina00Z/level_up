<script setup>
defineProps({
  topicDraft: {
    type: Object,
    default: null,
  },
  homeworkItems: {
    type: Array,
    default: () => [],
  },
  roadmapSections: {
    type: Array,
    default: () => [],
  },
  homeworkDraft: {
    type: Object,
    required: true,
  },
  highlightedHomeworkId: {
    type: [Number, String],
    default: '',
  },
  topicSaving: {
    type: Boolean,
    default: false,
  },
  homeworkSaving: {
    type: Boolean,
    default: false,
  },
  error: {
    type: String,
    default: '',
  },
})

const emit = defineEmits([
  'save-topic',
  'delete-topic',
  'edit-homework',
  'save-homework',
  'delete-homework',
  'reset-homework',
])
</script>

<template>
  <section class="topic-editor">
    <p v-if="error" class="error-message">{{ error }}</p>

    <article v-if="!topicDraft" class="empty-panel">
      <h2>Темы пока не добавлены.</h2>
      <slot name="empty-action"></slot>
    </article>

    <template v-else>
      <form class="editor-card" @submit.prevent="emit('save-topic')">
        <div class="section-heading">
          <div>
            <span class="kicker">Тема</span>
            <h1>{{ topicDraft.title || 'Новая тема' }}</h1>
          </div>
          <div class="actions">
            <button type="button" class="secondary-button" @click="emit('delete-topic')">
              Удалить
            </button>
            <button type="submit" class="primary-button" :disabled="topicSaving">
              {{ topicSaving ? 'Сохранение...' : 'Сохранить' }}
            </button>
          </div>
        </div>

        <label>
          <span>Название темы</span>
          <input v-model="topicDraft.title" type="text" />
        </label>

        <label>
          <span>Описание</span>
          <textarea v-model="topicDraft.description" rows="3"></textarea>
        </label>

        <div class="form-grid">
          <label>
            <span>Порядок</span>
            <input v-model.number="topicDraft.orderIndex" type="number" min="1" />
          </label>
          <label>
            <span>Баллы</span>
            <input v-model.number="topicDraft.basePoints" type="number" min="0" />
          </label>
          <label>
            <span>Правило прохождения</span>
            <select v-model.number="topicDraft.completionRule">
              <option :value="0">Вручную</option>
              <option :value="1">По посещаемости</option>
              <option :value="2">По домашнему заданию</option>
              <option :value="3">ДЗ и посещаемость</option>
            </select>
          </label>
          <label>
            <span>Этап roadmap</span>
            <select v-model="topicDraft.roadmapSectionId">
              <option value="">Без раздела</option>
              <option v-for="section in roadmapSections" :key="section.id" :value="section.id">
                {{ section.title }}
              </option>
            </select>
          </label>
        </div>

        <section class="nested-section">
          <h2>Урок</h2>
          <label>
            <span>Заметки учителя</span>
            <textarea v-model="topicDraft.lessonTeacherText" rows="7"></textarea>
          </label>
          <label>
            <span>Урок</span>
            <textarea v-model="topicDraft.lessonStudentText" rows="7"></textarea>
          </label>
        </section>
      </form>

      <section class="editor-card">
        <div class="section-heading">
          <h2>Домашние задания</h2>
          <span>{{ homeworkItems.length }}</span>
        </div>

        <div v-if="homeworkItems.length" class="homework-list">
          <article
            v-for="assignment in homeworkItems"
            :id="`teacher-homework-${assignment.id}`"
            :key="assignment.id"
            :class="[
              'homework-row',
              { highlighted: String(assignment.id) === String(highlightedHomeworkId) },
            ]"
          >
            <div>
              <strong>{{ assignment.title }}</strong>
              <p>{{ assignment.studentText || 'Текст для ученика не заполнен.' }}</p>
              <small>{{ assignment.maxPoints }} баллов · {{ assignment.requiresSubmission ? 'С отправкой' : 'Очно' }}</small>
            </div>
            <div class="actions">
              <button type="button" class="secondary-button" @click="emit('edit-homework', assignment)">
                Редактировать
              </button>
              <button type="button" class="secondary-button" @click="emit('delete-homework', assignment)">
                Удалить
              </button>
            </div>
          </article>
        </div>

        <form id="teacher-homework-form" class="homework-form" @submit.prevent="emit('save-homework')">
          <h3>{{ homeworkDraft.id ? 'Редактирование ДЗ' : 'Новое ДЗ' }}</h3>

          <label>
            <span>Название</span>
            <input v-model="homeworkDraft.title" type="text" />
          </label>

          <label>
            <span>Текст для преподавателя</span>
            <textarea v-model="homeworkDraft.teacherText" rows="4"></textarea>
          </label>

          <label>
            <span>Текст для ученика</span>
            <textarea v-model="homeworkDraft.studentText" rows="4"></textarea>
          </label>

          <div class="form-grid">
            <label>
              <span>MaxPoints</span>
              <input v-model.number="homeworkDraft.maxPoints" type="number" min="0" />
            </label>
            <label>
              <span>CodeLanguage</span>
              <input v-model="homeworkDraft.codeLanguage" type="text" placeholder="python" />
            </label>
            <label class="checkbox-label">
              <input v-model="homeworkDraft.requiresSubmission" type="checkbox" />
              <span>Нужно отправить</span>
            </label>
            <label class="checkbox-label">
              <input v-model="homeworkDraft.isRequired" type="checkbox" />
              <span>Обязательное</span>
            </label>
          </div>

          <label>
            <span>StarterCode</span>
            <textarea v-model="homeworkDraft.starterCode" rows="6"></textarea>
          </label>

          <div class="actions">
            <button type="button" class="secondary-button" @click="emit('reset-homework')">
              Очистить
            </button>
            <button type="submit" class="primary-button" :disabled="homeworkSaving || !homeworkDraft.title">
              {{ homeworkSaving ? 'Сохранение...' : 'Сохранить ДЗ' }}
            </button>
          </div>
        </form>
      </section>
    </template>
  </section>
</template>

<style scoped>
.topic-editor,
.editor-card,
.nested-section,
.homework-form,
.homework-list {
  display: grid;
  gap: 16px;
}

.editor-card,
.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.section-heading,
.actions,
.homework-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.homework-row.highlighted {
  border-color: #245c55;
  box-shadow: 0 0 0 3px rgba(36, 92, 85, 0.14);
}

.homework-row {
  align-items: flex-start;
  padding: 14px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

label {
  display: grid;
  gap: 7px;
}

label span,
.kicker,
small,
p,
.section-heading span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

input[type='text'],
input[type='number'],
select,
textarea {
  width: 100%;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
}

input[type='text'],
input[type='number'],
select {
  height: 42px;
  padding: 0 11px;
}

textarea {
  min-height: 96px;
  padding: 10px 11px;
  resize: vertical;
}

.checkbox-label {
  display: flex;
  min-height: 42px;
  align-items: center;
  gap: 8px;
}

h1,
h2,
h3,
strong {
  color: #172331;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 42px;
  padding: 0 14px;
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

@media (max-width: 900px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
