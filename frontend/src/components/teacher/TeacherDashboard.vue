<script setup>
import { computed, onMounted, ref } from 'vue'

const props = defineProps({
  currentUser: {
    type: Object,
    required: true,
  },
  apiFetch: {
    type: Function,
    required: true,
  },
})

const emit = defineEmits(['sign-out'])

const courses = ref([])
const loading = ref(false)
const saving = ref(false)
const error = ref('')
const viewMode = ref('list')
const editingCourseId = ref(null)
const deletedTopicIds = ref([])
const deletedSubtopicIds = ref([])
const selectedCourse = ref(null)
const selectedCourseTopics = ref([])
const courseGroups = ref([])
const selectedGroup = ref(null)
const groupStudents = ref([])
const students = ref([])
const selectedStudentId = ref('')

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
    subtopics: [],
  },
])

const groupForm = ref({
  name: '',
  teacherId: '',
  startDate: '',
  endDate: '',
  maxStudents: 12,
})

const difficultyLabels = {
  1: 'Очень легко',
  2: 'Легко',
  3: 'Средне',
  4: 'Сложно',
  5: 'Очень сложно',
}

const groupStatusLabels = {
  0: 'Группа готовится',
  1: 'Идёт набор',
  2: 'Набор закрыт',
  3: 'Обучение идёт',
  4: 'Группа завершена',
  5: 'В архиве',
  Draft: 'Группа готовится',
  EnrollmentOpen: 'Идёт набор',
  EnrollmentClosed: 'Набор закрыт',
  InProgress: 'Обучение идёт',
  Completed: 'Группа завершена',
  Archived: 'В архиве',
}

const groupStudentStatusLabels = {
  0: 'Активен',
  1: 'Приостановлен',
  2: 'Выбыл',
  Active: 'Активен',
  Suspended: 'Приостановлен',
  Left: 'Выбыл',
}

const publishedCourses = computed(() => courses.value.filter((course) => course.isPublished))
const totalSubtopics = computed(() =>
  topics.value.reduce((sum, topic) => sum + topic.subtopics.length, 0)
)
const isEditingCourse = computed(() => viewMode.value === 'editCourse')
const isEditingGroup = computed(() => viewMode.value === 'editGroup')
const isEnrollmentOpen = computed(() => normalizeStatus(selectedGroup.value?.status) === 'EnrollmentOpen')

function getCourseTeachers(course) {
  const teachers = []

  if (Array.isArray(course?.teachers)) {
    teachers.push(...course.teachers)
  }

  if (Array.isArray(course?.courseTeachers)) {
    teachers.push(
      ...course.courseTeachers
        .map((courseTeacher) => courseTeacher.teacher)
        .filter(Boolean)
    )
  }

  if (course?.teacher) {
    teachers.push(course.teacher)
  }

  const uniqueTeachers = new Map()

  for (const teacher of teachers) {
    const key = teacher.id || `${teacher.name}-${teacher.surname}-${teacher.phone}`

    if (!uniqueTeachers.has(key)) {
      uniqueTeachers.set(key, teacher)
    }
  }

  return Array.from(uniqueTeachers.values())
}

function formatTeacherName(teacher) {
  return [teacher?.name, teacher?.surname].filter(Boolean).join(' ').trim()
}

function getCourseTeacherNames(course) {
  const teacherNames = getCourseTeachers(course)
    .map(formatTeacherName)
    .filter(Boolean)

  return teacherNames.length ? teacherNames.join(', ') : 'Преподаватель не указан'
}

function getGroupTeacherName(group) {
  return formatTeacherName(group?.teacher) || 'Преподаватель не указан'
}

async function loadCourses() {
  loading.value = true
  error.value = ''

  try {
    const data = await props.apiFetch('/api/courses/my')
    courses.value = data || []
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить курсы.'
  } finally {
    loading.value = false
  }
}

async function openCourseDetails(course) {
  error.value = ''
  loading.value = true

  try {
    const [courseDetails, courseTopics, groups] = await Promise.all([
      props.apiFetch(`/api/courses/${course.id}`),
      props.apiFetch(`/api/coursetopics/course/${course.id}`),
      props.apiFetch('/api/groups'),
    ])

    selectedCourse.value = courseDetails
    selectedCourseTopics.value = courseTopics || []
    courseGroups.value = (groups || []).filter((group) => group.courseId === course.id)
    viewMode.value = 'courseDetails'
  } catch (err) {
    error.value = err.message || 'Не удалось открыть курс.'
  } finally {
    loading.value = false
  }
}

async function refreshSelectedCourse() {
  if (!selectedCourse.value) return

  const courseId = selectedCourse.value.id
  const [courseDetails, courseTopics, groups] = await Promise.all([
    props.apiFetch(`/api/courses/${courseId}`),
    props.apiFetch(`/api/coursetopics/course/${courseId}`),
    props.apiFetch('/api/groups'),
  ])

  selectedCourse.value = courseDetails
  selectedCourseTopics.value = courseTopics || []
  courseGroups.value = (groups || []).filter((group) => group.courseId === courseId)
}

function backToCourses() {
  error.value = ''
  selectedCourse.value = null
  selectedCourseTopics.value = []
  courseGroups.value = []
  selectedGroup.value = null
  groupStudents.value = []
  viewMode.value = 'list'
}

function backToCourse() {
  error.value = ''
  selectedGroup.value = null
  groupStudents.value = []
  students.value = []
  selectedStudentId.value = ''
  viewMode.value = 'courseDetails'
}

async function saveCourseWithTopics() {
  error.value = ''

  if (!courseForm.value.title.trim()) {
    error.value = 'Введите название курса.'
    return
  }

  if (courseForm.value.ageFrom > courseForm.value.ageTo) {
    error.value = 'Минимальный возраст не может быть больше максимального.'
    return
  }

  if (!topics.value.length) {
    error.value = 'Добавьте хотя бы одну тему.'
    return
  }

  const emptyTopicIndex = topics.value.findIndex((topic) => !topic.title.trim())

  if (emptyTopicIndex !== -1) {
    error.value = `Заполните название темы ${emptyTopicIndex + 1}.`
    return
  }

  for (const [topicIndex, topic] of topics.value.entries()) {
    const emptySubtopicIndex = topic.subtopics.findIndex((subtopic) => !subtopic.title.trim())

    if (emptySubtopicIndex !== -1) {
      error.value = `Заполните название подтемы ${emptySubtopicIndex + 1} в теме ${topicIndex + 1}.`
      return
    }
  }

  saving.value = true

  try {
    if (isEditingCourse.value) {
      await updateCourseWithTopics()
      return
    }

    const course = await props.apiFetch('/api/courses', {
      method: 'POST',
      body: JSON.stringify(buildCoursePayload()),
    })

    for (const topic of topics.value) {
      const createdTopic = await createTopic(course.id, topic, null)

      for (const subtopic of topic.subtopics) {
        await createTopic(course.id, subtopic, createdTopic.id)
      }
    }

    resetCourseBuilder()
    await loadCourses()
    viewMode.value = 'list'
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить курс.'
  } finally {
    saving.value = false
  }
}

async function updateCourseWithTopics() {
  const courseId = editingCourseId.value

  await props.apiFetch(`/api/courses/${courseId}`, {
    method: 'PUT',
    body: JSON.stringify(buildCoursePayload()),
  })

  for (const subtopicId of deletedSubtopicIds.value) {
    await props.apiFetch(`/api/coursetopics/${subtopicId}`, {
      method: 'DELETE',
    })
  }

  for (const topicId of deletedTopicIds.value) {
    await props.apiFetch(`/api/coursetopics/${topicId}`, {
      method: 'DELETE',
    })
  }

  for (const topic of topics.value) {
    const savedTopic = topic.id
      ? await updateTopic(topic.id, courseId, topic, null)
      : await createTopic(courseId, topic, null)

    for (const subtopic of topic.subtopics) {
      if (subtopic.id) {
        await updateTopic(subtopic.id, courseId, subtopic, savedTopic.id)
      } else {
        await createTopic(courseId, subtopic, savedTopic.id)
      }
    }
  }

  resetCourseBuilder()

  if (selectedCourse.value?.id === courseId) {
    await refreshSelectedCourse()
    viewMode.value = 'courseDetails'
  } else {
    await loadCourses()
    viewMode.value = 'list'
  }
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

function buildTopicPayload(courseId, topic, parentTopicId) {
  return {
    courseId,
    parentTopicId,
    title: topic.title.trim(),
    description: topic.description.trim() || null,
    orderIndex: Number(topic.orderIndex),
    basePoints: Number(topic.basePoints) || 0,
  }
}

async function createTopic(courseId, topic, parentTopicId) {
  return await props.apiFetch('/api/coursetopics', {
    method: 'POST',
    body: JSON.stringify(buildTopicPayload(courseId, topic, parentTopicId)),
  })
}

async function updateTopic(topicId, courseId, topic, parentTopicId) {
  await props.apiFetch(`/api/coursetopics/${topicId}`, {
    method: 'PUT',
    body: JSON.stringify(buildTopicPayload(courseId, topic, parentTopicId)),
  })

  return {
    id: topicId,
  }
}

async function publishCourse(courseId) {
  error.value = ''

  try {
    await props.apiFetch(`/api/courses/${courseId}/publish`, {
      method: 'PATCH',
    })

    await loadCourses()
    if (selectedCourse.value?.id === courseId) {
      await refreshSelectedCourse()
    }
  } catch (err) {
    error.value = err.message || 'Не удалось опубликовать курс.'
  }
}

async function openGroupDetails(group) {
  error.value = ''
  loading.value = true

  try {
    const [groupDetails, studentsInGroup] = await Promise.all([
      props.apiFetch(`/api/groups/${group.id}`),
      props.apiFetch(`/api/groupstudents/group/${group.id}`),
    ])

    selectedGroup.value = groupDetails
    groupStudents.value = studentsInGroup || []
    viewMode.value = 'groupDetails'
  } catch (err) {
    error.value = err.message || 'Не удалось открыть группу.'
  } finally {
    loading.value = false
  }
}

async function refreshSelectedGroup() {
  if (!selectedGroup.value) return

  const [groupDetails, studentsInGroup] = await Promise.all([
    props.apiFetch(`/api/groups/${selectedGroup.value.id}`),
    props.apiFetch(`/api/groupstudents/group/${selectedGroup.value.id}`),
  ])

  selectedGroup.value = groupDetails
  groupStudents.value = studentsInGroup || []
  await refreshSelectedCourse()
}

function resetGroupForm() {
  groupForm.value = {
    name: '',
    teacherId: props.currentUser.id,
    startDate: '',
    endDate: '',
    maxStudents: 12,
  }
}

function openCreateGroup() {
  error.value = ''
  resetGroupForm()

  const teacherIds = getCourseTeachers(selectedCourse.value).map((teacher) => Number(teacher.id))

  if (!teacherIds.includes(Number(groupForm.value.teacherId))) {
    groupForm.value.teacherId = teacherIds[0] || props.currentUser.id
  }

  viewMode.value = 'createGroup'
}

function openEditGroup() {
  if (!selectedGroup.value) return

  error.value = ''
  groupForm.value = {
    name: selectedGroup.value.name || '',
    teacherId: selectedGroup.value.teacherId || props.currentUser.id,
    startDate: formatDateInput(selectedGroup.value.startDate),
    endDate: formatDateInput(selectedGroup.value.endDate),
    maxStudents: selectedGroup.value.maxStudents || 12,
  }
  viewMode.value = 'editGroup'
}

async function saveGroup() {
  error.value = ''

  if (!groupForm.value.name.trim()) {
    error.value = 'Введите название группы.'
    return
  }

  if (!groupForm.value.startDate) {
    error.value = 'Укажите дату начала.'
    return
  }

  saving.value = true

  try {
    if (isEditingGroup.value) {
      await props.apiFetch(`/api/groups/${selectedGroup.value.id}`, {
        method: 'PUT',
        body: JSON.stringify(buildGroupPayload()),
      })

      await refreshSelectedGroup()
      viewMode.value = 'groupDetails'
    } else {
      const group = await props.apiFetch('/api/groups', {
        method: 'POST',
        body: JSON.stringify(buildGroupPayload()),
      })

      resetGroupForm()
      await refreshSelectedCourse()
      await openGroupDetails(group)
    }
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить группу.'
  } finally {
    saving.value = false
  }
}

function buildGroupPayload() {
  return {
    courseId: selectedCourse.value.id,
    teacherId: Number(groupForm.value.teacherId) || props.currentUser.id,
    name: groupForm.value.name.trim(),
    startDate: groupForm.value.startDate,
    endDate: groupForm.value.endDate || null,
    maxStudents: Number(groupForm.value.maxStudents),
  }
}

async function changeGroupStatus(action) {
  if (!selectedGroup.value) return

  error.value = ''

  try {
    await props.apiFetch(`/api/groups/${selectedGroup.value.id}/${action}`, {
      method: 'PATCH',
    })

    await refreshSelectedGroup()
  } catch (err) {
    error.value = err.message || 'Не удалось изменить статус группы.'
  }
}

async function openAddStudentToGroup() {
  if (!isEnrollmentOpen.value) return

  error.value = ''
  loading.value = true

  try {
    const data = await props.apiFetch('/api/students')
    const existingStudentIds = new Set(groupStudents.value.map((item) => item.studentId))
    students.value = (data || []).filter((student) => !existingStudentIds.has(student.id))
    selectedStudentId.value = students.value[0]?.id || ''
    viewMode.value = 'addStudentToGroup'
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить учеников.'
  } finally {
    loading.value = false
  }
}

async function addStudentToGroup() {
  error.value = ''

  if (!selectedStudentId.value) {
    error.value = 'Выберите ученика.'
    return
  }

  saving.value = true

  try {
    await props.apiFetch('/api/groupstudents', {
      method: 'POST',
      body: JSON.stringify({
        groupId: selectedGroup.value.id,
        studentId: Number(selectedStudentId.value),
      }),
    })

    await refreshSelectedGroup()
    viewMode.value = 'groupDetails'
  } catch (err) {
    error.value = err.message || 'Не удалось добавить ученика.'
  } finally {
    saving.value = false
  }
}

function createEmptyTopic(orderIndex) {
  return {
    id: null,
    title: '',
    description: '',
    orderIndex,
    basePoints: 0,
    subtopics: [],
  }
}

function createEmptySubtopic(orderIndex) {
  return {
    id: null,
    title: '',
    description: '',
    orderIndex,
    basePoints: 0,
  }
}

function resetCourseBuilder() {
  courseForm.value = {
    title: '',
    description: '',
    ageFrom: 8,
    ageTo: 16,
    difficultyLevel: 1,
  }

  topics.value = [createEmptyTopic(1)]
  editingCourseId.value = null
  deletedTopicIds.value = []
  deletedSubtopicIds.value = []
}

function addTopic() {
  topics.value.push(createEmptyTopic(topics.value.length + 1))
}

function removeTopic(index) {
  const [removedTopic] = topics.value.splice(index, 1)

  if (removedTopic?.id) {
    deletedTopicIds.value.push(removedTopic.id)
  }

  for (const subtopic of removedTopic?.subtopics || []) {
    if (subtopic.id) {
      deletedSubtopicIds.value.push(subtopic.id)
    }
  }

  recalculateTopicOrder()
}

function addSubtopic(topicIndex) {
  const topic = topics.value[topicIndex]
  topic.subtopics.push(createEmptySubtopic(topic.subtopics.length + 1))
}

function removeSubtopic(topicIndex, subtopicIndex) {
  const topic = topics.value[topicIndex]
  const [removedSubtopic] = topic.subtopics.splice(subtopicIndex, 1)

  if (removedSubtopic?.id) {
    deletedSubtopicIds.value.push(removedSubtopic.id)
  }

  recalculateSubtopicOrder(topic)
}

function recalculateTopicOrder() {
  topics.value.forEach((topic, index) => {
    topic.orderIndex = index + 1
  })
}

function recalculateSubtopicOrder(topic) {
  topic.subtopics.forEach((subtopic, index) => {
    subtopic.orderIndex = index + 1
  })
}

function openCreateCourse() {
  error.value = ''
  resetCourseBuilder()
  viewMode.value = 'createCourse'
}

async function openEditCourse(course) {
  error.value = ''
  loading.value = true

  try {
    editingCourseId.value = course.id
    courseForm.value = {
      title: course.title || '',
      description: course.description || '',
      ageFrom: course.ageFrom || 8,
      ageTo: course.ageTo || 16,
      difficultyLevel: course.difficultyLevel || 1,
    }

    const courseTopics = await props.apiFetch(`/api/coursetopics/course/${course.id}`)
    topics.value = courseTopics.length ? courseTopics.map(mapTopicForForm) : [createEmptyTopic(1)]
    deletedTopicIds.value = []
    deletedSubtopicIds.value = []
    viewMode.value = 'editCourse'
  } catch (err) {
    error.value = err.message || 'Не удалось открыть редактирование курса.'
  } finally {
    loading.value = false
  }
}

function mapTopicForForm(topic) {
  return {
    id: topic.id,
    title: topic.title || '',
    description: topic.description || '',
    orderIndex: topic.orderIndex || 1,
    basePoints: topic.basePoints || 0,
    subtopics: (topic.subtopics || []).map((subtopic) => ({
      id: subtopic.id,
      title: subtopic.title || '',
      description: subtopic.description || '',
      orderIndex: subtopic.orderIndex || 1,
      basePoints: subtopic.basePoints || 0,
    })),
  }
}

function normalizeStatus(status) {
  if (typeof status === 'number') {
    return {
      0: 'Draft',
      1: 'EnrollmentOpen',
      2: 'EnrollmentClosed',
      3: 'InProgress',
      4: 'Completed',
      5: 'Archived',
    }[status]
  }

  return status
}

function getGroupStatusLabel(status) {
  return groupStatusLabels[status] || groupStatusLabels[normalizeStatus(status)] || 'Статус не указан'
}

function getGroupStudentStatusLabel(status) {
  return groupStudentStatusLabels[status] || groupStudentStatusLabels[normalizeStatus(status)] || 'Статус не указан'
}

function getDifficultyLabel(value) {
  return difficultyLabels[value] || 'Не указана'
}

function formatDate(value) {
  if (!value) return '—'

  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(new Date(value))
}

function formatDateInput(value) {
  if (!value) return ''

  return new Date(value).toISOString().slice(0, 10)
}

function getGroupStatusAction(status) {
  const normalizedStatus = normalizeStatus(status)

  return {
    Draft: { label: 'Открыть набор', action: 'open-enrollment' },
    EnrollmentOpen: { label: 'Закрыть набор', action: 'close-enrollment' },
    EnrollmentClosed: { label: 'Начать обучение', action: 'start' },
    InProgress: { label: 'Завершить группу', action: 'complete' },
    Completed: { label: 'В архив', action: 'archive' },
  }[normalizedStatus]
}

function closeCreateCourse() {
  error.value = ''
  resetCourseBuilder()
  viewMode.value = selectedCourse.value ? 'courseDetails' : 'list'
}

onMounted(loadCourses)
</script>

<template>
  <section class="teacher-dashboard">
    <template v-if="viewMode === 'list'">
      <section class="profile-hero">
        <div class="profile-identity">
          <div class="avatar" aria-hidden="true">
            {{ currentUser.name?.[0] }}{{ currentUser.surname?.[0] }}
          </div>

          <div>
            <div class="teacher-state">
              <span class="state-dot"></span>
              Преподаватель
            </div>
            <h1>Кабинет преподавателя</h1>
            <p>
              {{ currentUser.name }} {{ currentUser.surname }} ·
              {{ currentUser.phone }} · {{ currentUser.email || 'Email не указан' }}
            </p>
          </div>
        </div>

        <div class="hero-actions">
          <div class="session-chip">
            <span>Преподаватель</span>
            <strong>{{ currentUser.name }} {{ currentUser.surname }}</strong>
          </div>
          <button type="button" class="secondary-button" @click="emit('sign-out')">Выйти</button>
        </div>
      </section>

      <section class="metrics-grid" aria-label="Показатели преподавателя">
        <article class="metric-card">
          <span>Курсы</span>
          <strong>{{ courses.length }}</strong>
          <small>всего создано</small>
        </article>

        <article class="metric-card">
          <span>Опубликовано</span>
          <strong>{{ publishedCourses.length }}</strong>
          <small>видны на витрине</small>
        </article>

        <article class="metric-card">
          <span>Черновики</span>
          <strong>{{ courses.length - publishedCourses.length }}</strong>
          <small>готовятся к запуску</small>
        </article>
      </section>

      <div class="dashboard-layout">
        <section class="main-column">
          <div class="section-heading">
            <h2>Мои курсы</h2>
            <div class="section-actions">
              <span>{{ courses.length }} всего</span>
              <button type="button" class="primary-button" @click="openCreateCourse">
                Создать курс
              </button>
            </div>
          </div>

          <p v-if="loading" class="muted">Загрузка...</p>
          <p v-if="error" class="error-message">{{ error }}</p>

          <div v-if="!loading && !courses.length" class="empty-panel">
            Курсов пока нет. Создайте первый курс.
          </div>

          <div v-else-if="!loading" class="course-list">
            <article
              v-for="course in courses"
              :key="course.id"
              class="course-row clickable-row"
              @click="openCourseDetails(course)"
            >
              <div>
                <span class="course-label">
                  {{ course.ageFrom }}-{{ course.ageTo }} лет ·
                  {{ difficultyLabels[course.difficultyLevel] || 'Сложность не указана' }}
                </span>
                <h3>{{ course.title }}</h3>
                <p>{{ course.description || 'Описание не указано' }}</p>
                <small>{{ getCourseTeacherNames(course) }}</small>
                <small>{{ course.groups?.length || 0 }} групп</small>
              </div>

              <div class="course-actions">
                <span :class="['status-pill', course.isPublished ? 'status-published' : 'status-draft']">
                  {{ course.isPublished ? 'Опубликован' : 'Черновик' }}
                </span>

                <button type="button" class="secondary-button" @click.stop="openEditCourse(course)">
                  Редактировать
                </button>

                <button
                  v-if="!course.isPublished"
                  type="button"
                  class="secondary-button"
                  @click.stop="publishCourse(course.id)"
                >
                  Опубликовать
                </button>
              </div>
            </article>
          </div>
        </section>

        <aside class="side-column">
          <section class="info-panel">
            <h2>Данные преподавателя</h2>
            <dl>
              <div>
                <dt>Имя</dt>
                <dd>{{ currentUser.name }} {{ currentUser.surname }}</dd>
              </div>
              <div>
                <dt>Телефон</dt>
                <dd>{{ currentUser.phone }}</dd>
              </div>
              <div>
                <dt>Email</dt>
                <dd>{{ currentUser.email || 'Не указан' }}</dd>
              </div>
            </dl>
          </section>
        </aside>
      </div>
    </template>

    <template v-else-if="viewMode === 'courseDetails' && selectedCourse">
      <section class="profile-hero">
        <div class="profile-identity">
          <div class="avatar" aria-hidden="true">К</div>
          <div>
            <div class="teacher-state">
              <span class="state-dot"></span>
              Курс
            </div>
            <h1>{{ selectedCourse.title }}</h1>
            <p>
              {{ selectedCourse.ageFrom }}-{{ selectedCourse.ageTo }} лет ·
              {{ getDifficultyLabel(selectedCourse.difficultyLevel) }} ·
              {{ selectedCourse.isPublished ? 'Опубликован' : 'Черновик' }}
            </p>
          </div>
        </div>

        <div class="hero-actions">
          <button type="button" class="secondary-button" @click="backToCourses">
            Назад к курсам
          </button>
          <button type="button" class="secondary-button" @click="openEditCourse(selectedCourse)">
            Редактировать курс
          </button>
          <button type="button" class="primary-button" @click="openCreateGroup">
            Создать группу
          </button>
        </div>
      </section>

      <div class="dashboard-layout">
        <section class="main-column">
          <article class="info-panel">
            <h2>Информация о курсе</h2>
            <p class="muted">{{ selectedCourse.description || 'Описание не указано' }}</p>
            <dl>
              <div>
                <dt>Преподаватели</dt>
                <dd>{{ getCourseTeacherNames(selectedCourse) }}</dd>
              </div>
            </dl>
          </article>

          <article class="info-panel">
            <div class="section-heading">
              <h2>Темы и подтемы</h2>
              <span>{{ selectedCourseTopics.length }} тем</span>
            </div>

            <div class="topic-list">
              <article v-if="!selectedCourseTopics.length" class="empty-panel">
                Темы пока не добавлены.
              </article>

              <article v-for="topic in selectedCourseTopics" :key="topic.id" class="topic-card">
                <div>
                  <span class="course-label">
                    Тема {{ topic.orderIndex }} · {{ topic.basePoints }} баллов
                  </span>
                  <h3>{{ topic.title }}</h3>
                  <p v-if="topic.description" class="muted">{{ topic.description }}</p>
                </div>

                <div v-if="topic.subtopics?.length" class="subtopic-list">
                  <article v-for="subtopic in topic.subtopics" :key="subtopic.id" class="subtopic-card">
                    <span class="course-label">
                      Подтема {{ topic.orderIndex }}.{{ subtopic.orderIndex }} ·
                      {{ subtopic.basePoints }} баллов
                    </span>
                    <strong>{{ subtopic.title }}</strong>
                    <p v-if="subtopic.description" class="muted">{{ subtopic.description }}</p>
                  </article>
                </div>
              </article>
            </div>
          </article>
        </section>

        <aside class="side-column">
          <section class="info-panel">
            <div class="section-heading">
              <h2>Группы курса</h2>
              <span>{{ courseGroups.length }}</span>
            </div>

            <div class="course-list">
              <article v-if="!courseGroups.length" class="empty-panel">
                Групп пока нет.
              </article>

              <article
                v-for="group in courseGroups"
                :key="group.id"
                class="group-card"
                @click="openGroupDetails(group)"
              >
                <span class="course-label">{{ getGroupStatusLabel(group.status) }}</span>
                <h3>{{ group.name }}</h3>
                <p>{{ formatDate(group.startDate) }} · {{ group.maxStudents }} мест</p>
              </article>
            </div>
          </section>
        </aside>
      </div>
    </template>

    <template v-else-if="viewMode === 'groupDetails' && selectedGroup">
      <section class="profile-hero">
        <div class="profile-identity">
          <div class="avatar" aria-hidden="true">Г</div>
          <div>
            <div class="teacher-state">
              <span class="state-dot"></span>
              {{ getGroupStatusLabel(selectedGroup.status) }}
            </div>
            <h1>{{ selectedGroup.name }}</h1>
            <p>{{ selectedCourse?.title || selectedGroup.course?.title }} · {{ selectedGroup.maxStudents }} мест</p>
          </div>
        </div>

        <div class="hero-actions">
          <button type="button" class="secondary-button" @click="backToCourse">Назад к курсу</button>
          <button type="button" class="secondary-button" @click="openEditGroup">Редактировать группу</button>
          <button
            v-if="isEnrollmentOpen"
            type="button"
            class="primary-button"
            @click="openAddStudentToGroup"
          >
            Добавить ученика
          </button>
        </div>
      </section>

      <div class="dashboard-layout">
        <section class="main-column">
          <article class="info-panel">
            <h2>Ученики группы</h2>
            <p v-if="!isEnrollmentOpen" class="muted">
              Добавлять учеников можно только при открытом наборе.
            </p>

            <div class="student-list">
              <article v-if="!groupStudents.length" class="empty-panel">
                Ученики пока не добавлены.
              </article>

              <article v-for="item in groupStudents" :key="item.id" class="student-row">
                <div>
                  <h3>{{ item.student?.name }} {{ item.student?.surname }}</h3>
                  <p>
                    {{ item.student?.phone }}
                    <span v-if="item.student?.email"> · {{ item.student.email }}</span>
                  </p>
                </div>
                <div class="course-actions">
                  <span class="status-pill status-draft">{{ getGroupStudentStatusLabel(item.status) }}</span>
                  <small>{{ formatDate(item.joinedAt) }}</small>
                </div>
              </article>
            </div>
          </article>
        </section>

        <aside class="side-column">
          <section class="info-panel">
            <h2>Данные группы</h2>
            <dl>
              <div>
                <dt>Курс</dt>
                <dd>{{ selectedCourse?.title || selectedGroup.course?.title }}</dd>
              </div>
              <div>
                <dt>Преподаватель</dt>
                <dd>{{ getGroupTeacherName(selectedGroup) }}</dd>
              </div>
              <div>
                <dt>Начало</dt>
                <dd>{{ formatDate(selectedGroup.startDate) }}</dd>
              </div>
              <div>
                <dt>Окончание</dt>
                <dd>{{ formatDate(selectedGroup.endDate) }}</dd>
              </div>
              <div>
                <dt>Максимум учеников</dt>
                <dd>{{ selectedGroup.maxStudents }}</dd>
              </div>
            </dl>
          </section>

          <section class="info-panel">
            <h2>Действия</h2>
            <div class="action-list">
              <button
                v-if="getGroupStatusAction(selectedGroup.status)"
                type="button"
                class="primary-button"
                @click="changeGroupStatus(getGroupStatusAction(selectedGroup.status).action)"
              >
                {{ getGroupStatusAction(selectedGroup.status).label }}
              </button>
            </div>
          </section>
        </aside>
      </div>
    </template>

    <section v-else-if="viewMode === 'createGroup' || viewMode === 'editGroup'" class="create-screen">
      <div class="section-heading">
        <div>
          <span>{{ isEditingGroup ? 'Редактирование группы' : 'Новая группа' }}</span>
          <h1>{{ isEditingGroup ? 'Редактировать группу' : 'Создать группу' }}</h1>
        </div>
        <button type="button" class="secondary-button" @click="isEditingGroup ? viewMode = 'groupDetails' : viewMode = 'courseDetails'">
          Назад
        </button>
      </div>

      <article class="info-panel builder-panel">
        <form class="course-form" @submit.prevent="saveGroup">
          <label>
            <span>Название</span>
            <input v-model="groupForm.name" type="text" />
          </label>

          <label v-if="!isEditingGroup">
            <span>Преподаватель группы</span>
            <select v-model="groupForm.teacherId">
              <option
                v-for="teacher in getCourseTeachers(selectedCourse)"
                :key="teacher.id"
                :value="teacher.id"
              >
                {{ formatTeacherName(teacher) }}
              </option>
            </select>
          </label>

          <div class="form-grid">
            <label>
              <span>Дата начала</span>
              <input v-model="groupForm.startDate" type="date" />
            </label>

            <label>
              <span>Дата окончания</span>
              <input v-model="groupForm.endDate" type="date" />
            </label>
          </div>

          <label>
            <span>Максимум учеников</span>
            <input v-model.number="groupForm.maxStudents" type="number" min="1" />
          </label>

          <p v-if="error" class="error-message">{{ error }}</p>

          <div class="form-actions">
            <button type="submit" class="primary-button" :disabled="saving">
              {{ saving ? 'Сохранение...' : 'Сохранить группу' }}
            </button>
          </div>
        </form>
      </article>
    </section>

    <section v-else-if="viewMode === 'addStudentToGroup' && selectedGroup" class="create-screen">
      <div class="section-heading">
        <div>
          <span>{{ selectedGroup.name }}</span>
          <h1>Добавить ученика</h1>
        </div>
        <button type="button" class="secondary-button" @click="viewMode = 'groupDetails'">Назад</button>
      </div>

      <article class="info-panel builder-panel">
        <form class="course-form" @submit.prevent="addStudentToGroup">
          <label>
            <span>Ученик</span>
            <select v-model="selectedStudentId">
              <option value="" disabled>Выберите ученика</option>
              <option v-for="student in students" :key="student.id" :value="student.id">
                {{ student.name }} {{ student.surname }} · {{ student.phone }}
              </option>
            </select>
          </label>

          <p v-if="!students.length" class="muted">Нет доступных учеников для добавления.</p>
          <p v-if="error" class="error-message">{{ error }}</p>

          <div class="form-actions">
            <button type="submit" class="primary-button" :disabled="saving || !students.length">
              {{ saving ? 'Добавление...' : 'Добавить ученика' }}
            </button>
          </div>
        </form>
      </article>
    </section>

    <section v-else-if="viewMode === 'createCourse' || viewMode === 'editCourse'" class="create-screen">
      <div class="section-heading">
        <div>
          <span>{{ isEditingCourse ? 'Редактирование курса' : 'Конструктор курса' }}</span>
          <h1>{{ isEditingCourse ? 'Редактирование курса' : 'Создание курса' }}</h1>
        </div>
        <button type="button" class="secondary-button" @click="closeCreateCourse">Назад</button>
      </div>

      <form class="builder-form" @submit.prevent="saveCourseWithTopics">
        <article class="info-panel builder-panel">
          <div class="builder-heading">
            <div>
              <span>Шаг 1</span>
              <h2>Основная информация</h2>
            </div>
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
          <div class="builder-heading">
            <div>
              <span>Шаг 2</span>
              <h2>Содержание курса</h2>
            </div>
            <button type="button" class="secondary-button" @click="addTopic">Добавить тему</button>
          </div>

          <div class="topic-list">
            <article v-for="(topic, topicIndex) in topics" :key="topicIndex" class="topic-card">
              <div class="topic-header">
                <div>
                  <span class="course-label">Тема {{ topicIndex + 1 }}</span>
                  <h3>{{ topic.title || 'Новая тема' }}</h3>
                </div>

                <button
                  type="button"
                  class="secondary-button"
                  :disabled="topics.length === 1"
                  @click="removeTopic(topicIndex)"
                >
                  Удалить тему
                </button>
              </div>

              <div class="course-form">
                <label>
                  <span>Название темы</span>
                  <input v-model="topic.title" type="text" />
                </label>

                <label>
                  <span>Описание темы</span>
                  <textarea v-model="topic.description" rows="3"></textarea>
                </label>

                <div class="form-grid">
                  <label>
                    <span>Порядок</span>
                    <input v-model.number="topic.orderIndex" type="number" min="1" />
                  </label>

                  <label>
                    <span>Баллы</span>
                    <input v-model.number="topic.basePoints" type="number" min="0" />
                  </label>
                </div>
              </div>

              <div class="subtopic-section">
                <div class="subtopic-heading">
                  <h4>Подтемы</h4>
                  <button type="button" class="secondary-button" @click="addSubtopic(topicIndex)">
                    Добавить подтему
                  </button>
                </div>

                <p v-if="!topic.subtopics.length" class="muted">
                  Подтем пока нет. Можно сохранить тему без подтем.
                </p>

                <div v-else class="subtopic-list">
                  <article
                    v-for="(subtopic, subtopicIndex) in topic.subtopics"
                    :key="subtopicIndex"
                    class="subtopic-card"
                  >
                    <div class="topic-header">
                      <span class="course-label">
                        Подтема {{ topicIndex + 1 }}.{{ subtopicIndex + 1 }}
                      </span>
                      <button
                        type="button"
                        class="secondary-button"
                        @click="removeSubtopic(topicIndex, subtopicIndex)"
                      >
                        Удалить подтему
                      </button>
                    </div>

                    <div class="course-form">
                      <label>
                        <span>Название подтемы</span>
                        <input v-model="subtopic.title" type="text" />
                      </label>

                      <label>
                        <span>Описание подтемы</span>
                        <textarea v-model="subtopic.description" rows="2"></textarea>
                      </label>

                      <div class="form-grid">
                        <label>
                          <span>Порядок</span>
                          <input v-model.number="subtopic.orderIndex" type="number" min="1" />
                        </label>

                        <label>
                          <span>Баллы</span>
                          <input v-model.number="subtopic.basePoints" type="number" min="0" />
                        </label>
                      </div>
                    </div>
                  </article>
                </div>
              </div>
            </article>
          </div>
        </article>

        <article class="info-panel builder-panel">
          <div class="builder-heading">
            <div>
              <span>Шаг 3</span>
              <h2>Проверка и сохранение</h2>
            </div>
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
              <strong>{{ isEditingCourse ? 'Изменения' : 'Черновик' }}</strong>
            </div>
          </div>

          <p v-if="error" class="error-message">{{ error }}</p>

          <div class="form-actions">
            <button type="submit" class="primary-button" :disabled="saving">
              {{ saving ? 'Сохранение...' : isEditingCourse ? 'Сохранить изменения' : 'Сохранить курс' }}
            </button>
            <button type="button" class="secondary-button" @click="closeCreateCourse">Отмена</button>
          </div>
        </article>
      </form>
    </section>
  </section>
</template>

<style scoped>
.teacher-dashboard {
  min-height: 100vh;
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  color: #1d2733;
  padding: 32px;
}

.profile-hero,
.metrics-grid,
.dashboard-layout,
.create-screen {
  width: min(1180px, 100%);
  margin: 0 auto;
}

.profile-hero {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  padding: 28px 0 30px;
}

.profile-identity {
  display: flex;
  align-items: center;
  gap: 18px;
  min-width: 0;
}

.avatar {
  display: grid;
  width: 92px;
  height: 92px;
  flex: 0 0 auto;
  place-items: center;
  border-radius: 24px;
  background: linear-gradient(145deg, #2f7c72, #f4b942);
  color: #ffffff;
  font-size: 32px;
  font-weight: 800;
  box-shadow: 0 16px 32px rgba(40, 80, 72, 0.22);
}

.teacher-state {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 8px;
  color: #577064;
  font-size: 14px;
  font-weight: 700;
}

.state-dot {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  background: #20a86b;
  box-shadow: 0 0 0 4px rgba(32, 168, 107, 0.14);
}

h1 {
  color: #13202d;
  font-size: 38px;
  font-weight: 850;
  line-height: 1.1;
  margin: 0 0 8px;
}

.profile-identity p,
.muted,
.course-row p,
.course-row small {
  color: #607080;
}

.hero-actions {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  justify-content: flex-end;
}

button {
  border: 0;
  cursor: pointer;
  font: inherit;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.58;
}

.primary-button {
  height: 44px;
  padding: 0 18px;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font-weight: 750;
}

.secondary-button {
  height: 44px;
  padding: 0 16px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font-weight: 750;
}

.session-chip {
  display: grid;
  min-height: 44px;
  padding: 6px 12px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.78);
}

.session-chip span {
  color: #607080;
  font-size: 12px;
  font-weight: 800;
  line-height: 1.1;
}

.session-chip strong {
  color: #172331;
  font-size: 14px;
  font-weight: 850;
  line-height: 1.25;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
  margin-bottom: 24px;
}

.metric-card,
.info-panel,
.course-row,
.empty-panel {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.86);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.metric-card {
  min-height: 122px;
  padding: 18px;
}

.metric-card span,
.section-heading span,
dt,
.course-label {
  color: #607080;
  font-size: 13px;
  font-weight: 700;
}

.metric-card strong {
  display: block;
  color: #172331;
  font-size: 28px;
  font-weight: 850;
  line-height: 1.12;
  margin: 10px 0 8px;
}

.metric-card small {
  color: #6d7c88;
  font-size: 13px;
}

.dashboard-layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 350px;
  gap: 22px;
  align-items: start;
}

.create-screen {
  display: grid;
  gap: 18px;
  padding-top: 28px;
}

.builder-form {
  display: grid;
  gap: 18px;
}

.builder-panel {
  display: grid;
  gap: 18px;
}

.builder-heading,
.topic-header,
.subtopic-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
}

.builder-heading span {
  color: #2f7c72;
  font-size: 13px;
  font-weight: 850;
}

.main-column,
.side-column,
.course-list {
  display: grid;
  gap: 16px;
}

.section-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-top: 6px;
}

.section-actions {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
  justify-content: flex-end;
}

h2 {
  color: #182536;
  font-size: 20px;
  font-weight: 850;
}

.course-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  min-height: 96px;
  padding: 16px;
}

.course-label {
  display: block;
  color: #2f7c72;
  font-weight: 850;
  margin-bottom: 5px;
}

.course-row h3 {
  color: #223141;
  font-size: 17px;
  font-weight: 850;
  line-height: 1.25;
  margin-bottom: 4px;
}

.course-row small {
  display: block;
  margin-top: 8px;
  font-size: 13px;
  font-weight: 750;
}

.course-actions {
  display: grid;
  justify-items: end;
  gap: 9px;
}

.clickable-row,
.group-card {
  cursor: pointer;
}

.group-card,
.student-row {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.group-card {
  display: grid;
  gap: 5px;
  padding: 14px;
}

.group-card h3,
.student-row h3 {
  color: #223141;
  font-size: 16px;
  font-weight: 850;
}

.group-card p,
.student-row p,
.student-row small {
  color: #607080;
  font-size: 13px;
  font-weight: 700;
}

.student-list,
.action-list {
  display: grid;
  gap: 10px;
}

.student-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 14px;
  padding: 14px;
}

.status-pill {
  min-width: 92px;
  padding: 7px 10px;
  border-radius: 999px;
  text-align: center;
  font-size: 13px;
  font-weight: 850;
}

.status-published {
  background: #e5f6ec;
  color: #18724b;
}

.status-draft {
  background: #e8efff;
  color: #315aa6;
}

.empty-panel {
  padding: 18px;
  color: #607080;
  font-weight: 750;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-size: 14px;
  font-weight: 750;
}

.info-panel {
  padding: 18px;
}

.info-panel h2 {
  margin-bottom: 14px;
}

dl {
  display: grid;
  gap: 14px;
}

dd {
  color: #263645;
  font-weight: 760;
  overflow-wrap: anywhere;
}

.course-form {
  display: grid;
  gap: 12px;
}

.course-form label {
  display: grid;
  gap: 7px;
}

.course-form label span {
  color: #344251;
  font-size: 13px;
  font-weight: 750;
}

.course-form input,
.course-form textarea,
.course-form select {
  width: 100%;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

.course-form input,
.course-form select {
  height: 42px;
  padding: 0 11px;
}

.course-form textarea {
  resize: vertical;
  min-height: 78px;
  padding: 10px 11px;
}

.course-form input:focus,
.course-form textarea:focus,
.course-form select:focus {
  border-color: #2f7c72;
  box-shadow: 0 0 0 3px rgba(47, 124, 114, 0.14);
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

.topic-list,
.subtopic-list,
.subtopic-section {
  display: grid;
  gap: 14px;
}

.topic-card,
.subtopic-card {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.topic-card {
  display: grid;
  gap: 16px;
  padding: 16px;
}

.subtopic-section {
  padding-top: 4px;
}

.subtopic-heading h4 {
  color: #223141;
  font-size: 16px;
  font-weight: 850;
}

.subtopic-card {
  display: grid;
  gap: 14px;
  padding: 14px;
  background: #f8fbfa;
}

.review-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.review-grid div {
  min-height: 82px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  padding: 14px;
}

.review-grid span {
  display: block;
  color: #607080;
  font-size: 13px;
  font-weight: 750;
  margin-bottom: 8px;
}

.review-grid strong {
  color: #172331;
  font-size: 18px;
  font-weight: 850;
  overflow-wrap: anywhere;
}

@media (max-width: 900px) {
  .teacher-dashboard {
    padding: 20px;
  }

  .profile-hero,
  .dashboard-layout {
    display: grid;
    grid-template-columns: 1fr;
  }

  .hero-actions {
    justify-content: flex-start;
  }

  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .review-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 560px) {
  .teacher-dashboard {
    padding: 16px;
  }

  .profile-identity {
    align-items: flex-start;
  }

  .avatar {
    width: 64px;
    height: 64px;
    border-radius: 18px;
    font-size: 22px;
  }

  h1 {
    font-size: 28px;
  }

  .metrics-grid,
  .form-grid,
  .course-row,
  .review-grid {
    grid-template-columns: 1fr;
  }

  .course-actions {
    justify-items: start;
  }
}
</style>
