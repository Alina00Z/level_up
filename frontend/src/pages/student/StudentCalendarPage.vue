<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import StudentCalendar from '../../components/student/StudentCalendar.vue'
import { getCurrentUser } from '../../api/authApi'
import {
  buildStudentCalendarEvents,
  getLatestHomeworkSubmission,
  loadStudentLearningData,
} from '../../api/studentLearningApi'
import {
  getHomeworkSubmissionStatusLabel,
  getSessionStatusLabel,
} from '../../utils/statusLabels'
import { formatDateTime, formatTime } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const router = useRouter()
const groups = ref([])
const sessions = ref([])
const homeworkItems = ref([])
const groupFilter = ref('all')
const typeFilter = ref('all')
const selectedEvent = ref(null)
const loading = ref(false)
const error = ref('')

const allEvents = computed(() =>
  buildStudentCalendarEvents({
    groups: groups.value,
    sessions: sessions.value,
    homeworkItems: homeworkItems.value,
  })
)

const filteredEvents = computed(() =>
  allEvents.value.filter((event) => {
    const matchesGroup = groupFilter.value === 'all' ||
      Number(event.group?.id) === Number(groupFilter.value)
    const matchesType = typeFilter.value === 'all' || event.type === typeFilter.value

    return matchesGroup && matchesType
  })
)

async function loadCalendar() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentLearningData(currentUser.value.id, currentUser.value)
    groups.value = data.groups
    sessions.value = data.sessions
    homeworkItems.value = data.homeworkItems
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить календарь.'
  } finally {
    loading.value = false
  }
}

function openEvent(event) {
  if (event.type === 'homework') {
    const courseId = event.courseId || event.group?.courseId || event.course?.id
    const topicId = event.topicId || event.homeworkItem?.session?.courseTopicId

    router.push({
      path: `/student/courses/${courseId}`,
      query: {
        topicId,
        homeworkId: event.homeworkItem.assignment.id,
      },
      hash: '#homework',
    })
    return
  }

  selectedEvent.value = event
}

onMounted(loadCalendar)
</script>

<template>
  <main class="student-page">
    <p v-if="loading" class="muted">Загрузка календаря...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <template v-else>
      <section class="filters-panel">
        <label>
          <span>Группа</span>
          <select v-model="groupFilter">
            <option value="all">Все группы</option>
            <option v-for="group in groups" :key="group.id" :value="group.id">
              {{ group.name }} · {{ group.course?.title || 'Курс' }}
            </option>
          </select>
        </label>

        <label>
          <span>Тип события</span>
          <select v-model="typeFilter">
            <option value="all">Все события</option>
            <option value="session">Занятия</option>
            <option value="homework">Домашние задания</option>
          </select>
        </label>
      </section>

      <article v-if="!filteredEvents.length" class="empty-panel">
        Событий по выбранным фильтрам нет.
      </article>

      <StudentCalendar
        v-else
        :events="filteredEvents"
        @open-event="openEvent"
      />

      <div v-if="selectedEvent" class="modal-backdrop" @click.self="selectedEvent = null">
        <article class="event-modal">
          <button type="button" class="close-button" @click="selectedEvent = null">Закрыть</button>

          <template v-if="selectedEvent.type === 'session'">
            <span class="course-label">Занятие</span>
            <h2>{{ selectedEvent.title }}</h2>
            <p>
              {{ selectedEvent.course?.title || 'Курс' }} ·
              {{ selectedEvent.group?.name || 'Группа' }}
            </p>
            <p>
              {{ formatDateTime(selectedEvent.session.startTime) }} -
              {{ formatTime(selectedEvent.session.endTime) }}
            </p>
            <span class="status-pill">{{ getSessionStatusLabel(selectedEvent.status) }}</span>

            <section v-if="selectedEvent.session.lessonStudentText" class="text-block">
              <h3>Урок</h3>
              <p>{{ selectedEvent.session.lessonStudentText }}</p>
            </section>
          </template>

          <template v-else>
            <span class="course-label">Домашнее задание</span>
            <h2>{{ selectedEvent.title }}</h2>
            <p>
              {{ selectedEvent.course?.title || 'Курс' }} ·
              {{ selectedEvent.group?.name || 'Группа' }}
            </p>
            <p>Срок: {{ formatDateTime(selectedEvent.homeworkItem.assignment.dueDate) }}</p>
            <span class="status-pill">
              {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(selectedEvent.homeworkItem)?.status) }}
            </span>
            <section class="text-block">
              <h3>Задание</h3>
              <p>{{ selectedEvent.homeworkItem.assignment.studentText || 'Описание не добавлено.' }}</p>
            </section>
            <RouterLink
              class="primary-button"
              :to="{
                path: `/student/courses/${selectedEvent.courseId || selectedEvent.group?.courseId || selectedEvent.course?.id}`,
                query: {
                  topicId: selectedEvent.topicId || selectedEvent.homeworkItem?.session?.courseTopicId,
                  homeworkId: selectedEvent.homeworkItem.assignment.id,
                },
                hash: '#homework',
              }"
            >
              Открыть ДЗ
            </RouterLink>
          </template>
        </article>
      </div>
    </template>
  </main>
</template>

<style scoped>
.student-page,
.event-modal,
.text-block {
  display: grid;
  gap: 16px;
}

.course-label,
.muted,
p,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.course-label {
  color: #2f7c72;
}

h2,
h3 {
  color: #172331;
}

.filters-panel {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
  padding: 16px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

label {
  display: grid;
  gap: 7px;
}

select {
  width: 100%;
  height: 42px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  padding: 0 11px;
}

.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 30;
  display: grid;
  place-items: center;
  padding: 24px;
  background: rgba(19, 32, 45, 0.38);
}

.event-modal {
  width: min(620px, 100%);
  max-height: calc(100vh - 48px);
  overflow: auto;
  padding: 20px;
  border-radius: 8px;
  background: #ffffff;
}

.close-button,
.primary-button {
  width: fit-content;
  min-height: 40px;
  padding: 0 14px;
  border-radius: 8px;
  font: inherit;
  font-weight: 750;
  text-decoration: none;
  cursor: pointer;
}

.close-button {
  justify-self: end;
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.status-pill {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  background: #eef6f4;
  color: #245c55;
  font-size: 13px;
  font-weight: 850;
}

.text-block p {
  white-space: pre-wrap;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 760px) {
  .filters-panel {
    grid-template-columns: 1fr;
  }
}
</style>
