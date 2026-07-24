<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import { getCourse, getCourseTeachers } from '../../api/coursesApi'
import { getTopicsByCourse } from '../../api/courseTopicsApi'
import { getGroup } from '../../api/groupsApi'
import {
  getHomeworkBySession,
  createHomeworkAssignment,
  updateHomeworkAssignment,
  getHomeworkSubmissions,
  getStudentHomeworkSubmissions,
  offlineCheckHomework,
  reviewHomeworkSubmission,
} from '../../api/homeworkApi'
import {
  cancelSession,
  completeSession,
  getSession,
  startSession,
  updateSession,
} from '../../api/sessionsApi'
import { getGroupStudents } from '../../api/studentsApi'
import {
  getAttendancesBySession,
  markAttendance,
  updateAttendance,
} from '../../api/attendancesApi'
import {
  attendanceStatusLabels,
  getAttendanceStatusLabel,
  getGroupStudentStatusLabel,
  getSessionStatusLabel,
  normalizeGroupStudentStatus,
  normalizeSessionStatus,
} from '../../utils/statusLabels'
import { formatFullDateTime, formatFullDate, formatTeacherName } from '../../utils/formatters'

const route = useRoute()

const tabs = [
  { id: 'info', label: 'Информация' },
  { id: 'attendance', label: 'Посещаемость' },
]

const session = ref(null)
const group = ref(null)
const course = ref(null)
const topics = ref([])
const courseTeachers = ref([])
const groupStudents = ref([])
const attendances = ref([])
const homework = ref(null)
const homeworkSubmissions = ref([])

const activeTab = ref(route.query.tab === 'attendance' ? 'attendance' : 'info')
const loading = ref(false)
const error = ref('')
const actionError = ref('')
const attendanceError = ref('')
const lessonMessage = ref('')
const lessonError = ref('')
const homeworkMessage = ref('')
const homeworkError = ref('')
const loadingAction = ref('')
const savingSession = ref(false)
const savingLesson = ref(false)
const savingHomework = ref(false)
const savingAttendanceId = ref('')
const savingHomeworkStudentId = ref('')
const reviewingSubmissionId = ref('')
const selectedSubmission = ref(null)

const sessionForm = ref({
  startTime: '',
  endTime: '',
  courseTopicId: '',
  teacherId: '',
})

const lessonForm = ref({
  lessonTeacherText: '',
  lessonStudentText: '',
})

const homeworkForm = ref({
  title: '',
  teacherText: '',
  studentText: '',
  maxPoints: 10,
  dueDate: '',
  isRequired: true,
  requiresSubmission: false,
  codeLanguage: '',
  starterCode: '',
})

const attendanceDrafts = reactive({})
const attendancePointMessages = reactive({})
const offlineDrafts = reactive({})
const reviewDrafts = reactive({})
const submissionAttempts = ref([])

const codeLanguages = [
  { value: '', label: 'Без кода' },
  { value: 'python', label: 'Python' },
  { value: 'javascript', label: 'JavaScript' },
  { value: 'csharp', label: 'C#' },
  { value: 'cpp', label: 'C++' },
  { value: 'java', label: 'Java' },
]

const sessionStatus = computed(() => normalizeSessionStatus(session.value?.status))
const canEditMainFields = computed(() => sessionStatus.value === 'Planned')
const canEditAttendance = computed(() => sessionStatus.value === 'InProgress')

const attendanceOptions = computed(() =>
  [0, 1, 2, 3].map((value) => ({
    value,
    label: attendanceStatusLabels[value],
  }))
)

const topicOptions = computed(() => {
  const options = []

  for (const topic of topics.value) {
    options.push({
      id: topic.id,
      label: `Тема ${topic.orderIndex}. ${topic.title}`,
    })

    for (const subtopic of topic.subtopics || []) {
      options.push({
        id: subtopic.id,
        label: `Тема ${topic.orderIndex}.${subtopic.orderIndex}. ${subtopic.title}`,
      })
    }
  }

  return options
})

const teacherOptions = computed(() => {
  if (courseTeachers.value.length) {
    return courseTeachers.value
  }

  return session.value?.teacher ? [session.value.teacher] : []
})

const attendanceByStudentId = computed(() => {
  const items = new Map()

  for (const attendance of attendances.value) {
    items.set(Number(attendance.studentId), attendance)
  }

  return items
})

const attendanceRows = computed(() =>
  groupStudents.value.map((groupStudent) => ({
    groupStudent,
    student: groupStudent.student,
    attendance: attendanceByStudentId.value.get(Number(groupStudent.studentId)) || null,
  }))
)

const latestSubmissionByStudentId = computed(() => {
  const items = new Map()

  for (const submission of homeworkSubmissions.value) {
    const studentId = Number(submission.studentId)
    const current = items.get(studentId)

    if (!current || Number(submission.attemptNumber) > Number(current.attemptNumber)) {
      items.set(studentId, submission)
    }
  }

  return items
})

const homeworkRows = computed(() =>
  groupStudents.value.map((groupStudent) => ({
    groupStudent,
    student: groupStudent.student,
    submission: latestSubmissionByStudentId.value.get(Number(groupStudent.studentId)) || null,
  }))
)

function toDatetimeLocal(value) {
  if (!value) return ''

  const date = new Date(value)
  const offset = date.getTimezoneOffset() * 60000
  return new Date(date.getTime() - offset).toISOString().slice(0, 16)
}

function getSessionClass(status) {
  return `session-status session-status-${normalizeSessionStatus(status) || 'Unknown'}`
}

function fillSessionForms() {
  if (!session.value) return

  sessionForm.value = {
    startTime: toDatetimeLocal(session.value.startTime),
    endTime: toDatetimeLocal(session.value.endTime),
    courseTopicId: session.value.courseTopicId || '',
    teacherId: session.value.teacherId || '',
  }

  lessonForm.value = {
    lessonTeacherText: session.value.lessonTeacherText || '',
    lessonStudentText: session.value.lessonStudentText || '',
  }
}

function fillHomeworkForm() {
  if (!homework.value) {
    homeworkForm.value = {
      title: '',
      teacherText: '',
      studentText: '',
      maxPoints: 10,
      dueDate: '',
      isRequired: true,
      requiresSubmission: false,
      codeLanguage: '',
      starterCode: '',
    }
    return
  }

  homeworkForm.value = {
    title: homework.value.title || '',
    teacherText: homework.value.teacherText || '',
    studentText: homework.value.studentText || '',
    maxPoints: Number(homework.value.maxPoints) || 0,
    dueDate: toDatetimeLocal(homework.value.dueDate),
    isRequired: homework.value.isRequired !== false,
    requiresSubmission: Boolean(homework.value.requiresSubmission),
    codeLanguage: homework.value.codeLanguage || '',
    starterCode: homework.value.starterCode || '',
  }
}

function syncAttendanceDrafts() {
  for (const row of attendanceRows.value) {
    const studentId = row.student?.id || row.groupStudent.studentId
    const attendance = row.attendance

    attendanceDrafts[studentId] = {
      status: attendance?.status ?? '',
      comment: attendance?.comment || '',
    }
  }
}

function syncHomeworkDrafts() {
  for (const row of homeworkRows.value) {
    const studentId = row.student?.id || row.groupStudent.studentId
    const submission = row.submission

    offlineDrafts[studentId] = {
      pointsAwarded: submission?.pointsAwarded ?? 0,
      teacherComment: submission?.teacherComment || '',
    }

    if (submission) {
      reviewDrafts[submission.id] = {
        pointsAwarded: submission.pointsAwarded ?? 0,
        teacherComment: submission.teacherComment || '',
      }
    }
  }
}

function validateSessionForm() {
  if (!sessionForm.value.startTime) return 'Укажите время начала занятия.'
  if (!sessionForm.value.endTime) return 'Укажите время окончания занятия.'
  if (new Date(sessionForm.value.endTime) <= new Date(sessionForm.value.startTime)) {
    return 'Время окончания должно быть позже времени начала.'
  }
  if (!sessionForm.value.courseTopicId) return 'Выберите тему или подтему.'
  if (!sessionForm.value.teacherId) return 'Выберите преподавателя занятия.'
  return ''
}

function validateHomeworkForm() {
  if (!homeworkForm.value.title.trim()) return 'Укажите название домашнего задания.'
  if (Number(homeworkForm.value.maxPoints) < 0) return 'Максимум баллов не может быть меньше нуля.'
  return ''
}

function getSessionPayload(extra = {}) {
  return {
    id: Number(session.value.id),
    groupId: Number(session.value.groupId),
    courseTopicId: Number(extra.courseTopicId ?? session.value.courseTopicId),
    teacherId: Number(extra.teacherId ?? session.value.teacherId),
    startTime: new Date(extra.startTime ?? session.value.startTime).toISOString(),
    endTime: new Date(extra.endTime ?? session.value.endTime).toISOString(),
    lessonTeacherText: extra.lessonTeacherText ?? session.value.lessonTeacherText ?? null,
    lessonStudentText: extra.lessonStudentText ?? session.value.lessonStudentText ?? null,
    homeworkTeacherText: session.value.homeworkTeacherText || null,
    homeworkStudentText: session.value.homeworkStudentText || null,
    status: session.value.storedStatus ?? session.value.status,
  }
}

async function loadHomeworkData(sessionId) {
  homework.value = await getHomeworkBySession(sessionId)
  fillHomeworkForm()

  if (homework.value?.id) {
    homeworkSubmissions.value = await getHomeworkSubmissions(homework.value.id) || []
  } else {
    homeworkSubmissions.value = []
  }

  syncHomeworkDrafts()
}

async function loadSessionPage() {
  loading.value = true
  error.value = ''
  actionError.value = ''
  attendanceError.value = ''
  lessonError.value = ''
  homeworkError.value = ''

  try {
    const sessionData = await getSession(route.params.id)
    const groupData = await getGroup(sessionData.groupId)
    const [courseData, topicsData, teachersData, groupStudentsData, attendancesData] = await Promise.all([
      getCourse(groupData.courseId),
      getTopicsByCourse(groupData.courseId),
      getCourseTeachers(groupData.courseId),
      getGroupStudents(groupData.id),
      getAttendancesBySession(sessionData.id),
    ])

    session.value = sessionData
    group.value = groupData
    course.value = courseData
    topics.value = topicsData || []
    courseTeachers.value = teachersData || []
    groupStudents.value = groupStudentsData || []
    attendances.value = attendancesData || []
    fillSessionForms()
    syncAttendanceDrafts()
    await loadHomeworkData(sessionData.id)
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить занятие.'
  } finally {
    loading.value = false
  }
}

async function refreshSessionData() {
  const [sessionData, attendancesData] = await Promise.all([
    getSession(route.params.id),
    getAttendancesBySession(route.params.id),
  ])

  session.value = sessionData
  attendances.value = attendancesData || []
  fillSessionForms()
  syncAttendanceDrafts()
}

async function refreshHomework() {
  if (!session.value?.id) return
  await loadHomeworkData(session.value.id)
}

async function runSessionAction(action) {
  const actionMap = {
    start: startSession,
    complete: completeSession,
    cancel: cancelSession,
  }

  loadingAction.value = action
  actionError.value = ''

  try {
    await actionMap[action](session.value.id)
    await refreshSessionData()
  } catch (err) {
    actionError.value = err.message || 'Не удалось изменить статус занятия.'
  } finally {
    loadingAction.value = ''
  }
}

async function submitSessionInfo() {
  actionError.value = validateSessionForm()
  if (actionError.value) return

  savingSession.value = true

  try {
    await updateSession(session.value.id, getSessionPayload({
      courseTopicId: sessionForm.value.courseTopicId,
      teacherId: sessionForm.value.teacherId,
      startTime: sessionForm.value.startTime,
      endTime: sessionForm.value.endTime,
    }))

    await refreshSessionData()
  } catch (err) {
    actionError.value = err.message || 'Не удалось сохранить занятие.'
  } finally {
    savingSession.value = false
  }
}

async function submitLesson() {
  lessonError.value = ''
  lessonMessage.value = ''
  savingLesson.value = true

  try {
    await updateSession(session.value.id, getSessionPayload({
      lessonTeacherText: lessonForm.value.lessonTeacherText.trim() || null,
      lessonStudentText: lessonForm.value.lessonStudentText.trim() || null,
    }))

    await refreshSessionData()
    lessonMessage.value = 'Материалы урока сохранены.'
  } catch (err) {
    lessonError.value = err.message || 'Не удалось сохранить урок.'
  } finally {
    savingLesson.value = false
  }
}

async function saveAttendance(row) {
  const studentId = row.student?.id || row.groupStudent.studentId
  const draft = attendanceDrafts[studentId]

  attendanceError.value = ''

  if (draft.status === '' || draft.status === null || draft.status === undefined) {
    attendanceError.value = 'Выберите статус посещаемости.'
    return
  }

  savingAttendanceId.value = studentId

  try {
    const payload = {
      sessionId: Number(session.value.id),
      studentId: Number(studentId),
      status: Number(draft.status),
      comment: draft.comment.trim() || null,
    }

    let savedAttendance = null

    if (row.attendance?.id) {
      savedAttendance = await updateAttendance(row.attendance.id, {
        id: row.attendance.id,
        ...payload,
      })
    } else {
      savedAttendance = await markAttendance(payload)
    }

    attendancePointMessages[studentId] = savedAttendance?.pointsAwarded ?? 0
    attendances.value = await getAttendancesBySession(session.value.id)
    syncAttendanceDrafts()
  } catch (err) {
    attendanceError.value = err.message || 'Не удалось сохранить посещаемость.'
  } finally {
    savingAttendanceId.value = ''
  }
}

async function submitHomeworkAssignment() {
  homeworkError.value = validateHomeworkForm()
  homeworkMessage.value = ''

  if (homeworkError.value) return

  savingHomework.value = true

  const payload = {
    sessionId: Number(session.value.id),
    title: homeworkForm.value.title.trim(),
    teacherText: homeworkForm.value.teacherText.trim() || null,
    studentText: homeworkForm.value.studentText.trim() || null,
    maxPoints: Number(homeworkForm.value.maxPoints) || 0,
    dueDate: homeworkForm.value.dueDate ? new Date(homeworkForm.value.dueDate).toISOString() : null,
    isRequired: Boolean(homeworkForm.value.isRequired),
    requiresSubmission: Boolean(homeworkForm.value.requiresSubmission),
    codeLanguage: homeworkForm.value.codeLanguage.trim() || null,
    starterCode: homeworkForm.value.starterCode || null,
  }

  try {
    if (homework.value?.id) {
      await updateHomeworkAssignment(homework.value.id, payload)
      homeworkMessage.value = 'Домашнее задание обновлено.'
    } else {
      homework.value = await createHomeworkAssignment(payload)
      homeworkMessage.value = 'Домашнее задание создано.'
    }

    await refreshHomework()
  } catch (err) {
    homeworkError.value = err.message || 'Не удалось сохранить домашнее задание.'
  } finally {
    savingHomework.value = false
  }
}

function validateHomeworkPoints(points) {
  if (points < 0) return 'Баллы не могут быть меньше нуля.'
  if (points > Number(homework.value?.maxPoints || 0)) return 'Баллы не могут быть больше максимума.'
  return ''
}

async function saveOfflineHomework(row) {
  const studentId = row.student?.id || row.groupStudent.studentId
  const draft = offlineDrafts[studentId]
  const points = Number(draft.pointsAwarded) || 0

  homeworkError.value = validateHomeworkPoints(points)
  homeworkMessage.value = ''

  if (homeworkError.value) return

  savingHomeworkStudentId.value = studentId

  try {
    await offlineCheckHomework({
      homeworkAssignmentId: Number(homework.value.id),
      studentId: Number(studentId),
      pointsAwarded: points,
      teacherComment: draft.teacherComment.trim() || null,
    })

    await refreshHomework()
    homeworkMessage.value = 'Проверка сохранена.'
  } catch (err) {
    homeworkError.value = err.message || 'Не удалось сохранить проверку.'
  } finally {
    savingHomeworkStudentId.value = ''
  }
}

async function openSubmission(row) {
  const studentId = row.student?.id || row.groupStudent.studentId

  homeworkError.value = ''
  selectedSubmission.value = row.submission

  try {
    submissionAttempts.value = homework.value?.id
      ? await getStudentHomeworkSubmissions(homework.value.id, studentId)
      : []

    if (selectedSubmission.value) {
      reviewDrafts[selectedSubmission.value.id] = {
        pointsAwarded: selectedSubmission.value.pointsAwarded ?? 0,
        teacherComment: selectedSubmission.value.teacherComment || '',
      }
    }
  } catch (err) {
    homeworkError.value = err.message || 'Не удалось открыть работу.'
  }
}

async function reviewSelectedSubmission() {
  if (!selectedSubmission.value) return

  const draft = reviewDrafts[selectedSubmission.value.id]
  const points = Number(draft.pointsAwarded) || 0

  homeworkError.value = validateHomeworkPoints(points)
  homeworkMessage.value = ''

  if (homeworkError.value) return

  reviewingSubmissionId.value = selectedSubmission.value.id

  try {
    const updated = await reviewHomeworkSubmission(selectedSubmission.value.id, {
      pointsAwarded: points,
      teacherComment: draft.teacherComment.trim() || null,
    })

    selectedSubmission.value = updated
    await refreshHomework()
    await openSubmission({ student: { id: updated.studentId }, groupStudent: { studentId: updated.studentId } })
    homeworkMessage.value = 'Работа проверена.'
  } catch (err) {
    homeworkError.value = err.message || 'Не удалось проверить работу.'
  } finally {
    reviewingSubmissionId.value = ''
  }
}

onMounted(loadSessionPage)
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <p v-if="loading" class="muted">Загрузка...</p>
      <p v-else-if="error" class="error-message">{{ error }}</p>

      <template v-else-if="session">
        <Breadcrumbs
          :items="[
            { label: `${course?.title || 'Курс'}`, to: `/teacher/courses/${group?.courseId}` },
            { label: `${group?.name || 'Группа'}`, to: `/teacher/groups/${session.groupId}` },
            { label: `${formatFullDate(session.startTime)}` },
          ]"
        />

        <section class="session-hero">
          <div>
            <span :class="getSessionClass(session.status)">
              {{ getSessionStatusLabel(session.status) }}
            </span>
            <h1>Тема: {{ session.courseTopic?.title || 'Занятие' }}</h1>
          </div>

          <div class="hero-actions">
            <RouterLink class="secondary-button" :to="`/teacher/groups/${session.groupId}`">
              Назад к группе
            </RouterLink>
            <button
              v-if="sessionStatus === 'Planned'"
              type="button"
              class="primary-button"
              :disabled="loadingAction === 'start'"
              @click="runSessionAction('start')"
            >
              Начать занятие
            </button>
            <button
              v-if="sessionStatus === 'Planned'"
              type="button"
              class="secondary-button"
              :disabled="loadingAction === 'cancel'"
              @click="runSessionAction('cancel')"
            >
              Отменить занятие
            </button>
            <button
              v-if="sessionStatus === 'InProgress'"
              type="button"
              class="primary-button"
              :disabled="loadingAction === 'complete'"
              @click="runSessionAction('complete')"
            >
              Завершить занятие
            </button>
          </div>
        </section>

        <nav class="session-tabs" aria-label="Разделы занятия">
          <button
            v-for="tab in tabs"
            :key="tab.id"
            type="button"
            :class="{ active: activeTab === tab.id }"
            @click="activeTab = tab.id"
          >
            {{ tab.label }}
          </button>
        </nav>

        <p v-if="actionError" class="error-message">{{ actionError }}</p>

        <section v-if="activeTab === 'info'" class="info-panel">
          <div class="section-heading">
            <div>
              <span class="kicker">Занятие</span>
              <h2>Информация</h2>
            </div>
          </div>

          <dl class="facts-grid">
            <div>
              <dt>Преподаватель</dt>
              <dd>{{ formatTeacherName(session.teacher) || 'Не указан' }}</dd>
            </div>
            <div>
              <dt>Начало</dt>
              <dd>{{ formatFullDateTime(session.startTime) }}</dd>
            </div>
            <div>
              <dt>Окончание</dt>
              <dd>{{ formatFullDateTime(session.endTime) }}</dd>
            </div>
          </dl>

          <form class="edit-form" @submit.prevent="submitSessionInfo">
            <div class="form-grid">
              <label>
                <span>Начало</span>
                <input v-model="sessionForm.startTime" type="datetime-local" :disabled="!canEditMainFields" />
              </label>

              <label>
                <span>Окончание</span>
                <input v-model="sessionForm.endTime" type="datetime-local" :disabled="!canEditMainFields" />
              </label>
            </div>

            <div class="form-grid">
              <label>
                <span>Тема или подтема</span>
                <select v-model="sessionForm.courseTopicId" :disabled="!canEditMainFields">
                  <option value="" disabled>Выберите тему</option>
                  <option v-for="topic in topicOptions" :key="topic.id" :value="topic.id">
                    {{ topic.label }}
                  </option>
                </select>
              </label>

              <label>
                <span>Преподаватель занятия</span>
                <select v-model="sessionForm.teacherId" :disabled="!canEditMainFields">
                  <option v-for="teacher in teacherOptions" :key="teacher.id" :value="teacher.id">
                    {{ teacher.name }} {{ teacher.surname }}
                  </option>
                </select>
              </label>
            </div>

            <p v-if="!canEditMainFields" class="muted">
              Основные параметры можно менять только у запланированного занятия.
            </p>

            <button type="submit" class="primary-button" :disabled="savingSession || !canEditMainFields">
              {{ savingSession ? 'Сохранение...' : 'Сохранить информацию' }}
            </button>
          </form>
        </section>

        <section v-if="activeTab === 'attendance'" class="info-panel">
          <div class="section-heading">
            <div>
              <span class="kicker">Занятие</span>
              <h2>Посещаемость</h2>
            </div>
            <span class="muted">{{ attendances.length }} отметок</span>
          </div>

          <p v-if="sessionStatus === 'Planned'" class="muted">
            Посещаемость можно отмечать после начала занятия.
          </p>
          <p v-else-if="sessionStatus === 'Cancelled'" class="muted">
            Занятие отменено.
          </p>
          <p v-else-if="sessionStatus === 'Completed'" class="muted">
            Занятие завершено. Посещаемость доступна только для просмотра.
          </p>

          <p v-if="attendanceError" class="error-message">{{ attendanceError }}</p>

          <article v-if="!attendanceRows.length" class="empty-panel">
            В группе пока нет учеников.
          </article>

          <div v-else class="row-list">
            <article v-for="row in attendanceRows" :key="row.groupStudent.id" class="student-row">
              <div class="student-info">
                <strong>{{ row.student?.name }} {{ row.student?.surname }}</strong>
                <p>
                  {{ row.student?.phone || 'Телефон не указан' }}
                  <span v-if="row.student?.email"> · {{ row.student.email }}</span>
                </p>
                <small>{{ getGroupStudentStatusLabel(row.groupStudent.status) }}</small>
                <small>
                  Уровень {{ row.student?.level || 1 }} ·
                  {{ row.student?.totalPoints ?? row.student?.points ?? 0 }} XP
                </small>
                <small
                  v-if="attendancePointMessages[row.student?.id || row.groupStudent.studentId] !== undefined"
                  class="points-earned"
                >
                  +{{ attendancePointMessages[row.student?.id || row.groupStudent.studentId] }} XP
                </small>
              </div>

              <template v-if="canEditAttendance">
                <label>
                  <span>Статус</span>
                  <select v-model="attendanceDrafts[row.student?.id || row.groupStudent.studentId].status">
                    <option value="" disabled>Не отмечено</option>
                    <option v-for="option in attendanceOptions" :key="option.value" :value="option.value">
                      {{ option.label }}
                    </option>
                  </select>
                </label>

                <label>
                  <span>Комментарий</span>
                  <input
                    v-model="attendanceDrafts[row.student?.id || row.groupStudent.studentId].comment"
                    type="text"
                  />
                </label>

                <button
                  type="button"
                  class="primary-button"
                  :disabled="
                    savingAttendanceId === (row.student?.id || row.groupStudent.studentId) ||
                    normalizeGroupStudentStatus(row.groupStudent.status) !== 'Active'
                  "
                  @click="saveAttendance(row)"
                >
                  {{ row.attendance ? 'Обновить' : 'Сохранить' }}
                </button>
              </template>

              <template v-else>
                <div>
                  <span class="attendance-pill">
                    {{ row.attendance ? getAttendanceStatusLabel(row.attendance.status) : 'Не отмечено' }}
                  </span>
                  <p class="muted">{{ row.attendance?.comment || 'Комментарий не добавлен' }}</p>
                </div>
              </template>
            </article>
          </div>
        </section>

      </template>
    </section>
  </main>
</template>

<style scoped>
.page-container,
.info-panel,
.edit-form,
.row-list,
.attempt-list {
  display: grid;
  gap: 16px;
}

.session-hero,
.section-heading,
.student-row,
.hero-actions,
.form-actions,
.session-tabs {
  display: flex;
  align-items: center;
  gap: 16px;
  flex-wrap: wrap;
}

.session-hero,
.section-heading,
.student-row {
  justify-content: space-between;
}

.session-hero {
  padding: 10px 0 4px;
}

.session-tabs {
  gap: 8px;
  padding: 8px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.session-tabs button {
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

.session-tabs button.active {
  background: #245c55;
  color: #ffffff;
}

.kicker,
dt,
.muted,
label span,
small,
.answer-box span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1 {
  color: #13202d;
  font-size: 38px;
  font-weight: 900;
  line-height: 1.08;
  margin: 8px 0;
}

h2,
h3,
h4,
dd,
strong {
  color: #172331;
}

.facts-grid,
.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.facts-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.facts-grid div,
.empty-panel,
.student-row,
.review-panel,
.answer-box,
.attempt-list article {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.review-panel {
  display: grid;
  gap: 16px;
  background: #f8fbfa;
}

.answer-box p,
.answer-box pre,
.attempt-list p,
.attempt-list pre {
  margin-top: 8px;
  color: #172331;
  white-space: pre-wrap;
}

.answer-box pre,
.attempt-list pre,
.code-editor {
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, 'Liberation Mono', monospace;
}

.answer-box pre,
.attempt-list pre {
  overflow: auto;
  border-radius: 8px;
  background: #f4f7f6;
  padding: 12px;
}

.student-info {
  min-width: min(280px, 100%);
}

label {
  display: grid;
  gap: 7px;
  min-width: min(220px, 100%);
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

.session-status,
.attendance-pill,
.homework-status {
  display: inline-flex;
  align-items: center;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 13px;
  font-weight: 850;
}

.attendance-pill,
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

.session-status-Planned {
  background: #e8f1ff;
  color: #245aa8;
}

.session-status-InProgress {
  background: #e8f7ed;
  color: #227047;
}

.session-status-Completed {
  background: #fff4ce;
  color: #87620f;
}

.session-status-Cancelled {
  background: #ffe7e4;
  color: #a33a2f;
}

.points-earned,
.success-message {
  color: #227047;
  font-weight: 900;
}

@media (max-width: 760px) {
  .facts-grid,
  .form-grid {
    grid-template-columns: 1fr;
  }

  .student-row {
    align-items: stretch;
  }
}
</style>
