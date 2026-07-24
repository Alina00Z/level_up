import { apiFetch } from './apiClient'

export function getStudentGrowthDashboard() {
  return apiFetch('/api/gamification/student/dashboard')
}
