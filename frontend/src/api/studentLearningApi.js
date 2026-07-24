import { getStudentAchievements } from './achievementsApi'
import { getAttendancesByStudent } from './attendancesApi'
import { getCourse } from './coursesApi'
import { getGroup } from './groupsApi'
import { getMyTopicHomeworksWithDeadlines, getStudentHomeworkSubmissions } from './homeworkApi'
import { getSessionsByGroup } from './sessionsApi'
import { getStudentPointHistory, getStudentPoints } from './studentPointsApi'
import { getGroupStudentsByStudent, getMyTopicProgress, getStudent } from './studentsApi'
import {
  normalizeHomeworkSubmissionStatus,
  normalizeSessionStatus,
} from '../utils/statusLabels'

export function getLatestHomeworkSubmission(item) {
  return [...(item.submissions || [])]
    .sort((first, second) => Number(second.attemptNumber) - Number(first.attemptNumber))[0] || null
}

export function getHomeworkAttempts(item) {
  return [...(item.submissions || [])]
    .sort((first, second) => Number(second.attemptNumber) - Number(first.attemptNumber))
}

export function canSubmitHomework(item) {
  if (!item.assignment?.requiresSubmission) return false

  const latest = getLatestHomeworkSubmission(item)
  const status = normalizeHomeworkSubmissionStatus(latest?.status)

  if (!latest) return true
  if (status === 'NeedsRevision') return true
  if (status === 'Checked' && Number(latest.pointsAwarded) < Number(item.assignment.maxPoints)) return true

  return false
}

export function isHomeworkReadonly(item) {
  if (!item.assignment?.requiresSubmission) return true

  const latest = getLatestHomeworkSubmission(item)
  const status = normalizeHomeworkSubmissionStatus(latest?.status)

  if (!latest) return false
  if (status === 'Submitted') return true
  if (status === 'NeedsRevision') return false
  if (status === 'Checked') {
    return Number(latest.pointsAwarded) >= Number(item.assignment.maxPoints)
  }

  return !canSubmitHomework(item)
}

export function getHomeworkStateText(item) {
  const latest = getLatestHomeworkSubmission(item)
  const status = normalizeHomeworkSubmissionStatus(latest?.status)

  if (!latest) return ''
  if (status === 'Submitted') return 'Работа отправлена и ожидает проверки.'
  if (status === 'NeedsRevision') return 'Преподаватель попросил исправить работу. Можно отправить новую попытку.'
  if (status === 'Checked' && Number(latest.pointsAwarded) >= Number(item.assignment.maxPoints)) {
    return 'Работа проверена на максимальный балл.'
  }
  if (status === 'Checked') return 'Работа проверена. Можно отправить исправление.'

  return ''
}

export function getAttendanceRate(attendances) {
  if (!attendances.length) return 0

  const presentCount = attendances.filter((item) => item.status === 0 || item.status === 2).length
  return Math.round((presentCount / attendances.length) * 100)
}

export function getStudentProgress(student, pointSummary) {
  if (pointSummary?.progressToNextLevel !== undefined) {
    return pointSummary.progressToNextLevel
  }

  if (student?.progressToNextLevel !== undefined) {
    return student.progressToNextLevel
  }

  return Math.min(100, Math.round(((student?.totalPoints || student?.points || 0) / 1600) * 100))
}

export function buildStudentCalendarEvents({ groups, sessions, homeworkItems }) {
  const sessionEvents = sessions.map((session) => {
    const group = session.group || groups.find((item) => Number(item.id) === Number(session.groupId))

    return {
      id: `session-${session.id}`,
      type: 'session',
      date: session.startTime,
      title: session.courseTopic?.title || 'Занятие',
      group,
      course: group?.course,
      session,
      status: normalizeSessionStatus(session.status),
    }
  })

  const homeworkEvents = homeworkItems
    .filter((item) => item.assignment?.dueDate)
    .map((item) => {
      const latest = getLatestHomeworkSubmission(item)
      const status = normalizeHomeworkSubmissionStatus(latest?.status) || 'NotSubmitted'
      const isOverdue = status !== 'Checked' && new Date(item.assignment.dueDate) < new Date()

      return {
        id: `homework-${item.assignment.id}`,
        type: 'homework',
        date: item.assignment.dueDate,
        title: item.assignment.title,
        group: item.group,
        course: item.group?.course,
        homeworkItem: item,
        courseId: item.group?.courseId || item.group?.course?.id,
        topicId: item.assignment.courseTopicId,
        status: isOverdue ? 'overdue' : status,
      }
    })

  return [...sessionEvents, ...homeworkEvents]
}

export function flattenTopics(topics = []) {
  return topics.flatMap((topic) => [
    topic,
    ...flattenTopics(topic.subtopics || []),
  ])
}

export function buildTopicProgressMap(progressItems = []) {
  return new Map(
    progressItems.map((item) => [
      Number(item.courseTopicId),
      item,
    ])
  )
}

export function getTopicProgressPercent(topics = [], progressItems = []) {
  const flatTopics = flattenTopics(topics)

  if (!flatTopics.length) return 0

  const progressMap = buildTopicProgressMap(progressItems)
  const completedCount = flatTopics.filter((topic) =>
    progressMap.get(Number(topic.id))?.isCompleted
  ).length

  return Math.round((completedCount / flatTopics.length) * 100)
}

export async function loadStudentCoursesData(studentId, currentUser = null) {
  const learningData = await loadStudentLearningData(studentId, currentUser)
  const courseIds = Array.from(new Set(
    learningData.groups
      .map((group) => group.courseId || group.course?.id)
      .filter(Boolean)
      .map(Number)
  ))

  const courseDetails = await Promise.all(
    courseIds.map(async (courseId) => {
      const [course, progress] = await Promise.all([
        getCourse(courseId),
        getMyTopicProgress(courseId).catch(() => []),
      ])

      return {
        course,
        progress: progress || [],
      }
    })
  )

  const courseDetailsById = new Map(
    courseDetails.map((item) => [Number(item.course.id), item])
  )

  const courses = learningData.groups.map((group) => {
    const courseId = Number(group.courseId || group.course?.id)
    const details = courseDetailsById.get(courseId)
    const course = details?.course || group.course || {}
    const progress = details?.progress || []
    const sessions = learningData.sessions.filter((session) =>
      Number(session.groupId) === Number(group.id)
    )
    const homeworkItems = learningData.homeworkItems.filter((item) =>
      Number(item.group?.id) === Number(group.id)
    )
    const membership = learningData.memberships.find((item) =>
      Number(item.groupId) === Number(group.id)
    )

    return {
      id: `${courseId}-${group.id}`,
      course,
      group,
      membership,
      sessions,
      homeworkItems,
      progress,
      progressPercent: getTopicProgressPercent(course.topics || [], progress),
    }
  })

  return {
    ...learningData,
    courses,
  }
}

export async function loadStudentLearningData(studentId, currentUser = null) {
  const [
    studentData,
    membershipsData,
    attendancesData,
    pointsData,
    pointHistoryData,
    achievementsData,
  ] = await Promise.all([
    getStudent(studentId),
    getGroupStudentsByStudent(studentId),
    getAttendancesByStudent(studentId),
    getStudentPoints(studentId),
    getStudentPointHistory(studentId),
    getStudentAchievements(studentId),
  ])

  const memberships = membershipsData || []
  const rawGroups = (await Promise.all(
    memberships.map((membership) => getGroup(membership.groupId))
  )).filter(Boolean)
  const courseIds = Array.from(new Set(
    rawGroups
      .map((group) => group.courseId || group.course?.id)
      .filter(Boolean)
      .map(Number)
  ))
  const courseDetails = await Promise.all(courseIds.map((courseId) => getCourse(courseId)))
  const coursesById = new Map(courseDetails.map((course) => [Number(course.id), course]))
  const groups = rawGroups.map((group) => ({
    ...group,
    course: coursesById.get(Number(group.courseId || group.course?.id)) || group.course,
  }))

  const groupsById = new Map(groups.map((group) => [Number(group.id), group]))
  const sessionLists = await Promise.all(
    groups.map(async (group) => {
      const groupSessions = await getSessionsByGroup(group.id)
      return (groupSessions || []).map((session) => ({
        ...session,
        group: session.group || group,
      }))
    })
  )

  const sessions = sessionLists.flat().filter(Boolean)

  const groupTopicPairs = groups.flatMap((group) =>
    flattenTopics(group.course?.topics || [])
      .map((topic) => ({ group, topic }))
  )

  const seenTopicIds = Array.from(new Set(groupTopicPairs.map((item) => Number(item.topic.id))))
  const topicHomeworkLists = await Promise.all(
    seenTopicIds.map(async (topicId) => ({
      topicId,
      homeworks: await getMyTopicHomeworksWithDeadlines(topicId).catch(() => []),
    }))
  )

  const topicHomeworksById = new Map(
    topicHomeworkLists.map((item) => [Number(item.topicId), item.homeworks || []])
  )

  const homeworkItems = (await Promise.all(
    groupTopicPairs.flatMap(({ group, topic }) =>
      (topicHomeworksById.get(Number(topic.id)) || [])
        .filter((assignment) =>
          Number(assignment.groupId) === Number(group.id) ||
          assignment.dueDates?.some((dueDate) => Number(dueDate.groupId) === Number(group.id))
        )
        .map(async (assignment) => {
          const groupDueDate = assignment.dueDates?.find((dueDate) =>
            Number(dueDate.groupId) === Number(group.id)
          )
          const normalizedAssignment = {
            id: assignment.homeworkAssignmentId || assignment.id,
            courseTopicId: assignment.courseTopicId,
            title: assignment.title,
            studentText: assignment.studentText,
            maxPoints: assignment.maxPoints,
            isRequired: assignment.isRequired,
            requiresSubmission: assignment.requiresSubmission,
            codeLanguage: assignment.codeLanguage,
            starterCode: assignment.starterCode,
            dueDate: assignment.dueDate || groupDueDate?.dueDate || null,
            groupHomeworkAssignmentId:
              assignment.groupHomeworkAssignmentId || groupDueDate?.groupHomeworkAssignmentId || null,
          }
          const submissions = await getStudentHomeworkSubmissions(normalizedAssignment.id, studentId)

          return {
            assignment: normalizedAssignment,
            submissions: submissions || [],
            topic,
            group,
          }
        })
    )
  )).filter(Boolean)

  return {
    student: {
      ...(currentUser || {}),
      ...studentData,
    },
    memberships,
    groups,
    sessions,
    attendances: attendancesData || [],
    pointSummary: pointsData || null,
    pointHistory: pointHistoryData || [],
    achievements: achievementsData || [],
    homeworkItems,
    calendarEvents: buildStudentCalendarEvents({ groups, sessions, homeworkItems }),
  }
}
