import { apiFetch } from './apiClient'

export function getSessions() {
  return apiFetch('/api/sessions')
}

export function getSession(id) {
  return apiFetch(`/api/sessions/${id}`)
}

export function getSessionsByGroup(groupId) {
  return apiFetch(`/api/sessions/group/${groupId}`)
}

export function createSession(payload) {
  return apiFetch('/api/sessions', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateSession(id, payload) {
  return apiFetch(`/api/sessions/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function startSession(id) {
  return apiFetch(`/api/sessions/${id}/start`, {
    method: 'PATCH',
  })
}

export function completeSession(id) {
  return apiFetch(`/api/sessions/${id}/complete`, {
    method: 'PATCH',
  })
}

export function cancelSession(id) {
  return apiFetch(`/api/sessions/${id}/cancel`, {
    method: 'PATCH',
  })
}

export function deleteSession(id) {
  return apiFetch(`/api/sessions/${id}`, {
    method: 'DELETE',
  })
}
