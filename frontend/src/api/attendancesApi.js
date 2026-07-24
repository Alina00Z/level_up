import { apiFetch } from './apiClient'

export function getAttendancesBySession(sessionId) {
  return apiFetch(`/api/attendances/session/${sessionId}`)
}

export function getAttendancesByStudent(studentId) {
  return apiFetch(`/api/attendances/student/${studentId}`)
}

export function markAttendance(payload) {
  return apiFetch('/api/attendances', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateAttendance(id, payload) {
  return apiFetch(`/api/attendances/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deleteAttendance(id) {
  return apiFetch(`/api/attendances/${id}`, {
    method: 'DELETE',
  })
}
