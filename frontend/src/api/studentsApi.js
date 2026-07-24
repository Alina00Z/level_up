import { apiFetch } from './apiClient'
export {
  addStudentToGroup,
  getAllGroupStudents,
  getGroupStudents,
  getGroupStudentsByStudent,
} from './groupStudentsApi'

export function getStudents() {
  return apiFetch('/api/students')
}

export function getStudent(id) {
  return apiFetch(`/api/students/${id}`)
}

export function getMyTopicProgress(courseId) {
  return apiFetch(`/api/students/me/courses/${courseId}/topic-progress`)
}

export function updateMyTopicProgress(topicId, payload) {
  return apiFetch(`/api/students/me/topics/${topicId}/progress`, {
    method: 'PATCH',
    body: JSON.stringify(payload),
  })
}

export function getMyTopicNote(topicId) {
  return apiFetch(`/api/students/me/topics/${topicId}/note`)
}

export function saveMyTopicNote(topicId, payload) {
  return apiFetch(`/api/students/me/topics/${topicId}/note`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function getStudentCourseTopicProgress(studentId, courseId) {
  return apiFetch(`/api/student-topic-progress/student/${studentId}/course/${courseId}`)
}

export function getGroupTopicProgress(groupId) {
  return apiFetch(`/api/student-topic-progress/group/${groupId}`)
}

export function setManualTopicProgress(studentId, topicId, payload) {
  return apiFetch(`/api/student-topic-progress/student/${studentId}/topics/${topicId}/manual`, {
    method: 'PATCH',
    body: JSON.stringify(payload),
  })
}

export function recalculateStudentCourseTopicProgress(studentId, courseId) {
  return apiFetch(`/api/student-topic-progress/student/${studentId}/course/${courseId}/recalculate`, {
    method: 'POST',
  })
}
