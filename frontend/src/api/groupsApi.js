import { apiFetch, publicFetch } from './apiClient'

export function getGroups() {
  return apiFetch('/api/groups')
}

export function getGroup(id) {
  return apiFetch(`/api/groups/${id}`)
}

export async function getGroupsByCourse(courseId) {
  // TODO: заменить на защищённый backend endpoint GET /api/groups/course/{courseId}, если он будет добавлен.
  const groups = await getGroups()
  return (groups || []).filter((group) => Number(group.courseId) === Number(courseId))
}

export function getPublicGroupsByCourse(courseId) {
  return publicFetch(`/api/groups/public/course/${courseId}`)
}

export function createGroup(payload) {
  return apiFetch('/api/groups', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateGroup(id, payload) {
  return apiFetch(`/api/groups/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function openEnrollment(id) {
  return apiFetch(`/api/groups/${id}/open-enrollment`, {
    method: 'PATCH',
  })
}

export function closeEnrollment(id) {
  return apiFetch(`/api/groups/${id}/close-enrollment`, {
    method: 'PATCH',
  })
}

export function startGroup(id) {
  return apiFetch(`/api/groups/${id}/start`, {
    method: 'PATCH',
  })
}

export function completeGroup(id) {
  return apiFetch(`/api/groups/${id}/complete`, {
    method: 'PATCH',
  })
}

export function archiveGroup(id) {
  return apiFetch(`/api/groups/${id}/archive`, {
    method: 'PATCH',
  })
}

export async function getGroupXpLeaderboard(groupId) {
  return await apiFetch(`/api/groups/${groupId}/xp-leaderboard`)
}
