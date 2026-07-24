import { apiFetch } from './apiClient'

export function getTopicsByCourse(courseId) {
  return apiFetch(`/api/coursetopics/course/${courseId}`)
}

export function getTopic(id) {
  return apiFetch(`/api/coursetopics/${id}`)
}

export function createTopic(payload) {
  return apiFetch('/api/coursetopics', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateTopic(id, payload) {
  return apiFetch(`/api/coursetopics/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function updateTopicLessonTexts(id, payload) {
  return apiFetch(`/api/coursetopics/${id}/lesson-texts`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function deleteTopic(id) {
  return apiFetch(`/api/coursetopics/${id}`, {
    method: 'DELETE',
  })
}
