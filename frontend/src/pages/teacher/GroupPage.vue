<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Breadcrumbs from '../../components/common/Breadcrumbs.vue'
import AchievementIcon from '../../components/common/AchievementIcon.vue'
import SessionCalendar from '../../components/teacher/SessionCalendar.vue'
import GroupHomeworkAssignmentsBlock from '../../components/teacher/GroupHomeworkAssignmentsBlock.vue'
import { getCurrentUser } from '../../api/authApi'
import { getAchievements, grantAchievement } from '../../api/achievementsApi'
import { getCourse, getCourseTeachers } from '../../api/coursesApi'
import { getTopicsByCourse } from '../../api/courseTopicsApi'
import {
  archiveGroup,
  closeEnrollment,
  completeGroup,
  getGroup,
  openEnrollment,
  startGroup,
  getGroupXpLeaderboard
} from '../../api/groupsApi'
import {
  cancelSession,
  completeSession,
  createSession,
  deleteSession,
  getSessionsByGroup,
  startSession,
} from '../../api/sessionsApi'
import {
  getHomeworkBySession,
  getStudentHomeworkSubmissions,
  offlineCheckHomework,
  reviewHomeworkSubmission,
} from '../../api/homeworkApi'
import {
  addStudentToGroup,
  activateStudentInGroup,
  completeStudentInGroup,
  getGroupStudents,
  getStudentHomeworkInGroup,
  markStudentAsLeft,
  suspendStudentInGroup,
} from '../../api/groupStudentsApi'
import {
  getStudents,
  getGroupTopicProgress,
  setManualTopicProgress,
} from '../../api/studentsApi'
import {
  getGroupStatusLabel,
  getGroupStudentStatusLabel,
  getSessionStatusLabel,
  normalizeGroupStudentStatus,
  normalizeSessionStatus,
  normalizeStatus,
} from '../../utils/statusLabels'
import { formatFullDate, formatDateTime, formatTime, formatTeacherName } from '../../utils/formatters'

const route = useRoute()
const router = useRouter()
const currentUser = ref(getCurrentUser())

const group = ref(null)
const course = ref(null)
const topics = ref([])
const courseTeachers = ref([])
const groupStudents = ref([])
const allStudents = ref([])
const sessions = ref([])
const topicProgressRows = ref([])
const homeworkAssignments = ref([])
const achievements = ref([])

const loading = ref(false)
const error = ref('')
const actionError = ref('')
const studentError = ref('')
const sessionError = ref('')
const loadingStudents = ref(false)
const savingStudent = ref(false)
const savingSession = ref(false)
const statusLoading = ref(false)
const sessionActionId = ref('')
const studentStatusActionId = ref('')
const progressError = ref('')
const progressActionId = ref('')
const progressCommentDrafts = ref({})
const achievementError = ref('')
const achievementSaving = ref(false)
const achievementModalStudent = ref(null)
const selectedAchievementId = ref('')
const achievementComment = ref('')
const studentHomeworkDrawer = ref(null)
const studentHomeworkItems = ref([])
const studentHomeworkLoading = ref(false)
const studentHomeworkError = ref('')
const studentHomeworkFilter = ref('all')
const selectedStudentHomework = ref(null)
const selectedStudentSubmission = ref(null)
const selectedStudentSubmissionAttempts = ref([])
const homeworkReviewDraft = ref({
  pointsAwarded: 0,
  teacherComment: '',
})
const offlineCheckDraft = ref({
  pointsAwarded: 0,
  teacherComment: '',
})
const studentHomeworkActionId = ref('')
const studentHomeworkMessage = ref('')

const showStudentForm = ref(false)
const showSessionForm = ref(false)
const selectedStudentId = ref('')
const scheduleView = ref('list')
const activeTab = ref('info')

const xpLeaderboard = ref([])
const leaderboardLoading = ref(false)
const leaderboardError = ref('')

const tabs = [
  { id: 'info', label: 'Информация' },
  { id: 'sessions', label: 'Занятия' },
  { id: 'homework', label: 'Домашние задания' },
  { id: 'students', label: 'Ученики' },
  { id: 'progress', label: 'Прогресс' },
  { id: 'rating', label: 'Рейтинг' },
]

const studentHomeworkFilters = [
  { id: 'all', label: 'Все' },
  { id: 'review', label: 'Ожидают проверки' },
  { id: 'overdue', label: 'Просрочены' },
  { id: 'revision', label: 'Нужно исправить' },
  { id: 'checked', label: 'Проверены' },
  { id: 'offline', label: 'Очная проверка' },
]

const teacherHomeworkStatusLabels = {
  NotSubmitted: 'Нужно сдать',
  Overdue: 'Просрочено',
  Submitted: 'Ожидает проверки',
  NeedsRevision: 'Нужно исправить',
  Checked: 'Проверено',
  OfflineCheckRequired: 'Проверить очно',
  OfflineChecked: 'Очно проверено',
}

const sessionForm = ref({
  startTime: '',
  endTime: '',
  courseTopicId: '',
  teacherId: '',
  lessonTeacherText: '',
  lessonStudentText: '',
  homeworkTeacherText: '',
  homeworkStudentText: '',
})

const groupStatus = computed(() => normalizeStatus(group.value?.status))
const canManageGroup = computed(() => {
  const currentTeacherId = Number(currentUser.value?.id)

  return Number(group.value?.teacherId) === currentTeacherId ||
    courseTeachers.value.some((teacher) => Number(teacher.id) === currentTeacherId)
})
const canAddStudents = computed(() => canManageGroup.value && groupStatus.value === 'EnrollmentOpen')
const canCreateSessions = computed(() => canManageGroup.value && !['Completed', 'Archived'].includes(groupStatus.value))
const canManageStudentStatuses = computed(() =>
  canManageGroup.value && !['Completed', 'Archived'].includes(groupStatus.value)
)

const statusAction = computed(() => {
  if (!canManageGroup.value) {
    return null
  }

  if (groupStatus.value === 'Draft') {
    return {
      label: 'Открыть набор',
      handler: openEnrollment,
      disabled: !course.value?.isPublished,
      hint: 'Открыть набор можно только для опубликованного курса.',
    }
  }

  if (groupStatus.value === 'EnrollmentOpen') {
    return { label: 'Закрыть набор', handler: closeEnrollment }
  }

  if (groupStatus.value === 'EnrollmentClosed') {
    return { label: 'Начать обучение', handler: startGroup }
  }

  if (groupStatus.value === 'InProgress') {
    return { label: 'Завершить группу', handler: completeGroup }
  }

  if (groupStatus.value === 'Completed') {
    return { label: 'В архив', handler: archiveGroup }
  }

  return null
})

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

  return currentUser.value
    ? [{
        id: currentUser.value.id,
        name: currentUser.value.name,
        surname: currentUser.value.surname,
        email: currentUser.value.email,
      }]
    : []
})

const availableStudents = computed(() => {
  const addedStudentIds = new Set(groupStudents.value.map((item) => Number(item.studentId)))
  return allStudents.value.filter((student) => !addedStudentIds.has(Number(student.id)))
})

const availableManualAchievements = computed(() =>
  achievements.value.filter((achievement) =>
    achievement.isActive &&
    achievement.isManual &&
    (!achievement.courseId || Number(achievement.courseId) === Number(group.value?.courseId))
  )
)

const filteredStudentHomeworkItems = computed(() => {
  const statusByFilter = {
    review: ['Submitted'],
    overdue: ['Overdue'],
    revision: ['NeedsRevision'],
    checked: ['Checked', 'OfflineChecked'],
    offline: ['OfflineCheckRequired', 'OfflineChecked'],
  }
  const statuses = statusByFilter[studentHomeworkFilter.value]

  if (!statuses) return studentHomeworkItems.value

  return studentHomeworkItems.value.filter((item) =>
    statuses.includes(getTeacherHomeworkStatus(item))
  )
})

const flatTopics = computed(() => {
  const result = []

  for (const topic of topics.value) {
    result.push(topic)
    result.push(...(topic.subtopics || []))
  }

  return result
})

const progressByStudentId = computed(() => {
  const result = new Map()

  for (const row of topicProgressRows.value) {
    result.set(Number(row.studentId), row.progress || [])
  }

  return result
})

const homeworkByTopicId = computed(() => {
  const result = new Map()

  for (const item of homeworkAssignments.value) {
    const topicId = Number(item.session?.courseTopicId)

    if (!result.has(topicId)) {
      result.set(topicId, [])
    }

    result.get(topicId).push(item)
  }

  return result
})

function getTopicHomework(topicId) {
  return homeworkByTopicId.value.get(Number(topicId)) || []
}

function getRequiredTopicHomework(topicId) {
  return getTopicHomework(topicId).filter((item) => item.isRequired !== false)
}

function needsHomeworkWarning(topic) {
  return ['Homework', 'HomeworkAndAttendance', 2, 3].includes(topic.completionRule) &&
    !getRequiredTopicHomework(topic.id).length
}

function getProgressFor(studentId, topicId) {
  return (progressByStudentId.value.get(Number(studentId)) || [])
    .find((item) => Number(item.courseTopicId) === Number(topicId)) || null
}

function getStudentProgressPercent(studentId) {
  if (!flatTopics.value.length) return 0

  const completedCount = flatTopics.value.filter((topic) =>
    getProgressFor(studentId, topic.id)?.isCompleted
  ).length

  return Math.round((completedCount / flatTopics.value.length) * 100)
}

function getProgressCommentKey(studentId, topicId) {
  return `${studentId}-${topicId}`
}

function getProgressComment(studentId, topicId) {
  const key = getProgressCommentKey(studentId, topicId)

  if (progressCommentDrafts.value[key] !== undefined) {
    return progressCommentDrafts.value[key]
  }

  return getProgressFor(studentId, topicId)?.manualComment || ''
}

function setProgressComment(studentId, topicId, value) {
  progressCommentDrafts.value = {
    ...progressCommentDrafts.value,
    [getProgressCommentKey(studentId, topicId)]: value,
  }
}

function getProgressStatusText(progress) {
  if (!progress) return 'Не пройдена'
  if (progress.isCompleted) return 'Пройдена'
  if (progress.attendanceCompleted || progress.homeworkCompleted) return 'В процессе'

  return 'Не пройдена'
}

function toDatetimeLocalForDate(date) {
  const selectedDate = new Date(date)
  selectedDate.setHours(10, 0, 0, 0)

  const offset = selectedDate.getTimezoneOffset() * 60000
  return new Date(selectedDate.getTime() - offset).toISOString().slice(0, 16)
}

function addHoursToDatetimeLocal(value, hours) {
  if (!value) return ''

  const date = new Date(value)
  date.setHours(date.getHours() + hours)
  const offset = date.getTimezoneOffset() * 60000
  return new Date(date.getTime() - offset).toISOString().slice(0, 16)
}

function getSessionClass(status) {
  return `session-status session-status-${normalizeSessionStatus(status) || 'Unknown'}`
}

function getTeacherHomeworkStatus(item) {
  return item?.computed?.teacherStatus || 'NotSubmitted'
}

function getTeacherHomeworkStatusLabel(item) {
  return teacherHomeworkStatusLabels[getTeacherHomeworkStatus(item)] || 'Статус не указан'
}

function getTeacherHomeworkStatusClass(item) {
  return `homework-status homework-status-${getTeacherHomeworkStatus(item)}`
}

function getStudentHomeworkActionLabel(item) {
  const labels = {
    Submitted: 'Проверить',
    NeedsRevision: 'Открыть работу',
    Checked: 'Посмотреть',
    Overdue: 'Посмотреть ДЗ',
    OfflineCheckRequired: 'Проверить очно',
    OfflineChecked: 'Изменить оценку',
  }

  return labels[getTeacherHomeworkStatus(item)] || 'Посмотреть ДЗ'
}

function getHomeworkPointsLabel(item) {
  const points = item?.submission?.pointsAwarded

  if (points === null || points === undefined) {
    return `${item.maxPoints} баллов`
  }

  return `${points} / ${item.maxPoints} баллов`
}

function closeStudentHomeworkDrawer() {
  studentHomeworkDrawer.value = null
  studentHomeworkItems.value = []
  studentHomeworkError.value = ''
  studentHomeworkMessage.value = ''
  selectedStudentHomework.value = null
  selectedStudentSubmission.value = null
  selectedStudentSubmissionAttempts.value = []
}

async function loadStudentHomeworkItems() {
  if (!group.value?.id || !studentHomeworkDrawer.value?.studentId) return

  studentHomeworkLoading.value = true
  studentHomeworkError.value = ''
  studentHomeworkMessage.value = ''

  try {
    studentHomeworkItems.value = await getStudentHomeworkInGroup(
      group.value.id,
      studentHomeworkDrawer.value.studentId
    ) || []
  } catch (err) {
    studentHomeworkError.value = err.message || 'Не удалось загрузить домашние задания ученика.'
  } finally {
    studentHomeworkLoading.value = false
  }
}

async function openStudentHomeworkDrawer(item) {
  studentHomeworkDrawer.value = item
  studentHomeworkFilter.value = 'all'
  selectedStudentHomework.value = null
  selectedStudentSubmission.value = null
  selectedStudentSubmissionAttempts.value = []
  await loadStudentHomeworkItems()
}

async function openStudentHomeworkAction(item) {
  selectedStudentHomework.value = item
  selectedStudentSubmission.value = null
  selectedStudentSubmissionAttempts.value = []
  studentHomeworkError.value = ''
  studentHomeworkMessage.value = ''

  if (!item.requiresSubmission) {
    offlineCheckDraft.value = {
      pointsAwarded: item.submission?.pointsAwarded ?? 0,
      teacherComment: item.submission?.teacherComment || '',
    }
    return
  }

  if (!item.submission?.latestSubmissionId) {
    return
  }

  studentHomeworkActionId.value = `open-${item.homeworkAssignmentId}`

  try {
    const attempts = await getStudentHomeworkSubmissions(
      item.homeworkAssignmentId,
      studentHomeworkDrawer.value.studentId
    ) || []
    selectedStudentSubmissionAttempts.value = attempts
    selectedStudentSubmission.value = attempts.find((submission) =>
      Number(submission.id) === Number(item.submission.latestSubmissionId)
    ) || attempts[0] || null
    homeworkReviewDraft.value = {
      pointsAwarded: selectedStudentSubmission.value?.pointsAwarded ?? 0,
      teacherComment: selectedStudentSubmission.value?.teacherComment || '',
    }
  } catch (err) {
    studentHomeworkError.value = err.message || 'Не удалось открыть работу ученика.'
  } finally {
    studentHomeworkActionId.value = ''
  }
}

async function submitSelectedHomeworkReview() {
  if (!selectedStudentSubmission.value) return

  studentHomeworkActionId.value = `review-${selectedStudentSubmission.value.id}`
  studentHomeworkError.value = ''
  studentHomeworkMessage.value = ''

  try {
    const updated = await reviewHomeworkSubmission(selectedStudentSubmission.value.id, {
      pointsAwarded: Number(homeworkReviewDraft.value.pointsAwarded || 0),
      teacherComment: homeworkReviewDraft.value.teacherComment || null,
    })
    selectedStudentSubmission.value = updated
    studentHomeworkMessage.value = 'Проверка сохранена.'
    await loadStudentHomeworkItems()
    selectedStudentHomework.value = studentHomeworkItems.value.find((item) =>
      Number(item.homeworkAssignmentId) === Number(updated.homeworkAssignmentId)
    ) || selectedStudentHomework.value
  } catch (err) {
    studentHomeworkError.value = err.message || 'Не удалось сохранить проверку.'
  } finally {
    studentHomeworkActionId.value = ''
  }
}

async function submitOfflineHomeworkCheck() {
  if (!selectedStudentHomework.value || !studentHomeworkDrawer.value) return

  studentHomeworkActionId.value = `offline-${selectedStudentHomework.value.homeworkAssignmentId}`
  studentHomeworkError.value = ''
  studentHomeworkMessage.value = ''

  try {
    await offlineCheckHomework({
      homeworkAssignmentId: Number(selectedStudentHomework.value.homeworkAssignmentId),
      studentId: Number(studentHomeworkDrawer.value.studentId),
      pointsAwarded: Number(offlineCheckDraft.value.pointsAwarded || 0),
      teacherComment: offlineCheckDraft.value.teacherComment || null,
    })
    studentHomeworkMessage.value = 'Очная проверка сохранена.'
    await loadStudentHomeworkItems()
    selectedStudentHomework.value = studentHomeworkItems.value.find((item) =>
      Number(item.homeworkAssignmentId) === Number(selectedStudentHomework.value.homeworkAssignmentId)
    ) || selectedStudentHomework.value
  } catch (err) {
    studentHomeworkError.value = err.message || 'Не удалось сохранить очную проверку.'
  } finally {
    studentHomeworkActionId.value = ''
  }
}

function resetSessionForm() {
  const defaultStart = ''

  sessionForm.value = {
    startTime: defaultStart,
    endTime: '',
    courseTopicId: topicOptions.value[0]?.id || '',
    teacherId: group.value?.teacherId || teacherOptions.value[0]?.id || '',
    lessonTeacherText: '',
    lessonStudentText: '',
    homeworkTeacherText: '',
    homeworkStudentText: '',
  }
}

async function loadGroupPage() {
  loading.value = true
  error.value = ''
  actionError.value = ''

  try {
    const groupData = await getGroup(route.params.id)
    const [courseData, topicsData, teachersData, groupStudentsData, sessionsData, progressData, achievementsData] = await Promise.all([
      getCourse(groupData.courseId),
      getTopicsByCourse(groupData.courseId),
      getCourseTeachers(groupData.courseId),
      getGroupStudents(groupData.id),
      getSessionsByGroup(groupData.id),
      getGroupTopicProgress(groupData.id).catch(() => []),
      getAchievements().catch(() => []),
    ])

    group.value = groupData
    course.value = courseData
    topics.value = topicsData || []
    courseTeachers.value = teachersData || []
    groupStudents.value = groupStudentsData || []
    sessions.value = sessionsData || []
    achievements.value = achievementsData || []
    homeworkAssignments.value = await loadHomeworkAssignmentsForSessions(sessionsData || [])
    topicProgressRows.value = progressData || []
    resetSessionForm()
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить группу.'
  } finally {
    loading.value = false
  }
}

function openAchievementModal(item) {
  achievementError.value = ''
  achievementComment.value = ''
  achievementModalStudent.value = item
  selectedAchievementId.value = availableManualAchievements.value[0]?.id || ''
}

function closeAchievementModal() {
  achievementModalStudent.value = null
  selectedAchievementId.value = ''
  achievementComment.value = ''
  achievementError.value = ''
}

async function submitAchievementGrant() {
  if (!achievementModalStudent.value || !selectedAchievementId.value) {
    achievementError.value = 'Выберите достижение.'
    return
  }

  achievementSaving.value = true
  achievementError.value = ''

  const achievement = availableManualAchievements.value.find((item) =>
    Number(item.id) === Number(selectedAchievementId.value)
  )

  try {
    await grantAchievement(
      achievementModalStudent.value.studentId,
      selectedAchievementId.value,
      {
        courseId: achievement?.courseId || null,
        comment: achievementComment.value.trim() || null,
      }
    )
    closeAchievementModal()
  } catch (err) {
    achievementError.value = err.message || 'Не удалось выдать достижение.'
  } finally {
    achievementSaving.value = false
  }
}

async function refreshGroup() {
  const groupData = await getGroup(route.params.id)
  const [groupStudentsData, sessionsData] = await Promise.all([
    getGroupStudents(groupData.id),
    getSessionsByGroup(groupData.id),
  ])

  group.value = groupData
  groupStudents.value = groupStudentsData || []
  sessions.value = sessionsData || []
  homeworkAssignments.value = await loadHomeworkAssignmentsForSessions(sessionsData || [])
  resetSessionForm()
}

async function loadHomeworkAssignmentsForSessions(sessionItems) {
  const items = await Promise.all(
    sessionItems.map((session) =>
      getHomeworkBySession(session.id)
        .then((assignment) => assignment?.id ? assignment : null)
        .catch(() => null)
    )
  )

  return items.filter(Boolean)
}

async function runGroupStatusAction() {
  if (!statusAction.value || statusAction.value.disabled) return

  statusLoading.value = true
  actionError.value = ''

  try {
    await statusAction.value.handler(group.value.id)
    await refreshGroup()
  } catch (err) {
    actionError.value = err.message || 'Не удалось изменить статус группы.'
  } finally {
    statusLoading.value = false
  }
}

async function openStudentForm() {
  showStudentForm.value = true
  studentError.value = ''

  if (allStudents.value.length) return

  loadingStudents.value = true

  try {
    allStudents.value = await getStudents()
    selectedStudentId.value = availableStudents.value[0]?.id || ''
  } catch (err) {
    studentError.value = err.message || 'Не удалось загрузить учеников.'
  } finally {
    loadingStudents.value = false
  }
}

async function submitStudent() {
  studentError.value = ''

  if (!selectedStudentId.value) {
    studentError.value = 'Выберите ученика.'
    return
  }

  savingStudent.value = true

  try {
    await addStudentToGroup({
      groupId: Number(group.value.id),
      studentId: Number(selectedStudentId.value),
    })
    groupStudents.value = await getGroupStudents(group.value.id)
    selectedStudentId.value = availableStudents.value[0]?.id || ''
    showStudentForm.value = false
  } catch (err) {
    studentError.value = err.message || 'Не удалось добавить ученика.'
  } finally {
    savingStudent.value = false
  }
}

async function refreshGroupStudents() {
  groupStudents.value = await getGroupStudents(group.value.id)
}

async function refreshTopicProgress() {
  topicProgressRows.value = await getGroupTopicProgress(group.value.id)
}

async function toggleManualProgress(studentId, topicId) {
  const progress = getProgressFor(studentId, topicId)
  const nextValue = !progress?.isManuallyCompleted
  const key = getProgressCommentKey(studentId, topicId)

  progressError.value = ''
  progressActionId.value = key

  try {
    await setManualTopicProgress(studentId, topicId, {
      isCompleted: nextValue,
      comment: getProgressComment(studentId, topicId),
    })
    await refreshTopicProgress()
  } catch (err) {
    progressError.value = err.message || 'Не удалось изменить прогресс.'
  } finally {
    progressActionId.value = ''
  }
}

async function runStudentStatusAction(item, action) {
  studentError.value = ''
  studentStatusActionId.value = `${action}-${item.id}`

  const actionMap = {
    suspend: suspendStudentInGroup,
    activate: activateStudentInGroup,
    leave: markStudentAsLeft,
    complete: completeStudentInGroup,
  }

  try {
    await actionMap[action](item.id)
    await refreshGroupStudents()
  } catch (err) {
    studentError.value = err.message || 'Не удалось изменить статус ученика.'
  } finally {
    studentStatusActionId.value = ''
  }
}

function openSessionForm() {
  showSessionForm.value = true
  sessionError.value = ''
  resetSessionForm()
}

function openSessionFormOnDate(date) {
  if (!canCreateSessions.value) return

  openSessionForm()
  sessionForm.value.startTime = toDatetimeLocalForDate(date)
  sessionForm.value.endTime = addHoursToDatetimeLocal(sessionForm.value.startTime, 1)
}

function validateSession() {
  if (!sessionForm.value.startTime) {
    return 'Укажите дату и время начала занятия.'
  }

  if (!sessionForm.value.endTime) {
    return 'Укажите дату и время окончания занятия.'
  }

  if (new Date(sessionForm.value.endTime) <= new Date(sessionForm.value.startTime)) {
    return 'Время окончания должно быть позже времени начала.'
  }

  if (!sessionForm.value.courseTopicId) {
    return 'Выберите тему или подтему занятия.'
  }

  if (!sessionForm.value.teacherId) {
    return 'Выберите преподавателя занятия.'
  }

  return ''
}

async function submitSession() {
  sessionError.value = validateSession()

  if (sessionError.value) return

  savingSession.value = true

  try {
    await createSession({
      groupId: Number(group.value.id),
      courseTopicId: Number(sessionForm.value.courseTopicId),
      teacherId: Number(sessionForm.value.teacherId),
      startTime: new Date(sessionForm.value.startTime).toISOString(),
      endTime: new Date(sessionForm.value.endTime).toISOString(),
      lessonTeacherText: sessionForm.value.lessonTeacherText.trim() || null,
      lessonStudentText: sessionForm.value.lessonStudentText.trim() || null,
      homeworkTeacherText: sessionForm.value.homeworkTeacherText.trim() || null,
      homeworkStudentText: sessionForm.value.homeworkStudentText.trim() || null,
      status: 0,
    })

    sessions.value = await getSessionsByGroup(group.value.id)
    showSessionForm.value = false
    resetSessionForm()
  } catch (err) {
    sessionError.value = err.message || 'Не удалось создать занятие.'
  } finally {
    savingSession.value = false
  }
}

async function runSessionAction(session, action) {
  sessionActionId.value = `${action}-${session.id}`
  sessionError.value = ''

  const actionMap = {
    start: startSession,
    complete: completeSession,
    cancel: cancelSession,
    delete: deleteSession,
  }

  try {
    await actionMap[action](session.id)
    sessions.value = await getSessionsByGroup(group.value.id)
  } catch (err) {
    sessionError.value = err.message || 'Не удалось выполнить действие с занятием.'
  } finally {
    sessionActionId.value = ''
  }
}

function openSession(session) {
  router.push(`/teacher/sessions/${session.id}`)
}

function getRankIcon(rank) {
  if (rank === 1) return '🥇'
  if (rank === 2) return '🥈'
  if (rank === 3) return '🥉'
  return rank
}

async function loadXpLeaderboard() {
  if (!group.value?.id) return

  leaderboardLoading.value = true
  leaderboardError.value = ''

  try {
    xpLeaderboard.value = await getGroupXpLeaderboard(group.value.id) || []
  } catch (err) {
    leaderboardError.value = err.message || 'Не удалось загрузить рейтинг группы.'
  } finally {
    leaderboardLoading.value = false
  }
}

onMounted(async () => {
  await loadGroupPage()
  await loadXpLeaderboard()
})
// 
</script>

<template>
  <main class="page-shell">
    <section class="page-container">
      <p v-if="loading" class="muted">Загрузка...</p>
      <p v-else-if="error" class="error-message">{{ error }}</p>

      <template v-else-if="group">
        <Breadcrumbs
          :items="[
            { label: `${course?.title || 'Курс'}`, to: `/teacher/courses/${group.courseId}` },
            { label: `${group.name || 'Группа не указана'}` },
          ]"
        />

        <section class="group-hero">
          <div>
            <span class="kicker">{{ getGroupStatusLabel(group.status) }}</span>
            <!-- <h1>{{ group.name }}</h1> -->
            <!-- <p>{{ course?.title || group.course?.title || 'Курс не указан' }}</p> -->
          </div>

          <div class="hero-actions">
            <RouterLink class="secondary-button" :to="`/teacher/courses/${group.courseId}`">
              Назад к курсу
            </RouterLink>
            <RouterLink class="secondary-button" :to="`/teacher/groups/${group.id}/edit`">
              Редактировать группу
            </RouterLink>
            <button
              v-if="statusAction"
              type="button"
              class="primary-button"
              :disabled="statusLoading || statusAction.disabled"
              @click="runGroupStatusAction"
            >
              {{ statusLoading ? 'Обновление...' : statusAction.label }}
            </button>
          </div>
        </section>

        <p v-if="statusAction?.disabled" class="muted">{{ statusAction.hint }}</p>
        <p v-if="actionError" class="error-message">{{ actionError }}</p>

        <nav class="page-tabs" aria-label="Разделы группы">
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

        <section v-if="activeTab === 'info'" class="info-panel">
          <h2>Информация о группе</h2>
          <dl class="facts-grid">
            <div>
              <dt>Преподаватель</dt>
              <dd>{{ formatTeacherName(group.teacher) || 'Не указан' }}</dd>
            </div>
            <div>
              <dt>Дата начала</dt>
              <dd>{{ formatFullDate(group.startDate) }}</dd>
            </div>
            <div>
              <dt>Дата окончания</dt>
              <dd>{{ formatFullDate(group.endDate) }}</dd>
            </div>
            <div>
              <dt>Максимум учеников</dt>
              <dd>{{ group.maxStudents }}</dd>
            </div>
            <div>
              <dt>Сейчас учеников</dt>
              <dd>{{ groupStudents.length }}</dd>
            </div>
          </dl>
        </section>

        <section v-if="activeTab === 'students'" class="info-panel">
          <div class="section-heading">
            <div>
              <h2>Ученики</h2>
            </div>

            <button
              v-if="canAddStudents"
              type="button"
              class="primary-button"
              @click="openStudentForm"
            >
              Добавить ученика
            </button>
          </div>

          <p v-if="!canAddStudents" class="muted">
            Добавлять учеников можно только при открытом наборе.
          </p>

          <form v-if="showStudentForm" class="inline-form" @submit.prevent="submitStudent">
            <label>
              <span>Ученик</span>
              <select v-model="selectedStudentId" :disabled="loadingStudents || !availableStudents.length">
                <option value="" disabled>Выберите ученика</option>
                <option v-for="student in availableStudents" :key="student.id" :value="student.id">
                  {{ student.name }} {{ student.surname }} · {{ student.phone }}
                </option>
              </select>
            </label>

            <div class="form-actions">
              <button type="submit" class="primary-button" :disabled="savingStudent || !availableStudents.length">
                {{ savingStudent ? 'Добавление...' : 'Добавить' }}
              </button>
              <button type="button" class="secondary-button" @click="showStudentForm = false">
                Отмена
              </button>
            </div>

            <p v-if="loadingStudents" class="muted">Загрузка учеников...</p>
            <p v-else-if="!availableStudents.length" class="muted">Нет учеников для добавления.</p>
            <p v-if="studentError" class="error-message">{{ studentError }}</p>
          </form>

          <article v-if="!groupStudents.length" class="empty-panel">
            Ученики пока не добавлены.
          </article>

          <div v-else class="student-list">
            <article v-for="item in groupStudents" :key="item.id" class="student-row">
              <div>
                <strong>{{ item.student?.name }} {{ item.student?.surname }}</strong>
                <p>
                  {{ item.student?.phone || 'Телефон не указан' }}
                  <span v-if="item.student?.email"> · {{ item.student.email }}</span>
                </p>
                <small>
                  Уровень {{ item.student?.level || 1 }} ·
                  {{ item.student?.totalPoints ?? item.student?.points ?? 0 }} XP
                </small>
              </div>
              <div>
                <span class="status-pill">{{ getGroupStudentStatusLabel(item.status) }}</span>
                <small>Добавлен: {{ formatFullDate(item.joinedAt) }}</small>
              </div>

              <div v-if="canManageGroup" class="student-actions">
                <button type="button" class="secondary-button" @click="openStudentHomeworkDrawer(item)">
                  Домашние задания
                </button>
                <button type="button" class="secondary-button" @click="openAchievementModal(item)">
                  Выдать достижение
                </button>
              </div>

              <div
                v-if="
                  canManageStudentStatuses &&
                  !['Left', 'Completed'].includes(normalizeGroupStudentStatus(item.status))
                "
                class="student-actions"
              >
                <button
                  v-if="normalizeGroupStudentStatus(item.status) === 'Active'"
                  type="button"
                  class="secondary-button"
                  :disabled="studentStatusActionId === `suspend-${item.id}`"
                  @click="runStudentStatusAction(item, 'suspend')"
                >
                  Приостановить
                </button>

                <button
                  v-if="normalizeGroupStudentStatus(item.status) === 'Suspended'"
                  type="button"
                  class="secondary-button"
                  :disabled="studentStatusActionId === `activate-${item.id}`"
                  @click="runStudentStatusAction(item, 'activate')"
                >
                  Активировать
                </button>

                <button
                  type="button"
                  class="danger-button"
                  :disabled="studentStatusActionId === `leave-${item.id}`"
                  @click="runStudentStatusAction(item, 'leave')"
                >
                  Отметить выбывшим
                </button>

                <button
                  type="button"
                  class="secondary-button"
                  :disabled="studentStatusActionId === `complete-${item.id}`"
                  @click="runStudentStatusAction(item, 'complete')"
                >
                  Завершить обучение
                </button>
              </div>
            </article>
          </div>

          <div v-if="achievementModalStudent" class="modal-backdrop" @click.self="closeAchievementModal">
            <form class="achievement-modal" @submit.prevent="submitAchievementGrant">
              <div class="drawer-heading">
                <div>
                  <span class="kicker">Достижение</span>
                  <h3>
                    {{ achievementModalStudent.student?.name }}
                    {{ achievementModalStudent.student?.surname }}
                  </h3>
                </div>
                <button type="button" class="secondary-button" @click="closeAchievementModal">
                  Закрыть
                </button>
              </div>

              <article v-if="!availableManualAchievements.length" class="empty-panel">
                Ручных достижений для этой группы пока нет.
              </article>

              <template v-else>
                <label>
                  <span>Достижение</span>
                  <select v-model="selectedAchievementId">
                    <option
                      v-for="achievement in availableManualAchievements"
                      :key="achievement.id"
                      :value="achievement.id"
                    >
                      {{ achievement.title }}
                      {{ achievement.courseId ? '· курс' : '· глобальное' }}
                    </option>
                  </select>
                </label>

                <div class="achievement-preview">
                  <div
                    v-for="achievement in availableManualAchievements.filter((item) => Number(item.id) === Number(selectedAchievementId))"
                    :key="achievement.id"
                    class="achievement-preview-card"
                  >
                    <div class="achievement-preview-icon" aria-hidden="true">
                      <AchievementIcon :icon="achievement.icon" />
                    </div>
                    <div>
                      <strong>{{ achievement.title }}</strong>
                      <p>{{ achievement.description }}</p>
                    </div>
                  </div>
                </div>

                <label>
                  <span>Комментарий</span>
                  <textarea
                    v-model="achievementComment"
                    rows="5"
                    placeholder="Например: отличный проект и помощь группе"
                  ></textarea>
                </label>

                <p v-if="achievementError" class="error-message">{{ achievementError }}</p>

                <div class="form-actions">
                  <button type="submit" class="primary-button" :disabled="achievementSaving">
                    {{ achievementSaving ? 'Выдача...' : 'Выдать достижение' }}
                  </button>
                  <button type="button" class="secondary-button" @click="closeAchievementModal">
                    Отмена
                  </button>
                </div>
              </template>
            </form>
          </div>

          <div v-if="studentHomeworkDrawer" class="modal-backdrop" @click.self="closeStudentHomeworkDrawer">
            <article class="student-homework-drawer">
              <div class="drawer-heading">
                <div>
                  <span class="kicker">Ученик</span>
                  <h3>
                    Домашние задания:
                    {{ studentHomeworkDrawer.student?.name }}
                    {{ studentHomeworkDrawer.student?.surname }}
                  </h3>
                </div>
                <button type="button" class="secondary-button" @click="closeStudentHomeworkDrawer">
                  Закрыть
                </button>
              </div>

              <nav class="homework-filter-tabs" aria-label="Фильтры домашних заданий ученика">
                <button
                  v-for="filter in studentHomeworkFilters"
                  :key="filter.id"
                  type="button"
                  :class="{ active: studentHomeworkFilter === filter.id }"
                  @click="studentHomeworkFilter = filter.id"
                >
                  {{ filter.label }}
                </button>
              </nav>

              <p v-if="studentHomeworkLoading" class="muted">Загрузка домашних заданий...</p>
              <p v-if="studentHomeworkError" class="error-message">{{ studentHomeworkError }}</p>
              <p v-if="studentHomeworkMessage" class="success-message">{{ studentHomeworkMessage }}</p>

              <article v-if="!studentHomeworkLoading && !filteredStudentHomeworkItems.length" class="empty-panel">
                По этому фильтру домашних заданий нет.
              </article>

              <div v-else class="student-homework-list">
                <article
                  v-for="item in filteredStudentHomeworkItems"
                  :key="item.groupHomeworkAssignmentId"
                  :class="[
                    'student-homework-card',
                    {
                      active:
                        selectedStudentHomework?.groupHomeworkAssignmentId === item.groupHomeworkAssignmentId,
                    },
                  ]"
                >
                  <div class="student-homework-main">
                    <span class="topic-label">{{ item.topicTitle || 'Тема не указана' }}</span>
                    <h4>{{ item.title }}</h4>
                    <p>
                      Дедлайн: {{ formatDateTime(item.dueDate) }} ·
                      {{ item.maxPoints }} баллов ·
                      {{ item.isRequired === false ? 'Необязательное' : 'Обязательное' }}
                    </p>
                    <small v-if="item.codeLanguage">Язык: {{ item.codeLanguage }}</small>
                  </div>

                  <div class="student-homework-side">
                    <span :class="getTeacherHomeworkStatusClass(item)">
                      {{ getTeacherHomeworkStatusLabel(item) }}
                    </span>
                    <small v-if="item.submission?.checkedAt">
                      Проверено: {{ formatDateTime(item.submission.checkedAt) }}
                    </small>
                    <small v-if="item.submission?.pointsAwarded !== null && item.submission?.pointsAwarded !== undefined">
                      {{ getHomeworkPointsLabel(item) }}
                    </small>
                    <button
                      type="button"
                      class="secondary-button"
                      :disabled="studentHomeworkActionId === `open-${item.homeworkAssignmentId}`"
                      @click="openStudentHomeworkAction(item)"
                    >
                      {{ getStudentHomeworkActionLabel(item) }}
                    </button>
                  </div>
                </article>
              </div>

              <section v-if="selectedStudentHomework" class="student-homework-review">
                <div class="drawer-heading">
                  <div>
                    <span class="kicker">
                      {{ selectedStudentHomework.requiresSubmission ? 'Работа ученика' : 'Очная проверка' }}
                    </span>
                    <h3>{{ selectedStudentHomework.title }}</h3>
                  </div>
                  <span :class="getTeacherHomeworkStatusClass(selectedStudentHomework)">
                    {{ getTeacherHomeworkStatusLabel(selectedStudentHomework) }}
                  </span>
                </div>

                <template v-if="selectedStudentHomework.requiresSubmission">
                  <article v-if="!selectedStudentSubmission" class="empty-panel">
                    Ученик ещё не отправлял работу по этому заданию.
                  </article>

                  <template v-else>
                    <section class="answer-box">
                      <span>Текстовый ответ</span>
                      <p>{{ selectedStudentSubmission.answerText || 'Ответ пустой.' }}</p>
                    </section>

                    <section class="answer-box">
                      <span>Код ученика</span>
                      <pre>{{ selectedStudentSubmission.answerCode || 'Код не отправлен.' }}</pre>
                    </section>

                    <div v-if="selectedStudentSubmissionAttempts.length > 1" class="attempt-list">
                      <h4>Попытки</h4>
                      <article
                        v-for="attempt in selectedStudentSubmissionAttempts"
                        :key="attempt.id"
                      >
                        <strong>Попытка {{ attempt.attemptNumber }}</strong>
                        <span>{{ attempt.pointsAwarded ?? 0 }} / {{ selectedStudentHomework.maxPoints }} баллов</span>
                      </article>
                    </div>

                    <div class="form-grid">
                      <label>
                        <span>Баллы</span>
                        <input
                          v-model.number="homeworkReviewDraft.pointsAwarded"
                          type="number"
                          min="0"
                          :max="selectedStudentHomework.maxPoints"
                        />
                      </label>
                    </div>

                    <label>
                      <span>Комментарий преподавателя</span>
                      <textarea v-model="homeworkReviewDraft.teacherComment" rows="5"></textarea>
                    </label>

                    <button
                      type="button"
                      class="primary-button"
                      :disabled="studentHomeworkActionId === `review-${selectedStudentSubmission.id}`"
                      @click="submitSelectedHomeworkReview"
                    >
                      {{
                        studentHomeworkActionId === `review-${selectedStudentSubmission.id}`
                          ? 'Сохранение...'
                          : 'Сохранить проверку'
                      }}
                    </button>
                  </template>
                </template>

                <template v-else>
                  <div class="form-grid">
                    <label>
                      <span>Баллы</span>
                      <input
                        v-model.number="offlineCheckDraft.pointsAwarded"
                        type="number"
                        min="0"
                        :max="selectedStudentHomework.maxPoints"
                      />
                    </label>
                  </div>

                  <label>
                    <span>Комментарий преподавателя</span>
                    <textarea v-model="offlineCheckDraft.teacherComment" rows="5"></textarea>
                  </label>

                  <button
                    type="button"
                    class="primary-button"
                    :disabled="studentHomeworkActionId === `offline-${selectedStudentHomework.homeworkAssignmentId}`"
                    @click="submitOfflineHomeworkCheck"
                  >
                    {{
                      studentHomeworkActionId === `offline-${selectedStudentHomework.homeworkAssignmentId}`
                        ? 'Сохранение...'
                        : 'Сохранить очную проверку'
                    }}
                  </button>
                </template>
              </section>
            </article>
          </div>
        </section>

        <section v-if="activeTab === 'progress'" class="info-panel">
          <div class="section-heading">
            <div>
              <h2>Прогресс по темам</h2>
              <p class="muted">Ручная отметка имеет приоритет над автоматическим правилом темы.</p>
            </div>
            <button type="button" class="secondary-button" @click="refreshTopicProgress">
              Пересчитать
            </button>
          </div>

          <p v-if="progressError" class="error-message">{{ progressError }}</p>

          <article v-if="!groupStudents.length" class="empty-panel">
            Ученики пока не добавлены.
          </article>

          <article v-else-if="!flatTopics.length" class="empty-panel">
            В курсе пока нет тем.
          </article>

          <div v-else class="progress-list">
            <article v-for="item in groupStudents" :key="item.id" class="progress-card">
              <div class="progress-heading">
                <div>
                  <strong>{{ item.student?.name }} {{ item.student?.surname }}</strong>
                  <p>{{ getStudentProgressPercent(item.studentId) }}% курса пройдено</p>
                </div>
                <span class="status-pill">{{ getGroupStudentStatusLabel(item.status) }}</span>
              </div>

              <div class="topic-progress-table">
                <article v-for="topic in flatTopics" :key="topic.id" class="topic-progress-row">
                  <div>
                    <strong>{{ topic.title }}</strong>
                    <small>
                      {{ getProgressStatusText(getProgressFor(item.studentId, topic.id)) }}
                      <span v-if="getProgressFor(item.studentId, topic.id)?.attendanceCompleted">
                        · посещаемость
                      </span>
                      <span v-if="getProgressFor(item.studentId, topic.id)?.homeworkCompleted">
                        · ДЗ
                      </span>
                      <span v-if="getProgressFor(item.studentId, topic.id)?.isManuallyCompleted">
                        · вручную
                      </span>
                    </small>
                    <small v-if="getTopicHomework(topic.id).length">
                      ДЗ:
                      <span
                        v-for="homeworkItem in getTopicHomework(topic.id)"
                        :key="homeworkItem.id"
                      >
                        {{ homeworkItem.title }}
                        ({{ homeworkItem.isRequired === false ? 'необязательное' : 'обязательное' }})
                      </span>
                    </small>
                    <small v-else-if="needsHomeworkWarning(topic)" class="warning-text">
                      Для этой темы выбрано прохождение по ДЗ, но обязательные домашние задания не добавлены.
                    </small>
                  </div>

                  <input
                    :value="getProgressComment(item.studentId, topic.id)"
                    type="text"
                    placeholder="Комментарий"
                    @input="setProgressComment(item.studentId, topic.id, $event.target.value)"
                  />

                  <button
                    type="button"
                    class="secondary-button"
                    :disabled="progressActionId === getProgressCommentKey(item.studentId, topic.id)"
                    @click="toggleManualProgress(item.studentId, topic.id)"
                  >
                    {{
                      getProgressFor(item.studentId, topic.id)?.isManuallyCompleted
                        ? 'Снять ручную отметку'
                        : 'Засчитать вручную'
                    }}
                  </button>
                </article>
              </div>
            </article>
          </div>
        </section>

        <GroupHomeworkAssignmentsBlock
          v-if="activeTab === 'homework'"
          :group-id="group.id"
          :course-id="group.courseId"
        />

        <section v-if="activeTab === 'sessions'" class="info-panel">
          <div class="section-heading">
            <div>
              <!-- <span class="kicker">Расписание</span> -->
              <h2>Занятия</h2>
            </div>

            <div class="schedule-actions">
              <div class="view-toggle" aria-label="Вид расписания">
                <button
                  type="button"
                  :class="{ active: scheduleView === 'list' }"
                  @click="scheduleView = 'list'"
                >
                  Список
                </button>
                <button
                  type="button"
                  :class="{ active: scheduleView === 'calendar' }"
                  @click="scheduleView = 'calendar'"
                >
                  Календарь
                </button>
              </div>

              <button
                type="button"
                class="primary-button"
                :disabled="!canCreateSessions"
                @click="openSessionForm"
              >
                Создать занятие
              </button>
            </div>
          </div>

          <p v-if="!canCreateSessions" class="muted">
            Для завершённой или архивной группы нельзя создавать занятия.
          </p>

          <form v-if="showSessionForm" class="session-form session-drawer" @submit.prevent="submitSession">
            <div class="drawer-heading">
              <div>
                <span class="kicker">Занятие</span>
                <h3>Создание занятия</h3>
              </div>
              <button type="button" class="secondary-button" @click="showSessionForm = false">
                Закрыть
              </button>
            </div>

            <div class="form-grid">
              <label>
                <span>Начало</span>
                <input v-model="sessionForm.startTime" type="datetime-local" />
              </label>

              <label>
                <span>Окончание</span>
                <input v-model="sessionForm.endTime" type="datetime-local" />
              </label>
            </div>

            <div class="form-grid">
              <label>
                <span>Тема или подтема</span>
                <select v-model="sessionForm.courseTopicId" :disabled="!topicOptions.length">
                  <option value="" disabled>Выберите тему</option>
                  <option v-for="topic in topicOptions" :key="topic.id" :value="topic.id">
                    {{ topic.label }}
                  </option>
                </select>
              </label>
            </div>

            <label>
              <span>Преподаватель занятия</span>
              <select v-model="sessionForm.teacherId">
                <option v-for="teacher in teacherOptions" :key="teacher.id" :value="teacher.id">
                  {{ teacher.name }} {{ teacher.surname }}
                </option>
              </select>
            </label>

            <section class="notebook-grid">
              <div>
                <span class="kicker">Урок</span>
                <label>
                  <span>Текст для преподавателя</span>
                  <textarea v-model="sessionForm.lessonTeacherText" rows="3"></textarea>
                </label>
                <label>
                  <span>Текст для ученика</span>
                  <textarea v-model="sessionForm.lessonStudentText" rows="3"></textarea>
                </label>
              </div>

              <div>
                <span class="kicker">Домашнее задание</span>
                <label>
                  <span>Текст для преподавателя</span>
                  <textarea v-model="sessionForm.homeworkTeacherText" rows="3"></textarea>
                </label>
                <label>
                  <span>Текст для ученика</span>
                  <textarea v-model="sessionForm.homeworkStudentText" rows="3"></textarea>
                </label>
              </div>
            </section>

            <div class="form-actions">
              <button type="submit" class="primary-button" :disabled="savingSession || !topicOptions.length">
                {{ savingSession ? 'Создание...' : 'Создать занятие' }}
              </button>
              <button type="button" class="secondary-button" @click="showSessionForm = false">
                Отмена
              </button>
            </div>
          </form>

          <p v-if="sessionError" class="error-message">{{ sessionError }}</p>

          <SessionCalendar
            v-if="scheduleView === 'calendar'"
            :sessions="sessions"
            @open-session="openSession"
            @create-session-on-date="openSessionFormOnDate"
          />

          <article v-else-if="!sessions.length" class="empty-panel">
            Занятия пока не созданы.
          </article>

          <div v-else class="session-list">
            <article v-for="session in sessions" :key="session.id" class="session-card">
              <div class="session-main">
                <span :class="getSessionClass(session.status)">
                  {{ getSessionStatusLabel(session.status) }}
                </span>
                <h3>{{ formatDateTime(session.startTime) }} - {{ formatTime(session.endTime) }}</h3>
                <p>{{ session.courseTopic?.title || 'Тема не указана' }}</p>
                <small>{{ formatTeacherName(session.teacher) || 'Преподаватель не указан' }}</small>
                <p v-if="session.lessonStudentText || session.homeworkStudentText" class="session-notes">
                  Рабочая тетрадь заполнена
                </p>
              </div>

              <div class="session-actions">
                <button type="button" class="secondary-button" @click="openSession(session)">
                  Открыть
                </button>
                <template v-if="normalizeSessionStatus(session.status) === 'Planned'">
                  <button
                    type="button"
                    class="secondary-button"
                    :disabled="sessionActionId === `start-${session.id}`"
                    @click="runSessionAction(session, 'start')"
                  >
                    Начать
                  </button>
                  <button
                    type="button"
                    class="secondary-button"
                    :disabled="sessionActionId === `cancel-${session.id}`"
                    @click="runSessionAction(session, 'cancel')"
                  >
                    Отменить
                  </button>
                  <button
                    type="button"
                    class="danger-button"
                    :disabled="sessionActionId === `delete-${session.id}`"
                    @click="runSessionAction(session, 'delete')"
                  >
                    Удалить
                  </button>
                </template>
                <button
                  v-else-if="normalizeSessionStatus(session.status) === 'InProgress'"
                  type="button"
                  class="secondary-button"
                  :disabled="sessionActionId === `complete-${session.id}`"
                  @click="runSessionAction(session, 'complete')"
                >
                  Завершить
                </button>
              </div>
            </article>
          </div>
        </section>

        <section v-if="activeTab === 'rating'" class="info-panel">
          <h2>Рейтинг</h2>
          
          <p v-if="leaderboardLoading" class="muted">Загрузка рейтинга...</p>
          <p v-else-if="leaderboardError" class="error-message">
            {{ leaderboardError }}
          </p>

          <table v-else-if="xpLeaderboard.length" class="leaderboard-table">
            <thead>
              <tr>
                <th>Место</th>
                <th>Ученик</th>
                <th>XP</th>
              </tr>
            </thead>

            <tbody>
              <tr v-for="student in xpLeaderboard" :key="student.studentId">
                <td class="rank-cell">{{ getRankIcon(student.rank) }}</td>
                <td>{{ student.studentName }} {{ student.studentSurname }}</td>
                <td>
                  <strong>{{ student.totalXp }} XP</strong>
                </td>
              </tr>
            </tbody>
          </table>

          <p v-else class="muted">В группе пока нет учеников для рейтинга.</p>

        </section>

      </template>
    </section>
  </main>
</template>

<style scoped>
.page-container,
.info-panel,
.student-list,
.session-list,
.progress-list,
.progress-card,
.topic-progress-table {
  display: grid;
  gap: 16px;
}

.group-hero,
.section-heading,
.student-row,
.session-card,
.progress-heading,
.topic-progress-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.group-hero {
  padding: 10px 0 4px;
}

.hero-actions,
.form-actions,
.session-actions,
.schedule-actions,
.student-actions,
.view-toggle,
.page-tabs {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.schedule-actions {
  align-items: center;
  justify-content: flex-end;
}

.view-toggle {
  gap: 0;
  padding: 3px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
}

.page-tabs {
  gap: 8px;
  padding: 8px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.view-toggle button {
  min-height: 34px;
  padding: 0 12px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: #607080;
  font: inherit;
  font-weight: 800;
}

.page-tabs button {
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

.view-toggle button.active {
  background: #245c55;
  color: #ffffff;
}

.page-tabs button.active {
  background: #245c55;
  color: #ffffff;
}

.kicker,
dt,
.muted,
label span,
small {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1 {
  color: #13202d;
  font-size: 38px;
  font-weight: 900;
  line-height: 1.08;
  margin: 6px 0;
}

h2,
h3,
dd,
strong {
  color: #172331;
}

.facts-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.facts-grid div,
.empty-panel,
.student-row,
.session-card,
.progress-card,
.topic-progress-row,
.inline-form,
.session-form {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.facts-grid div,
.empty-panel,
.student-row,
.session-card,
.progress-card,
.topic-progress-row,
.inline-form,
.session-form {
  padding: 16px;
}

.progress-card {
  background: #f8fbfa;
}

.topic-progress-table {
  gap: 10px;
}

.topic-progress-row {
  background: #ffffff;
}

.topic-progress-row > div {
  display: grid;
  gap: 4px;
  min-width: min(320px, 100%);
}

.topic-progress-row input {
  max-width: 280px;
}

.inline-form,
.session-form {
  display: grid;
  gap: 14px;
  background: #f8fbfa;
}

.session-drawer {
  position: fixed;
  top: 88px;
  right: 24px;
  z-index: 20;
  width: min(560px, calc(100vw - 48px));
  max-height: calc(100vh - 112px);
  overflow: auto;
  box-shadow: 0 24px 54px rgba(28, 56, 52, 0.22);
}

.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 35;
  display: grid;
  place-items: center;
  padding: 24px;
  background: rgba(19, 32, 45, 0.42);
}

.achievement-modal {
  width: min(560px, 100%);
  max-height: calc(100vh - 48px);
  display: grid;
  gap: 14px;
  overflow: auto;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 18px;
  background: #ffffff;
  box-shadow: 0 24px 54px rgba(19, 32, 45, 0.24);
}

.achievement-preview {
  display: grid;
  gap: 10px;
}

.achievement-preview-card {
  display: grid;
  grid-template-columns: 52px minmax(0, 1fr);
  gap: 12px;
  align-items: center;
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
}

.achievement-preview-icon {
  width: 52px;
  height: 52px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #e7f3f1;
  color: #245c55;
  font-size: 24px;
}

.achievement-preview-card p {
  margin: 4px 0 0;
  color: #607080;
}

.student-homework-drawer {
  width: min(980px, 100%);
  max-height: calc(100vh - 48px);
  display: grid;
  gap: 14px;
  overflow: auto;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 18px;
  background: #ffffff;
  box-shadow: 0 24px 54px rgba(19, 32, 45, 0.24);
}

.homework-filter-tabs {
  display: flex;
  gap: 8px;
  flex-wrap: wrap;
  padding: 8px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
}

.homework-filter-tabs button {
  min-height: 34px;
  border: 0;
  border-radius: 6px;
  padding: 0 12px;
  background: transparent;
  color: #607080;
  font: inherit;
  font-weight: 850;
}

.homework-filter-tabs button.active {
  background: #245c55;
  color: #ffffff;
}

.student-homework-list,
.student-homework-review,
.attempt-list {
  display: grid;
  gap: 12px;
}

.student-homework-card {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(180px, auto);
  gap: 14px;
  align-items: center;
  padding: 14px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.student-homework-card.active {
  border-color: #245c55;
  box-shadow: inset 3px 0 0 #245c55;
}

.student-homework-main,
.student-homework-side,
.answer-box {
  display: grid;
  gap: 7px;
}

.student-homework-side {
  justify-items: end;
}

.topic-label,
.answer-box span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.student-homework-main h4,
.student-homework-main p {
  margin: 0;
}

.student-homework-review {
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #f8fbfa;
}

.answer-box {
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.answer-box p {
  margin: 0;
  white-space: pre-wrap;
}

.answer-box pre {
  max-height: 260px;
  overflow: auto;
  margin: 0;
  padding: 10px;
  border-radius: 8px;
  background: #f2f6f5;
  color: #172331;
  white-space: pre-wrap;
}

.attempt-list article {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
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

.homework-status-NotSubmitted,
.homework-status-OfflineCheckRequired {
  background: #eef6f4;
  color: #245c55;
}

.homework-status-Submitted {
  background: #e8f1ff;
  color: #245aa8;
}

.homework-status-NeedsRevision {
  background: #fff4ce;
  color: #87620f;
}

.homework-status-Checked,
.homework-status-OfflineChecked {
  background: #e8f7ed;
  color: #227047;
}

.homework-status-Overdue {
  background: #ffe7e4;
  color: #a33a2f;
}

.drawer-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.notebook-grid {
  display: grid;
  gap: 12px;
}

.notebook-grid > div {
  display: grid;
  gap: 10px;
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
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
  min-height: 82px;
  padding: 10px 11px;
  resize: vertical;
}

.status-pill,
.session-status {
  display: inline-flex;
  align-items: center;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 13px;
  font-weight: 850;
}

.status-pill {
  background: #eef6f4;
  color: #245c55;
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

.session-main {
  display: grid;
  gap: 6px;
  min-width: min(420px, 100%);
}

.session-notes {
  color: #607080;
}

.warning-text {
  color: #9a5a12;
}

.danger-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 42px;
  padding: 0 14px;
  border: 1px solid #ffc8c1;
  border-radius: 8px;
  background: #fff7f6;
  color: #a33a2f;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

button {
  cursor: pointer;
}

button:disabled,
select:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

@media (max-width: 900px) {
  .facts-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 620px) {
  .facts-grid,
  .form-grid,
  .student-homework-card {
    grid-template-columns: 1fr;
  }

  .student-homework-side {
    justify-items: start;
  }

  h1 {
    font-size: 30px;
  }
}

.leaderboard-table {
  width: 100%;
  overflow: hidden;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  border-collapse: separate;
  border-spacing: 0;
  background: #ffffff;
}

.leaderboard-table th,
.leaderboard-table td {
  padding: 14px 16px;
  border-bottom: 1px solid #dce6e2;
  text-align: left;
}

.leaderboard-table th {
  color: #607080;
  background: #f5f8f7;
  font-size: 13px;
  font-weight: 900;
}

.leaderboard-table tr:last-child td {
  border-bottom: none;
}

.rank-cell {
  width: 90px;
  font-size: 20px;
  font-weight: 900;
}
</style>
