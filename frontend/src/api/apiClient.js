import router from '../router'

export const authStorageKey = 'level-up-auth-user'
export const authChangedEvent = 'level-up-auth-changed'

export function getCurrentUser() {
  try {
    return JSON.parse(localStorage.getItem(authStorageKey))
  } catch {
    return null
  }
}

export function setCurrentUser(user) {
  localStorage.setItem(authStorageKey, JSON.stringify(user))
  window.dispatchEvent(new CustomEvent(authChangedEvent, { detail: user }))
}

export function clearCurrentUser() {
  localStorage.removeItem(authStorageKey)
  window.dispatchEvent(new CustomEvent(authChangedEvent, { detail: null }))
}

export function getAuthToken() {
  return getCurrentUser()?.token || ''
}

function buildHeaders(options = {}, withAuth = false) {
  const headers = {
    ...(options.headers || {}),
  }

  if (options.body && !(options.body instanceof FormData)) {
    headers['Content-Type'] = headers['Content-Type'] || 'application/json'
  }

  if (withAuth) {
    const token = getAuthToken()

    if (token) {
      headers.Authorization = `Bearer ${token}`
    }
  }

  return headers
}

async function parseResponse(response, fallbackMessage) {
  if (response.status === 204) {
    return null
  }

  if (!response.ok) {
    const message = await response.text()
    const error = new Error(message || fallbackMessage)
    error.status = response.status
    throw error
  }

  return await response.json()
}

export async function apiFetch(url, options = {}) {
  const response = await fetch(url, {
    ...options,
    headers: buildHeaders(options, true),
  })

  if (response.status === 401) {
    clearCurrentUser()
    router.push({ path: '/login', query: { reason: 'expired' } })
    throw new Error('Сессия истекла, войдите снова.')
  }

  return await parseResponse(response, 'Ошибка запроса.')
}

export async function publicFetch(url, options = {}) {
  const response = await fetch(url, {
    ...options,
    headers: buildHeaders(options, false),
  })

  return await parseResponse(response, 'Ошибка запроса.')
}

export const apiClient = apiFetch
