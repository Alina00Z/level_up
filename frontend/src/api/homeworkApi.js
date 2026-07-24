import { apiFetch } from './apiClient'

export function getHomeworkBySession(sessionId) {
  return apiFetch(`/api/homework/session/${sessionId}`)
}

export function getHomeworkByTopic(topicId) {
  return apiFetch(`/api/homework/topic/${topicId}`)
}

export function getHomeworkByCourse(courseId) {
  return apiFetch(`/api/homework/course/${courseId}/assignments`)
}

export function createTopicHomeworkAssignment(topicId, payload) {
  return apiFetch(`/api/homework/topic/${topicId}/assignments`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function createHomeworkAssignment(payload) {
  return apiFetch('/api/homework/assignments', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateHomeworkAssignment(id, payload) {
  return apiFetch(`/api/homework/assignments/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deleteHomeworkAssignment(id) {
  return apiFetch(`/api/homework/assignments/${id}`, {
    method: 'DELETE',
  })
}

export function getHomeworkSubmissions(homeworkAssignmentId) {
  return apiFetch(`/api/homework/submissions/homework/${homeworkAssignmentId}`)
}

export function getStudentHomeworkSubmissions(homeworkAssignmentId, studentId) {
  return apiFetch(`/api/homework/submissions/homework/${homeworkAssignmentId}/student/${studentId}`)
}

export function getHomeworkSubmissionVersions(submissionId) {
  return apiFetch(`/api/homework/submissions/${submissionId}/versions`)
}

export function submitHomework(payload) {
  return apiFetch('/api/homework/submissions/submit', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function reviewHomeworkSubmission(submissionId, payload) {
  return apiFetch(`/api/homework/submissions/${submissionId}/review`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function offlineCheckHomework(payload) {
  return apiFetch('/api/homework/submissions/offline-check', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function getMyTopicHomeworksWithDeadlines(topicId) {
  return apiFetch(`/api/grouphomeworkassignments/me/topic/${topicId}`)
}

export function assignHomeworkToGroup(payload) {
  return apiFetch('/api/grouphomeworkassignments', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function getGroupHomeworkDeadlines(groupId) {
  return apiFetch(`/api/grouphomeworkassignments/group/${groupId}`)
}

export function getAvailableGroupHomework(groupId) {
  return apiFetch(`/api/group-homework-assignments/group/${groupId}/available`)
}

export function updateGroupHomeworkDueDate(id, payload) {
  return apiFetch(`/api/grouphomeworkassignments/${id}/due-date`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function unassignHomeworkFromGroup(id) {
  return apiFetch(`/api/grouphomeworkassignments/${id}`, {
    method: 'DELETE',
  })
}
