<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import { getCurrentUser } from '../../api/authApi'
import { getCourse, getCourseTeachers } from '../../api/coursesApi'
import { createGroup } from '../../api/groupsApi'
import { getGroupStatusLabel } from '../../utils/statusLabels'

const route = useRoute()
const router = useRouter()

const currentUser = ref(getCurrentUser())
const course = ref(null)
const courseTeachers = ref([])
const loading = ref(false)
const saving = ref(false)
const error = ref('')

const form = ref({
  name: '',
  startDate: '',
  endDate: '',
  maxStudents: 12,
  teacherId: '',
  status: 0,
})

const courseId = computed(() => route.query.courseId)

const statusOptions = computed(() => {
  const options = [{ value: 0, label: getGroupStatusLabel(0) }]

  if (course.value?.isPublished) {
    options.push({ value: 1, label: getGroupStatusLabel(1) })
  }

  return options
})

function getBackPath() {
  return courseId.value ? `/teacher/courses/${courseId.value}` : '/teacher/groups'
}

function setDefaultTeacher() {
  const currentTeacher = courseTeachers.value.find(
    (teacher) => Number(teacher.id) === Number(currentUser.value?.id)
  )

  form.value.teacherId = currentTeacher?.id || courseTeachers.value[0]?.id || ''
}

function validateGroup() {
  if (!courseId.value) {
    return 'Курс не выбран.'
  }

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

  if (![0, 1].includes(Number(form.value.status))) {
    return 'Недопустимый статус группы.'
  }

  if (!course.value?.isPublished && Number(form.value.status) === 1) {
    return 'Для неопубликованного курса можно создать только группу-черновик.'
  }

  return ''
}

function buildPayload() {
  return {
    courseId: Number(courseId.value),
    teacherId: Number(form.value.teacherId),
    name: form.value.name.trim(),
    startDate: form.value.startDate,
    endDate: form.value.endDate || null,
    status: Number(form.value.status),
    maxStudents: Number(form.value.maxStudents),
  }
}

async function loadPage() {
  if (!courseId.value) {
    error.value = 'Курс не выбран.'
    return
  }

  loading.value = true
  error.value = ''

  try {
    const [courseData, teachersData] = await Promise.all([
      getCourse(courseId.value),
      getCourseTeachers(courseId.value),
    ])

    course.value = courseData
    courseTeachers.value = teachersData || []

    if (!course.value?.isPublished) {
      form.value.status = 0
    }

    setDefaultTeacher()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить данные для создания группы.'
  } finally {
    loading.value = false
  }
}

async function submitGroup() {
  error.value = validateGroup()

  if (error.value) return

  saving.value = true

  try {
    await createGroup(buildPayload())
    router.push(`/teacher/courses/${courseId.value}`)
  } catch (err) {
    error.value = err.message || 'Не удалось создать группу.'
  } finally {
    saving.value = false
  }
}

watch(
  () => course.value?.isPublished,
  (isPublished) => {
    if (!isPublished && Number(form.value.status) === 1) {
      form.value.status = 0
    }
  }
)

onMounted(loadPage)
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <RouterLink class="secondary-button" :to="getBackPath()">Отмена</RouterLink>

      <p v-if="loading" class="muted">Загрузка...</p>

      <form v-else class="group-form info-panel" @submit.prevent="submitGroup">
        <Breadcrumbs
          :items="[
            { label: `${course?.title || 'Курс'}`, to: getBackPath() },
            { label: 'Создание группы' },
          ]"
        />

        <div>
          <p v-if="course" class="muted">
            Курс {{ course.isPublished ? 'опубликован' : 'черновик' }}
          </p>
        </div>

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
            <span>Статус</span>
            <select v-model.number="form.status">
              <option v-for="option in statusOptions" :key="option.value" :value="option.value">
                {{ option.label }}
              </option>
            </select>
          </label>
        </div>

        <label>
          <span>Ответственный преподаватель</span>
          <select v-model="form.teacherId" :disabled="!courseTeachers.length">
            <option value="" disabled>Выберите преподавателя</option>
            <option v-for="teacher in courseTeachers" :key="teacher.id" :value="teacher.id">
              {{ teacher.name }} {{ teacher.surname }}
            </option>
          </select>
        </label>

        <p v-if="!course?.isPublished" class="muted">
          Для неопубликованного курса можно создать только группу-черновик.
        </p>

        <p v-if="error" class="error-message">{{ error }}</p>

        <div class="form-actions">
          <button type="submit" class="primary-button" :disabled="saving">
            {{ saving ? 'Создание...' : 'Создать группу' }}
          </button>

          <RouterLink class="secondary-button" :to="getBackPath()">Отмена</RouterLink>
        </div>
      </form>
    </section>
  </main>
</template>

<style scoped>
.group-form {
  display: grid;
  gap: 16px;
  width: min(760px, 100%);
  margin-top: 16px;
}

.kicker,
label span,
.muted {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1 {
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
