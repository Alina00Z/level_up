import { h } from 'vue'

export const achievementIconOptions = [
  { key: 'trophy', label: 'Кубок' },
  { key: 'star', label: 'Звезда' },
  { key: 'crown', label: 'Корона' },
  { key: 'fire', label: 'Огонь' },
  { key: 'rocket', label: 'Ракета' },
  { key: 'medal', label: 'Медаль' },
  { key: 'diamond', label: 'Алмаз' },
  { key: 'lightning', label: 'Молния' },
  { key: 'brain', label: 'Мышление' },
  { key: 'code', label: 'Код' },
  { key: 'target', label: 'Цель' },
  { key: 'sword', label: 'Вызов' },
  { key: 'book', label: 'Книга' },
  { key: 'shield', label: 'Щит' },
  { key: 'cup', label: 'Чаша' },
]

const aliases = {
  award: 'medal',
  calendar: 'target',
  'calendar-check': 'target',
  'check-circle': 'target',
  'book-open': 'book',
  homework: 'book',
  points: 'star',
  xp: 'star',
  course: 'cup',
  'graduation-cap': 'cup',
}

const iconDefinitions = {
  trophy: [
    ['path', { d: 'M8 4h8v3a4 4 0 0 1-8 0V4Z' }],
    ['path', { d: 'M8 6H5a2 2 0 0 0 2 4h1' }],
    ['path', { d: 'M16 6h3a2 2 0 0 1-2 4h-1' }],
    ['path', { d: 'M12 11v5' }],
    ['path', { d: 'M9 20h6' }],
    ['path', { d: 'M10 16h4l1 4H9l1-4Z' }],
  ],
  star: [
    ['path', { d: 'm12 3 2.7 5.5 6.1.9-4.4 4.3 1 6.1-5.4-2.9-5.4 2.9 1-6.1-4.4-4.3 6.1-.9L12 3Z' }],
  ],
  crown: [
    ['path', { d: 'm3 7 4 4 5-7 5 7 4-4-2 12H5L3 7Z' }],
    ['path', { d: 'M5 19h14' }],
  ],
  fire: [
    ['path', { d: 'M12 22c4 0 7-2.8 7-6.8 0-3.4-2.1-5.7-4.7-8.1-.7 2.3-2 3.4-3.6 4.6.3-3-.9-5.3-3.3-7.7C7 8 5 10.4 5 15.2 5 19.2 8 22 12 22Z' }],
  ],
  rocket: [
    ['path', { d: 'M5 15c3.5-7 7-10.5 14-11-0.5 7-4 10.5-11 14l-3-3Z' }],
    ['path', { d: 'M14 6h4v4' }],
    ['path', { d: 'M5 15 3 21l6-2' }],
  ],
  medal: [
    ['circle', { cx: '12', cy: '9', r: '5' }],
    ['path', { d: 'M8.5 13 7 21l5-3 5 3-1.5-8' }],
  ],
  diamond: [
    ['path', { d: 'M6 3h12l4 6-10 12L2 9l4-6Z' }],
    ['path', { d: 'M2 9h20' }],
    ['path', { d: 'M12 21 8 9l4-6 4 6-4 12Z' }],
  ],
  lightning: [
    ['path', { d: 'M13 2 4 14h7l-1 8 10-13h-7l0-7Z' }],
  ],
  brain: [
    ['path', { d: 'M9 4a3 3 0 0 0-3 3 3 3 0 0 0-2 5.4A3.5 3.5 0 0 0 8 18h1V4Z' }],
    ['path', { d: 'M15 4a3 3 0 0 1 3 3 3 3 0 0 1 2 5.4A3.5 3.5 0 0 1 16 18h-1V4Z' }],
    ['path', { d: 'M9 9H7' }],
    ['path', { d: 'M17 9h-2' }],
    ['path', { d: 'M9 14H7' }],
    ['path', { d: 'M17 14h-2' }],
  ],
  code: [
    ['path', { d: 'm9 18-6-6 6-6' }],
    ['path', { d: 'm15 6 6 6-6 6' }],
  ],
  target: [
    ['circle', { cx: '12', cy: '12', r: '9' }],
    ['circle', { cx: '12', cy: '12', r: '5' }],
    ['circle', { cx: '12', cy: '12', r: '1.5' }],
  ],
  sword: [
    ['path', { d: 'M14 4h6v6L9 21l-6-6L14 4Z' }],
    ['path', { d: 'm5 17 2 2' }],
    ['path', { d: 'm12 6 6 6' }],
  ],
  book: [
    ['path', { d: 'M4 5.5A3 3 0 0 1 7 3h13v16H7a3 3 0 0 0-3 3V5.5Z' }],
    ['path', { d: 'M4 5.5A3 3 0 0 1 7 8h13' }],
    ['path', { d: 'M12 3v16' }],
  ],
  shield: [
    ['path', { d: 'M12 3 20 6v6c0 5-3.4 8-8 9-4.6-1-8-4-8-9V6l8-3Z' }],
    ['path', { d: 'm8.5 12 2.2 2.2L15.8 9' }],
  ],
  cup: [
    ['path', { d: 'M7 4h10v9a5 5 0 0 1-10 0V4Z' }],
    ['path', { d: 'M9 21h6' }],
    ['path', { d: 'M12 18v3' }],
  ],
}

function createIconComponent(key) {
  return {
    name: `AchievementIcon${key}`,
    render() {
      return h(
        'svg',
        {
          class: 'achievement-svg',
          viewBox: '0 0 24 24',
          fill: 'none',
          'aria-hidden': 'true',
        },
        iconDefinitions[key].map(([tag, attrs]) => h(tag, attrs))
      )
    },
  }
}

export const achievementIconComponents = Object.fromEntries(
  Object.keys(iconDefinitions).map((key) => [key, createIconComponent(key)])
)

export function normalizeAchievementIcon(icon) {
  const value = icon?.trim().toLowerCase()
  return aliases[value] || (iconDefinitions[value] ? value : 'star')
}

export function getAchievementIconComponent(icon) {
  return achievementIconComponents[normalizeAchievementIcon(icon)]
}
