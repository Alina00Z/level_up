export function formatDate(value) {
  if (!value) return '—'

  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'short',
  }).format(new Date(value))
}

export function formatFullDate(value) {
  if (!value) return '—'

  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  }).format(new Date(value))
}

export function formatTime(value) {
  if (!value) return '—'

  return new Intl.DateTimeFormat('ru-RU', {
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value))
}

export function formatFullDateTime(value) {
  if (!value) return '—'

  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value))
}

export function formatDateTime(value) {
  if (!value) return '—'

  const date = new Date(value)

  const formattedDate = new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'long',
  }).format(date)

  const formattedTime = new Intl.DateTimeFormat('ru-RU', {
    hour: '2-digit',
    minute: '2-digit',
  }).format(date)

  return `${formattedDate} ${formattedTime}`
}

export function formatTeacherName(teacher) {
  return [teacher?.name, teacher?.surname].filter(Boolean).join(' ').trim()
}

export function getEntityTeachers(entity) {
  const teachers = []

  if (Array.isArray(entity?.teachers)) {
    teachers.push(...entity.teachers)
  }

  if (Array.isArray(entity?.courseTeachers)) {
    teachers.push(
      ...entity.courseTeachers
        .map((courseTeacher) => courseTeacher.teacher)
        .filter(Boolean)
    )
  }

  if (entity?.teacher) {
    teachers.push(entity.teacher)
  }

  const uniqueTeachers = new Map()

  for (const teacher of teachers) {
    const key = teacher.id || `${teacher.name}-${teacher.surname}-${teacher.phone}`

    if (!uniqueTeachers.has(key)) {
      uniqueTeachers.set(key, teacher)
    }
  }

  return Array.from(uniqueTeachers.values())
}

export function getTeacherNames(entity) {
  const names = getEntityTeachers(entity).map(formatTeacherName).filter(Boolean)
  return names.length ? names.join(', ') : 'Преподаватель не указан'
}
