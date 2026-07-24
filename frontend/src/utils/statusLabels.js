export const difficultyLabels = {
  1: 'Очень легко',
  2: 'Легко',
  3: 'Средне',
  4: 'Сложно',
  5: 'Очень сложно',
}

export const groupStatusLabels = {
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

export const attendanceStatusLabels = {
  0: 'Присутствовал',
  1: 'Отсутствовал',
  2: 'Опоздал',
  3: 'Уважительная причина',
  Present: 'Присутствовал',
  Absent: 'Отсутствовал',
  Late: 'Опоздал',
  Excused: 'Уважительная причина',
}

export const groupStudentStatusLabels = {
  0: 'Активен',
  1: 'Приостановлен',
  2: 'Выбыл',
  3: 'Завершил',
  Active: 'Активен',
  Suspended: 'Приостановлен',
  Left: 'Выбыл',
  Completed: 'Завершил',
}

export const sessionStatusLabels = {
  0: 'Запланировано',
  1: 'Идёт занятие',
  2: 'Завершено',
  3: 'Отменено',
  Planned: 'Запланировано',
  InProgress: 'Идёт занятие',
  Completed: 'Завершено',
  Cancelled: 'Отменено',
}

export const pointReasonLabels = {
  0: 'Посещаемость',
  1: 'Домашнее задание',
  2: 'Бонус',
  3: 'Вручную',
  4: 'Достижение',
  5: 'Списание',
  Attendance: 'Посещаемость',
  Homework: 'Домашнее задание',
  Bonus: 'Бонус',
  Manual: 'Вручную',
  Achievement: 'Достижение',
  Penalty: 'Списание',
}

export const homeworkSubmissionStatusLabels = {
  0: 'Не сдано',
  1: 'Ожидает проверки',
  2: 'Проверено',
  3: 'Нужно исправить',
  NotSubmitted: 'Не сдано',
  Submitted: 'Ожидает проверки',
  Checked: 'Проверено',
  NeedsRevision: 'Нужно исправить',
}

export const topicCompletionRuleLabels = {
  0: 'Вручную',
  1: 'По посещаемости',
  2: 'По домашнему заданию',
  3: 'ДЗ и посещаемость',
  Manual: 'Вручную',
  Attendance: 'По посещаемости',
  Homework: 'По домашнему заданию',
  HomeworkAndAttendance: 'ДЗ и посещаемость',
}

export const achievementConditionTypeLabels = {
  0: 'Вручную',
  1: 'Баллы',
  2: 'Посещаемость',
  3: 'Домашние задания',
  4: 'Пройденные темы',
  5: 'Завершение курса',
  6: 'Идеальная посещаемость',
  Manual: 'Вручную',
  TotalPoints: 'Баллы',
  AttendanceCount: 'Посещаемость',
  HomeworkCount: 'Домашние задания',
  CompletedTopicsCount: 'Пройденные темы',
  CompletedCourse: 'Завершение курса',
  PerfectAttendance: 'Идеальная посещаемость',
}

export function normalizeStatus(status) {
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

export function normalizeSessionStatus(status) {
  if (typeof status === 'number') {
    return {
      0: 'Planned',
      1: 'InProgress',
      2: 'Completed',
      3: 'Cancelled',
    }[status]
  }

  return status
}

export function normalizeGroupStudentStatus(status) {
  if (typeof status === 'number') {
    return {
      0: 'Active',
      1: 'Suspended',
      2: 'Left',
      3: 'Completed',
    }[status]
  }

  return status
}

export function normalizeAttendanceStatus(status) {
  if (typeof status === 'number') {
    return {
      0: 'Present',
      1: 'Absent',
      2: 'Late',
      3: 'Excused',
    }[status]
  }

  return status
}

export function normalizeHomeworkSubmissionStatus(status) {
  if (typeof status === 'number') {
    return {
      0: 'NotSubmitted',
      1: 'Submitted',
      2: 'Checked',
      3: 'NeedsRevision',
    }[status]
  }

  return status
}

export function normalizeTopicCompletionRule(rule) {
  if (typeof rule === 'number') {
    return {
      0: 'Manual',
      1: 'Attendance',
      2: 'Homework',
      3: 'HomeworkAndAttendance',
    }[rule]
  }

  return rule
}

export function normalizeAchievementConditionType(conditionType) {
  if (typeof conditionType === 'number') {
    return {
      0: 'Manual',
      1: 'TotalPoints',
      2: 'AttendanceCount',
      3: 'HomeworkCount',
      4: 'CompletedTopicsCount',
      5: 'CompletedCourse',
      6: 'PerfectAttendance',
    }[conditionType]
  }

  return conditionType
}

export function getDifficultyLabel(value) {
  return difficultyLabels[value] || 'Не указана'
}

export function getGroupStatusLabel(status) {
  return groupStatusLabels[status] || groupStatusLabels[normalizeStatus(status)] || 'Статус не указан'
}

export function getSessionStatusLabel(status) {
  return sessionStatusLabels[status] || sessionStatusLabels[normalizeSessionStatus(status)] || 'Статус не указан'
}

export function getGroupStudentStatusLabel(status) {
  return groupStudentStatusLabels[status] ||
    groupStudentStatusLabels[normalizeGroupStudentStatus(status)] ||
    'Статус не указан'
}

export function getAttendanceStatusLabel(status) {
  return attendanceStatusLabels[status] ||
    attendanceStatusLabels[normalizeAttendanceStatus(status)] ||
    'Не отмечено'
}

export function getPointReasonLabel(reason) {
  return pointReasonLabels[reason] || 'Активность'
}

export function getHomeworkSubmissionStatusLabel(status) {
  return homeworkSubmissionStatusLabels[status] ||
    homeworkSubmissionStatusLabels[normalizeHomeworkSubmissionStatus(status)] ||
    'Не сдано'
}

export function getTopicCompletionRuleLabel(rule) {
  return topicCompletionRuleLabels[rule] ||
    topicCompletionRuleLabels[normalizeTopicCompletionRule(rule)] ||
    'По посещаемости'
}

export function getAchievementConditionTypeLabel(conditionType) {
  return achievementConditionTypeLabels[conditionType] ||
    achievementConditionTypeLabels[normalizeAchievementConditionType(conditionType)] ||
    'Условие'
}
