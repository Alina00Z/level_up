import { apiFetch } from './apiClient'

export function getAchievements() {
  return apiFetch('/api/achievements')
}

export function getAchievement(id) {
  return apiFetch(`/api/achievements/${id}`)
}

export function getStudentAchievements(studentId) {
  return apiFetch(`/api/students/${studentId}/achievements`)
}

export function createAchievement(payload) {
  return apiFetch('/api/achievements', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateAchievement(id, payload) {
  return apiFetch(`/api/achievements/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deactivateAchievement(id) {
  return apiFetch(`/api/achievements/${id}/deactivate`, {
    method: 'PATCH',
  })
}

export function activateAchievement(id) {
  return apiFetch(`/api/achievements/${id}/activate`, {
    method: 'PATCH',
  })
}

export function deleteAchievement(id) {
  return apiFetch(`/api/achievements/${id}`, {
    method: 'DELETE',
  })
}

export function grantAchievement(studentId, achievementId, payload = {}) {
  return apiFetch(`/api/students/${studentId}/achievements/${achievementId}/grant`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}
