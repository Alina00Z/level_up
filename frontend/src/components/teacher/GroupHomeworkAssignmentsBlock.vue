<script setup>
import { onMounted, ref, watch } from 'vue'
import { RouterLink } from 'vue-router'
import {
  assignHomeworkToGroup,
  getAvailableGroupHomework,
  unassignHomeworkFromGroup,
  updateGroupHomeworkDueDate,
} from '../../api/homeworkApi'
import { formatDateTime } from '../../utils/formatters'

const props = defineProps({
  groupId: {
    type: [Number, String],
    required: true,
  },
  courseId: {
    type: [Number, String],
    required: true,
  },
})

const items = ref([])
const dueDateDrafts = ref({})
const loading = ref(false)
const savingId = ref('')
const error = ref('')

function toDatetimeLocal(value) {
  if (!value) return ''

  const date = new Date(value)
  const offset = date.getTimezoneOffset() * 60000
  return new Date(date.getTime() - offset).toISOString().slice(0, 16)
}

function setDrafts(homeworkItems) {
  dueDateDrafts.value = Object.fromEntries(
    homeworkItems.map((item) => [
      item.homeworkAssignmentId,
      toDatetimeLocal(item.dueDate),
    ])
  )
}

async function loadAvailableHomework() {
  if (!props.groupId) return

  loading.value = true
  error.value = ''

  try {
    items.value = await getAvailableGroupHomework(props.groupId) || []
    setDrafts(items.value)
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить домашние задания группы.'
  } finally {
    loading.value = false
  }
}

function getDraftIso(item) {
  const value = dueDateDrafts.value[item.homeworkAssignmentId]
  return value ? new Date(value).toISOString() : null
}

async function assignToGroup(item) {
  if (!dueDateDrafts.value[item.homeworkAssignmentId]) {
    error.value = 'Укажите срок сдачи.'
    return
  }

  savingId.value = `assign-${item.homeworkAssignmentId}`
  error.value = ''

  try {
    await assignHomeworkToGroup({
      groupId: Number(props.groupId),
      homeworkAssignmentId: Number(item.homeworkAssignmentId),
      dueDate: getDraftIso(item),
    })
    await loadAvailableHomework()
  } catch (err) {
    error.value = err.message || 'Не удалось назначить домашнее задание группе.'
  } finally {
    savingId.value = ''
  }
}

async function updateDueDate(item) {
  if (!item.groupHomeworkAssignmentId) return

  savingId.value = `due-${item.homeworkAssignmentId}`
  error.value = ''

  try {
    await updateGroupHomeworkDueDate(item.groupHomeworkAssignmentId, {
      dueDate: getDraftIso(item),
    })
    await loadAvailableHomework()
  } catch (err) {
    error.value = err.message || 'Не удалось изменить срок сдачи.'
  } finally {
    savingId.value = ''
  }
}

async function unassignFromGroup(item) {
  if (!item.groupHomeworkAssignmentId) return

  savingId.value = `unassign-${item.homeworkAssignmentId}`
  error.value = ''

  try {
    await unassignHomeworkFromGroup(item.groupHomeworkAssignmentId)
    await loadAvailableHomework()
  } catch (err) {
    error.value = err.message || 'Не удалось отменить назначение.'
  } finally {
    savingId.value = ''
  }
}

watch(() => props.groupId, loadAvailableHomework)
onMounted(loadAvailableHomework)
</script>

<template>
  <section class="homework-block">
    <div class="section-heading">
      <div>
        <span class="kicker">Курс</span>
        <h2>Домашние задания группы</h2>
      </div>
      <RouterLink class="primary-button" :to="`/teacher/courses/${courseId}?mode=content`">
        Создать ДЗ в курсе
      </RouterLink>
    </div>

    <p v-if="loading" class="muted">Загрузка домашних заданий...</p>
    <p v-if="error" class="error-message">{{ error }}</p>

    <article v-if="!loading && !items.length" class="empty-panel">
      Домашние задания в курсе пока не созданы.
    </article>

    <div v-else class="homework-list">
      <article v-for="item in items" :key="item.homeworkAssignmentId" class="homework-row">
        <div class="homework-info">
          <span class="topic-label">{{ item.topicTitle || 'Тема не указана' }}</span>
          <h3>{{ item.homeworkTitle }}</h3>
          <p>
            {{ item.maxPoints }} баллов ·
            {{ item.isRequired === false ? 'Необязательное' : 'Обязательное' }}
          </p>
          <strong :class="['assignment-state', { assigned: item.isAssigned }]">
            {{ item.isAssigned ? 'Назначено группе' : 'Не назначено' }}
          </strong>
          <small v-if="item.dueDate">Срок: {{ formatDateTime(item.dueDate) }}</small>
        </div>

        <div class="homework-actions">
          <label>
            <span>Срок сдачи</span>
            <input v-model="dueDateDrafts[item.homeworkAssignmentId]" type="datetime-local" />
          </label>

          <button
            v-if="!item.isAssigned"
            type="button"
            class="primary-button"
            :disabled="savingId === `assign-${item.homeworkAssignmentId}`"
            @click="assignToGroup(item)"
          >
            Назначить группе
          </button>

          <template v-else>
            <button
              type="button"
              class="secondary-button"
              :disabled="savingId === `due-${item.homeworkAssignmentId}`"
              @click="updateDueDate(item)"
            >
              Изменить срок
            </button>
            <button
              type="button"
              class="secondary-button danger-text"
              :disabled="savingId === `unassign-${item.homeworkAssignmentId}`"
              @click="unassignFromGroup(item)"
            >
              Отменить назначение
            </button>
          </template>

          <RouterLink
            class="secondary-button"
            :to="`/teacher/courses/${courseId}?topicId=${item.courseTopicId}&homeworkId=${item.homeworkAssignmentId}#homework`"
          >
            Редактировать ДЗ
          </RouterLink>
        </div>
      </article>
    </div>
  </section>
</template>

<style scoped>
.homework-block,
.homework-list,
.homework-info,
.homework-actions {
  display: grid;
  gap: 14px;
}

.homework-block,
.empty-panel,
.homework-row {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.section-heading,
.homework-row {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.homework-info {
  min-width: min(420px, 100%);
}

.homework-actions {
  min-width: min(320px, 100%);
}

.kicker,
.muted,
.topic-label,
p,
small,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.topic-label {
  color: #2f7c72;
}

h2,
h3 {
  color: #172331;
}

.assignment-state {
  color: #8a98a6;
  font-size: 13px;
}

.assignment-state.assigned {
  color: #1f7a55;
}

label {
  display: grid;
  gap: 7px;
}

input {
  width: 100%;
  height: 42px;
  padding: 0 11px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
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

.danger-text {
  color: #c44336;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.58;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}
</style>
