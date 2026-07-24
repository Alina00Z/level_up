import { apiFetch } from './apiClient'

export function getTeachers() {
  return apiFetch('/api/teachers')
}

export function getTeacher(id) {
  return apiFetch(`/api/teachers/${id}`)
}
