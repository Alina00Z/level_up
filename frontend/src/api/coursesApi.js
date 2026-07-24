import { apiFetch, publicFetch } from './apiClient'

export function getPublicCourses() {
  return publicFetch('/api/courses/public')
}

export function getPublicCourse(id) {
  return publicFetch(`/api/courses/public/${id}`)
}

export function getMyCourses() {
  return apiFetch('/api/courses/my')
}

export function getCourse(id) {
  return apiFetch(`/api/courses/${id}`)
}

export function createCourse(payload) {
  return apiFetch('/api/courses', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function updateCourse(id, payload) {
  return apiFetch(`/api/courses/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  })
}

export function publishCourse(id) {
  return apiFetch(`/api/courses/${id}/publish`, {
    method: 'PATCH',
  })
}

export function unpublishCourse(id) {
  return apiFetch(`/api/courses/${id}/unpublish`, {
    method: 'PATCH',
  })
}

export function getCourseTeachers(courseId) {
  return apiFetch(`/api/courses/${courseId}/teachers`)
}

export function addTeacherToCourse(courseId, teacherId) {
  return apiFetch(`/api/courses/${courseId}/teachers/${teacherId}`, {
    method: 'POST',
  })
}

export function removeTeacherFromCourse(courseId, teacherId) {
  return apiFetch(`/api/courses/${courseId}/teachers/${teacherId}`, {
    method: 'DELETE',
  })
}
