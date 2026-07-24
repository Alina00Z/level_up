import {
  authChangedEvent,
  clearCurrentUser,
  getCurrentUser,
  publicFetch,
  setCurrentUser as saveCurrentUser,
} from './apiClient'

export { clearCurrentUser, getCurrentUser }

export function setCurrentUser(user, remember = true) {
  if (remember) {
    saveCurrentUser(user)
  } else {
    localStorage.removeItem('level-up-auth-user')
    window.dispatchEvent(new CustomEvent(authChangedEvent, { detail: user }))
  }
}

export function onAuthChanged(callback) {
  const handler = (event) => callback(event.detail ?? getCurrentUser())
  window.addEventListener(authChangedEvent, handler)

  return () => window.removeEventListener(authChangedEvent, handler)
}

export function loginStudent(payload) {
  return publicFetch('/api/auth/student-login', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function loginTeacher(payload) {
  return publicFetch('/api/auth/teacher-login', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function registerStudent(payload) {
  return publicFetch('/api/auth/register-student', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}

export function registerTeacher(payload) {
  return publicFetch('/api/auth/register-teacher', {
    method: 'POST',
    body: JSON.stringify(payload),
  })
}
