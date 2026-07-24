<script setup>
import { computed, ref } from 'vue'
import {
  getSessionStatusLabel,
  normalizeSessionStatus,
} from '../../utils/statusLabels'
import { formatTime } from '../../utils/formatters'

const props = defineProps({
  sessions: {
    type: Array,
    required: true,
  },
  mode: {
    type: String,
    default: 'group',
  },
})

const emit = defineEmits(['open-session', 'create-session-on-date'])

const today = new Date()
const currentMonth = ref(new Date(today.getFullYear(), today.getMonth(), 1))
const selectedDate = ref(null)

const monthLabel = computed(() =>
  new Intl.DateTimeFormat('ru-RU', {
    month: 'long',
    year: 'numeric',
  }).format(currentMonth.value)
)

const sessionsByDate = computed(() => {
  const grouped = new Map()

  for (const session of props.sessions) {
    if (!session.startTime) continue

    const key = getDateKey(new Date(session.startTime))
    const items = grouped.get(key) || []
    items.push(session)
    grouped.set(key, items)
  }

  for (const items of grouped.values()) {
    items.sort((first, second) => new Date(first.startTime) - new Date(second.startTime))
  }

  return grouped
})

const calendarDays = computed(() => {
  const year = currentMonth.value.getFullYear()
  const month = currentMonth.value.getMonth()
  const firstDay = new Date(year, month, 1)
  const daysInMonth = new Date(year, month + 1, 0).getDate()
  const firstWeekday = getMondayFirstWeekday(firstDay)
  const cells = []

  for (let index = 0; index < firstWeekday; index += 1) {
    cells.push({ key: `empty-${index}`, empty: true })
  }

  for (let day = 1; day <= daysInMonth; day += 1) {
    const date = new Date(year, month, day)
    const key = getDateKey(date)

    cells.push({
      key,
      day,
      date,
      sessions: sessionsByDate.value.get(key) || [],
      isToday: key === getDateKey(today),
      isSelected: selectedDate.value ? key === getDateKey(selectedDate.value) : false,
    })
  }

  return cells
})

function getMondayFirstWeekday(date) {
  return (date.getDay() + 6) % 7
}

function getDateKey(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function previousMonth() {
  currentMonth.value = new Date(
    currentMonth.value.getFullYear(),
    currentMonth.value.getMonth() - 1,
    1
  )
}

function nextMonth() {
  currentMonth.value = new Date(
    currentMonth.value.getFullYear(),
    currentMonth.value.getMonth() + 1,
    1
  )
}

function getSessionClass(session) {
  return `calendar-session calendar-session-${normalizeSessionStatus(session.status) || 'Unknown'}`
}

function getSessionTitle(session) {
  const topic = session.courseTopic?.title || 'Тема не указана'

  if (props.mode !== 'teacher') {
    return topic
  }

  const course = session.course?.title || session.group?.course?.title || 'Курс'
  const group = session.group?.name || 'Группа'

  return `${course} · ${group} · ${topic}`
}

function createOnDate(day) {
  if (!day.empty) {
    selectedDate.value = day.date
    emit('create-session-on-date', day.date)
  }
}
</script>

<template>
  <section class="session-calendar">
    <div class="calendar-toolbar">
      <button type="button" class="secondary-button" @click="previousMonth">
        Предыдущий месяц
      </button>
      <strong>{{ monthLabel }}</strong>
      <button type="button" class="secondary-button" @click="nextMonth">
        Следующий месяц
      </button>
    </div>

    <div class="calendar-weekdays">
      <span>Пн</span>
      <span>Вт</span>
      <span>Ср</span>
      <span>Чт</span>
      <span>Пт</span>
      <span>Сб</span>
      <span>Вс</span>
    </div>

    <div class="calendar-grid">
      <article
        v-for="day in calendarDays"
        :key="day.key"
        :class="[
          'calendar-day',
          {
            'calendar-day-empty': day.empty,
            'calendar-day-today': day.isToday,
            'calendar-day-selected': day.isSelected,
          },
        ]"
        @click="createOnDate(day)"
      >
        <span v-if="!day.empty" class="day-number">{{ day.day }}</span>

        <div v-if="!day.empty && day.sessions.length" class="calendar-session-list">
          <button
            v-for="session in day.sessions"
            :key="session.id"
            type="button"
            :class="getSessionClass(session)"
            :title="getSessionStatusLabel(session.status)"
            @click.stop="emit('open-session', session)"
          >
            <span>{{ formatTime(session.startTime) }}-{{ formatTime(session.endTime) }}</span>
            <strong>{{ getSessionTitle(session) }}</strong>
          </button>
        </div>
      </article>
    </div>
  </section>
</template>

<style scoped>
.session-calendar {
  display: grid;
  gap: 12px;
}

.calendar-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.calendar-toolbar strong {
  color: #172331;
  font-size: 20px;
  text-transform: capitalize;
}

.calendar-weekdays,
.calendar-grid {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
}

.calendar-weekdays span {
  color: #607080;
  font-size: 13px;
  font-weight: 850;
  text-align: center;
}

.calendar-day {
  min-height: 132px;
  padding: 10px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  cursor: pointer;
}

.calendar-day-empty {
  background: transparent;
  border-style: dashed;
  cursor: default;
  opacity: 0.42;
}

.calendar-day-today {
  border-color: #245c55;
  box-shadow: 0 0 0 2px rgba(36, 92, 85, 0.12);
}

.calendar-day-selected {
  background: #eef8f6;
  border-color: #2f7c72;
  box-shadow: 0 0 0 3px rgba(47, 124, 114, 0.16);
}

.day-number {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 28px;
  height: 28px;
  border-radius: 999px;
  color: #172331;
  font-weight: 850;
}

.calendar-day-today .day-number {
  background: #245c55;
  color: #ffffff;
}

.calendar-day-selected .day-number {
  background: #2f7c72;
  color: #ffffff;
}

.calendar-session-list {
  display: grid;
  gap: 6px;
  margin-top: 8px;
}

.calendar-session {
  display: grid;
  gap: 2px;
  width: 100%;
  min-height: 48px;
  padding: 7px 8px;
  border: 0;
  border-radius: 8px;
  text-align: left;
  cursor: pointer;
}

.calendar-session span {
  font-size: 12px;
  font-weight: 850;
}

.calendar-session strong {
  color: inherit;
  font-size: 13px;
  line-height: 1.2;
  overflow-wrap: anywhere;
}

.calendar-session-Planned {
  background: #e8f1ff;
  color: #245aa8;
}

.calendar-session-InProgress {
  background: #e8f7ed;
  color: #227047;
}

.calendar-session-Completed {
  background: #fff4ce;
  color: #87620f;
}

.calendar-session-Cancelled {
  background: #ffe7e4;
  color: #a33a2f;
}

.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 40px;
  padding: 0 14px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

@media (max-width: 860px) {
  .calendar-weekdays {
    display: none;
  }

  .calendar-grid {
    grid-template-columns: 1fr;
  }

  .calendar-day-empty {
    display: none;
  }

  .calendar-day {
    min-height: 96px;
  }
}
</style>
