<script setup>
import { computed, onMounted, ref } from 'vue'
import { getCurrentUser } from '../../api/authApi'
import { getStudentGrowthDashboard } from '../../api/gamificationApi'
import {
  getAttendanceRate,
  getLatestHomeworkSubmission,
  getStudentProgress,
  loadStudentLearningData,
} from '../../api/studentLearningApi'
import AchievementIcon from '../../components/common/AchievementIcon.vue'
import GrowthCard from '../../components/student/GrowthCard.vue'
import GrowthEvents from '../../components/student/GrowthEvents.vue'
import NextBestAction from '../../components/student/NextBestAction.vue'
import {
  getGroupStatusLabel,
  getHomeworkSubmissionStatusLabel,
  getSessionStatusLabel,
  normalizeGroupStudentStatus,
  normalizeHomeworkSubmissionStatus,
  normalizeSessionStatus,
} from '../../utils/statusLabels'
import { formatDate, formatDateTime, formatTeacherName, formatTime } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const student = ref(currentUser.value)
const memberships = ref([])
const groups = ref([])
const sessions = ref([])
const attendances = ref([])
const pointSummary = ref(null)
const homeworkItems = ref([])
const achievements = ref([])
const growthDashboard = ref(null)
const loading = ref(false)
const error = ref('')

const activeGroups = computed(() => {
  const activeGroupIds = new Set(
    memberships.value
      .filter((membership) => normalizeGroupStudentStatus(membership.status) === 'Active')
      .map((membership) => Number(membership.groupId))
  )

  return groups.value.filter((group) => activeGroupIds.has(Number(group.id)))
})

const upcomingSessions = computed(() =>
  sessions.value
    .filter((session) => ['Planned', 'InProgress'].includes(normalizeSessionStatus(session.status)))
    .sort((first, second) => new Date(first.startTime) - new Date(second.startTime))
)

const nearestSession = computed(() => upcomingSessions.value[0] || null)

const nearestHomework = computed(() =>
  homeworkItems.value
    .filter((item) => item.assignment?.dueDate)
    .filter((item) => {
      const latest = getLatestHomeworkSubmission(item)
      const status = normalizeHomeworkSubmissionStatus(latest?.status)
      return status !== 'Checked' || Number(latest?.pointsAwarded) < Number(item.assignment.maxPoints)
    })
    .sort((first, second) => new Date(first.assignment.dueDate) - new Date(second.assignment.dueDate))[0] || null
)

const progress = computed(() => getStudentProgress(student.value, pointSummary.value))
const attendanceRate = computed(() => getAttendanceRate(attendances.value))

function getPoints() {
  return pointSummary.value?.points ?? student.value?.totalPoints ?? student.value?.points ?? 0
}

function getLevel() {
  return pointSummary.value?.level || student.value?.level || 1
}

function getHomeworkCourseRoute(item) {
  const courseId = item?.group?.courseId || item?.group?.course?.id || item?.assignment?.session?.group?.courseId
  const topicId = item?.session?.courseTopicId || item?.assignment?.session?.courseTopicId

  return {
    path: `/student/courses/${courseId}`,
    query: {
      topicId,
      homeworkId: item?.assignment?.id,
    },
    hash: '#homework',
  }
}

async function loadDashboard() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const [data, growthData] = await Promise.all([
      loadStudentLearningData(currentUser.value.id, currentUser.value),
      getStudentGrowthDashboard(),
    ])
    console.log('growthData:', growthData)

    student.value = data.student
    memberships.value = data.memberships
    groups.value = data.groups
    sessions.value = data.sessions
    attendances.value = data.attendances
    pointSummary.value = data.pointSummary
    homeworkItems.value = data.homeworkItems
    achievements.value = data.achievements
    growthDashboard.value = growthData
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить кабинет ученика.'
  } finally {
    loading.value = false
  }
}

onMounted(loadDashboard)
</script>

<template>
  <main class="student-page" v-if="student">
    <p v-if="loading" class="muted">Загрузка кабинета...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <template v-else>
      <section class="profile-hero">
        <div class="avatar" aria-hidden="true">
          {{ student.name?.[0] }}{{ student.surname?.[0] }}
        </div>
        <div>
          <span class="course-label">Главная</span>
          <h1>{{ student.name }} {{ student.surname }}</h1>
          <p>{{ student.phone }} · {{ student.email || 'Email не указан' }}</p>
        </div>
      </section>

      <GrowthCard
        v-if="growthDashboard?.growthCard"
        :growth-card="growthDashboard.growthCard"
      />

      <NextBestAction
        v-if="growthDashboard?.nextBestAction"
        :action="growthDashboard.nextBestAction"
      />

      <section class="dashboard-grid">
        <GrowthEvents :events="growthDashboard?.growthEvents || []" />

        <article class="info-panel">
          <div class="section-heading">
            <h2>Ближайшее занятие</h2>
            <RouterLink to="/student/calendar">Календарь</RouterLink>
          </div>

          <div v-if="nearestSession" class="compact-card">
            <span :class="['status-pill', `session-status-${normalizeSessionStatus(nearestSession.status)}`]">
              {{ getSessionStatusLabel(nearestSession.status) }}
            </span>
            <h3>{{ nearestSession.courseTopic?.title || 'Тема не указана' }}</h3>
            <p>
              {{ formatDateTime(nearestSession.startTime) }} -
              {{ formatTime(nearestSession.endTime) }}
            </p>
            <small>
              {{ nearestSession.group?.course?.title || 'Курс' }} ·
              {{ nearestSession.group?.name || 'Группа' }}
            </small>
          </div>
          <p v-else class="muted">Ближайших занятий пока нет.</p>
        </article>

        <article class="info-panel">
          <div class="section-heading">
            <h2>Ближайшее ДЗ</h2>
            <RouterLink to="/student/courses">Все курсы</RouterLink>
          </div>

          <RouterLink
            v-if="nearestHomework"
            class="compact-card compact-link"
            :to="getHomeworkCourseRoute(nearestHomework)"
          >
            <span class="status-pill">
              {{ getHomeworkSubmissionStatusLabel(getLatestHomeworkSubmission(nearestHomework)?.status) }}
            </span>
            <h3>{{ nearestHomework.assignment.title }}</h3>
            <p>Срок: {{ formatDateTime(nearestHomework.assignment.dueDate) }}</p>
            <small>
              {{ nearestHomework.group?.course?.title || 'Курс' }} ·
              {{ nearestHomework.group?.name || 'Группа' }}
            </small>
          </RouterLink>
          <p v-else class="muted">Ближайших домашних заданий пока нет.</p>
        </article>
      </section>

      <section class="dashboard-grid">
        <article class="info-panel">
          <div class="section-heading">
            <h2>Активные группы</h2>
            <RouterLink to="/student/courses">Все курсы</RouterLink>
          </div>

          <div v-if="activeGroups.length" class="card-list">
            <article v-for="group in activeGroups.slice(0, 3)" :key="group.id" class="compact-card">
              <span class="status-pill">{{ getGroupStatusLabel(group.status) }}</span>
              <h3>{{ group.name }}</h3>
              <p>{{ group.course?.title || 'Курс не указан' }}</p>
              <small>{{ formatTeacherName(group.teacher) || 'Преподаватель не указан' }}</small>
            </article>
          </div>
          <p v-else class="muted">Активных групп пока нет.</p>
        </article>

        <article class="info-panel">
          <div class="section-heading">
            <h2>Достижения</h2>
            <RouterLink to="/student/activity">История</RouterLink>
          </div>

          <div v-if="achievements.length" class="achievement-list">
            <article
              v-for="studentAchievement in achievements.slice(0, 3)"
              :key="studentAchievement.id"
              class="achievement-card"
            >
              <div class="achievement-icon" aria-hidden="true">
                <AchievementIcon :icon="studentAchievement.achievement?.icon" />
              </div>
              <div class="achievement-text">
                <strong>{{ studentAchievement.achievement?.title || 'Достижение' }}</strong>
                <small>Получено: {{ formatDate(studentAchievement.earnedAt) }}</small>
              </div>
            </article>
          </div>
          <p v-else class="muted">Достижений пока нет.</p>
        </article>
      </section>
    </template>
  </main>
</template>

<style scoped>
.student-page,
.card-list,
.achievement-list {
  display: grid;
  gap: 16px;
}

.profile-hero,
.section-heading,
.achievement-card {
  display: flex;
  align-items: center;
  gap: 16px;
  flex-wrap: wrap;
}

.section-heading {
  justify-content: space-between;
}

.profile-hero {
  justify-content: flex-start;
}

.avatar {
  display: grid;
  width: 88px;
  height: 88px;
  place-items: center;
  border-radius: 24px;
  background: linear-gradient(145deg, #2f7c72, #f4b942);
  color: #ffffff;
  font-size: 30px;
  font-weight: 900;
}

.course-label,
.section-heading a {
  color: #2f7c72;
  font-weight: 850;
}

.section-heading a {
  text-decoration: none;
}

.muted,
p,
small,
.metric-card span {
  color: #607080;
}

h1 {
  color: #13202d;
  font-size: 38px;
  line-height: 1.08;
  margin: 6px 0;
}

h2,
h3,
strong {
  color: #172331;
}

.metrics-grid,
.dashboard-grid {
  display: grid;
  gap: 16px;
}

.metrics-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.dashboard-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.metric-card,
.info-panel,
.compact-card {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.9);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.metric-card strong {
  display: block;
  font-size: 30px;
  margin: 8px 0;
}

.compact-card {
  display: grid;
  gap: 8px;
  background: #ffffff;
}

.compact-link {
  color: inherit;
  text-decoration: none;
}

.achievement-card {
  padding: 12px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.achievement-text {
  display: grid;
  gap: 6px;
}

.achievement-icon {
  display: grid;
  width: 44px;
  height: 44px;
  flex: 0 0 44px;
  place-items: center;
  border-radius: 8px;
  background: #fff4ce;
  color: #87620f;
  font-size: 18px;
  font-weight: 900;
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

.session-status-Planned {
  background: #e8f1ff;
  color: #245aa8;
}

.session-status-InProgress {
  background: #e8f7ed;
  color: #227047;
}

.progress-track {
  height: 12px;
  overflow: hidden;
  border-radius: 999px;
  background: #dce6e2;
}

.progress-track span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: #245c55;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 920px) {
  .metrics-grid,
  .dashboard-grid {
    grid-template-columns: 1fr;
  }
}
</style>
