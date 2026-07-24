import { apiFetch } from './apiClient'

export function getRoadmapSections(courseId) {
  return apiFetch(`/api/courses/${courseId}/roadmap-sections`, {
    cache: 'no-store',
  })
}

export function createRoadmapSection(courseId, payload) {
  return apiFetch(`/api/courses/${courseId}/roadmap-sections`, {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateRoadmapSection(id, payload) {
  return apiFetch(`/api/roadmap-sections/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deleteRoadmapSection(id) {
  return apiFetch(`/api/roadmap-sections/${id}`, {
    method: 'DELETE',
  })
}
