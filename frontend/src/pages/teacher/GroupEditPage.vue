<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import { getCourse, getCourseTeachers } from '../../api/coursesApi'
import {
  archiveGroup,
  closeEnrollment,
  completeGroup,
  getGroup,
  openEnrollment,
  startGroup,
  updateGroup,
} from '../../api/groupsApi'
import { getGroupStatusLabel, normalizeStatus } from '../../utils/statusLabels'

const route = useRoute()
const router = useRouter()

const group = ref(null)
const course = ref(null)
const courseTeachers = ref([])
const loading = ref(false)
const saving = ref(false)
const statusLoading = ref(false)
const error = ref('')
const statusError = ref('')

const form = ref({
  name: '',
  startDate: '',
  endDate: '',
  maxStudents: 12,
  teacherId: '',
})

const statusAction = computed(() => {
  const status = normalizeStatus(group.value?.status)

  if (status === 'Draft') {
    return {
      label: 'Открыть набор',
      handler: openEnrollment,
      disabled: !course.value?.isPublished,
      hint: 'Открыть набор можно только для опубликованного курса.',
    }
  }

  if (status === 'EnrollmentOpen') {
    return { label: 'Закрыть набор', handler: closeEnrollment }
  }

  if (status === 'EnrollmentClosed') {
    return { label: 'Начать обучение', handler: startGroup }
  }

  if (status === 'InProgress') {
    return { label: 'Завершить группу', handler: completeGroup }
  }

  if (status === 'Completed') {
    return { label: 'В архив', handler: archiveGroup }
  }

  return null
})

function toDateInput(value) {
  if (!value) return ''
  return new Date(value).toISOString().slice(0, 10)
}

function fillForm(nextGroup) {
  form.value = {
    name: nextGroup.name || '',
    startDate: toDateInput(nextGroup.startDate),
    endDate: toDateInput(nextGroup.endDate),
    maxStudents: nextGroup.maxStudents || 12,
    teacherId: nextGroup.teacherId || '',
  }
}

function validateGroup() {
  if (!form.value.name.trim()) {
    return 'Введите название группы.'
  }

  if (!form.value.startDate) {
    return 'Укажите дату начала.'
  }

  if (Number(form.value.maxStudents) <= 0) {
    return 'Количество мест должно быть больше 0.'
  }

  if (!form.value.teacherId) {
    return 'Выберите преподавателя группы.'
  }

  return ''
}

function buildPayload() {
  return {
    id: Number(route.params.id),
    courseId: Number(group.value.courseId),
    teacherId: Number(form.value.teacherId),
    name: form.value.name.trim(),
    startDate: form.value.startDate,
    endDate: form.value.endDate || null,
    status: group.value.status,
    maxStudents: Number(form.value.maxStudents),
  }
}

async function loadGroupEditor() {
  loading.value = true
  error.value = ''
  statusError.value = ''

  try {
    const groupData = await getGroup(route.params.id)
    const [courseData, teachersData] = await Promise.all([
      getCourse(groupData.courseId),
      getCourseTeachers(groupData.courseId),
    ])

    group.value = groupData
    course.value = courseData
    courseTeachers.value = teachersData || []
    fillForm(groupData)
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить группу.'
  } finally {
    loading.value = false
  }
}

async function submitGroup() {
  error.value = validateGroup()

  if (error.value) return

  saving.value = true

  try {
    await updateGroup(route.params.id, buildPayload())
    router.push(`/teacher/groups/${route.params.id}`)
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить группу.'
  } finally {
    saving.value = false
  }
}

async function runStatusAction() {
  if (!statusAction.value || statusAction.value.disabled) return

  statusLoading.value = true
  statusError.value = ''

  try {
    await statusAction.value.handler(route.params.id)
    await loadGroupEditor()
  } catch (err) {
    statusError.value = err.message || 'Не удалось изменить статус группы.'
  } finally {
    statusLoading.value = false
  }
}

onMounted(loadGroupEditor)
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <RouterLink class="secondary-button" :to="`/teacher/groups/${route.params.id}`">
        Отмена
      </RouterLink>

      <p v-if="loading" class="muted">Загрузка...</p>
      <p v-else-if="error && !group" class="error-message">{{ error }}</p>

      <form v-else-if="group" class="group-form info-panel" @submit.prevent="submitGroup">
        <Breadcrumbs
          :items="[
            { label: `${course?.title || group.course?.title || 'Курс'}`, to: `/teacher/courses/${group.courseId}` },
            { label: `${group.name}`, to: `/teacher/groups/${group.id}` },
            { label: 'Редактирование группы' },
          ]"
        />

        <label>
          <span>Название группы</span>
          <input v-model="form.name" type="text" />
        </label>

        <div class="form-grid">
          <label>
            <span>Дата начала</span>
            <input v-model="form.startDate" type="date" />
          </label>

          <label>
            <span>Дата окончания</span>
            <input v-model="form.endDate" type="date" />
          </label>
        </div>

        <div class="form-grid">
          <label>
            <span>Максимум учеников</span>
            <input v-model.number="form.maxStudents" type="number" min="1" />
          </label>

          <label>
            <span>Ответственный преподаватель</span>
            <select v-model="form.teacherId" :disabled="!courseTeachers.length">
              <option value="" disabled>Выберите преподавателя</option>
              <option v-for="teacher in courseTeachers" :key="teacher.id" :value="teacher.id">
                {{ teacher.name }} {{ teacher.surname }}
              </option>
            </select>
          </label>
        </div>

        <section class="status-panel">
          <div>
            <span class="kicker">Статус</span>
            <h2>{{ getGroupStatusLabel(group.status) }}</h2>
            <p v-if="statusAction?.disabled" class="muted">{{ statusAction.hint }}</p>
            <p v-else-if="!statusAction" class="muted">Для этого статуса нет доступных действий.</p>
          </div>

          <button
            v-if="statusAction"
            type="button"
            class="secondary-button"
            :disabled="statusLoading || statusAction.disabled"
            @click="runStatusAction"
          >
            {{ statusLoading ? 'Обновление...' : statusAction.label }}
          </button>
        </section>

        <p v-if="statusError" class="error-message">{{ statusError }}</p>
        <p v-if="error" class="error-message">{{ error }}</p>

        <div class="form-actions">
          <button type="submit" class="primary-button" :disabled="saving">
            {{ saving ? 'Сохранение...' : 'Сохранить изменения' }}
          </button>

          <RouterLink class="secondary-button" :to="`/teacher/groups/${route.params.id}`">
            Отмена
          </RouterLink>
        </div>
      </form>
    </section>
  </main>
</template>

<style scoped>
.group-form {
  display: grid;
  gap: 16px;
  width: min(820px, 100%);
  margin-top: 16px;
}

.page-heading,
.status-panel {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.status-panel {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
}

.kicker,
label span,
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
select {
  width: 100%;
  height: 42px;
  padding: 0 11px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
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

button:disabled,
select:disabled {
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

@media (max-width: 560px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
