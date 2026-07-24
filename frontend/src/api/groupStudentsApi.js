import { apiFetch } from './apiClient'

export function getAllGroupStudents() {
  return apiFetch('/api/groupstudents')
}

export function getStudentsByGroup(groupId) {
  return apiFetch(`/api/groupstudents/group/${groupId}`)
}

export function getGroupStudents(groupId) {
  return getStudentsByGroup(groupId)
}

export function getStudentHomeworkInGroup(groupId, studentId) {
  return apiFetch(`/api/groups/${groupId}/students/${studentId}/homework`)
}

export async function getGroupStudentsByStudent(studentId) {
  // TODO: заменить на backend endpoint GET /api/groupstudents/student/{studentId}, если он будет добавлен.
  const groupStudents = await getAllGroupStudents()
  return (groupStudents || []).filter((item) => Number(item.studentId) === Number(studentId))
}

export function addStudentToGroup(payload) {
  return apiFetch('/api/groupstudents', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function suspendStudentInGroup(id) {
  return apiFetch(`/api/groupstudents/${id}/suspend`, {
    method: 'PATCH',
  })
}

export function activateStudentInGroup(id) {
  return apiFetch(`/api/groupstudents/${id}/activate`, {
    method: 'PATCH',
  })
}

export function markStudentAsLeft(id) {
  return apiFetch(`/api/groupstudents/${id}/leave`, {
    method: 'PATCH',
  })
}

export function completeStudentInGroup(id) {
  return apiFetch(`/api/groupstudents/${id}/complete`, {
    method: 'PATCH',
  })
}

export function removeStudentFromGroup(id) {
  return apiFetch(`/api/groupstudents/${id}`, {
    method: 'DELETE',
  })
}
