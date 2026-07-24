import { apiFetch } from './apiClient'

export function getStudentPoints(studentId) {
  return apiFetch(`/api/studentpoints/${studentId}`)
}

export function getStudentPointHistory(studentId) {
  return apiFetch(`/api/studentpoints/${studentId}/history`)
}

export function addStudentPoints(payload) {
  return apiFetch('/api/studentpoints/add', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function removeStudentPoints(payload) {
  return apiFetch('/api/studentpoints/remove', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}
