<script setup>
import { computed, onMounted, ref } from 'vue'
import { getCurrentUser } from '../../api/authApi'
import {
  getAttendanceRate,
  getStudentProgress,
  loadStudentLearningData,
} from '../../api/studentLearningApi'
import AchievementIcon from '../../components/common/AchievementIcon.vue'
import {
  getAttendanceStatusLabel,
  getPointReasonLabel,
  normalizeAttendanceStatus,
} from '../../utils/statusLabels'
import { formatDate, formatDateTime } from '../../utils/formatters'

const currentUser = ref(getCurrentUser())
const student = ref(currentUser.value)
const groups = ref([])
const attendances = ref([])
const pointSummary = ref(null)
const pointHistory = ref([])
const achievements = ref([])
const loading = ref(false)
const error = ref('')

const pointLimit = ref(5)
const attendanceLimit = ref(5)
const achievementLimit = ref(12)
const selectedAchievement = ref(null)

const safePointHistory = computed(() => Array.isArray(pointHistory.value) ? pointHistory.value : [])
const safeAttendances = computed(() => Array.isArray(attendances.value) ? attendances.value : [])
const safeAchievements = computed(() => Array.isArray(achievements.value) ? achievements.value : [])

const totalPoints = computed(() =>
  pointSummary.value?.points ?? student.value?.totalPoints ?? student.value?.points ?? 0
)

const studentLevel = computed(() => pointSummary.value?.level || student.value?.level || 1)
const progressToNextLevel = computed(() => getStudentProgress(student.value, pointSummary.value))

const sortedPointHistory = computed(() =>
  [...safePointHistory.value].sort((first, second) =>
    getDateTimestamp(second.createdAt) - getDateTimestamp(first.createdAt)
  )
)

const visiblePointHistory = computed(() => sortedPointHistory.value.slice(0, pointLimit.value))
const canShowMorePoints = computed(() => pointLimit.value < sortedPointHistory.value.length)

const sortedAttendances = computed(() =>
  [...safeAttendances.value].sort((first, second) => {
    const firstDate = first.session?.startTime || first.markedAt
    const secondDate = second.session?.startTime || second.markedAt
    return getDateTimestamp(secondDate) - getDateTimestamp(firstDate)
  })
)

const visibleAttendances = computed(() => sortedAttendances.value.slice(0, attendanceLimit.value))
const canShowMoreAttendances = computed(() => attendanceLimit.value < sortedAttendances.value.length)

const sortedAchievements = computed(() =>
  [...safeAchievements.value].sort((first, second) =>
    getDateTimestamp(second.earnedAt) - getDateTimestamp(first.earnedAt)
  )
)

const visibleAchievements = computed(() => sortedAchievements.value.slice(0, achievementLimit.value))
const canShowMoreAchievements = computed(() => achievementLimit.value < sortedAchievements.value.length)

const attendanceSummary = computed(() => {
  const summary = {
    present: 0,
    absent: 0,
    late: 0,
    excused: 0,
  }

  for (const attendance of safeAttendances.value) {
    const status = getNormalizedAttendanceStatus(attendance.status)

    if (status === 'Present') summary.present += 1
    if (status === 'Absent') summary.absent += 1
    if (status === 'Late') summary.late += 1
    if (status === 'Excused') summary.excused += 1
  }

  return summary
})

function getDateTimestamp(value) {
  if (!value) return 0

  const timestamp = new Date(value).getTime()
  return Number.isNaN(timestamp) ? 0 : timestamp
}

function getNormalizedAttendanceStatus(status) {
  return normalizeAttendanceStatus(typeof status === 'string' && !Number.isNaN(Number(status))
    ? Number(status)
    : status)
}

function getAttendanceGroup(attendance) {
  return groups.value.find((group) => Number(group.id) === Number(attendance.session?.groupId))
}

function getTransactionTitle(transaction) {
  return transaction.session?.courseTopic?.title ||
    transaction.session?.group?.course?.title ||
    getPointReasonLabel(transaction.reason)
}

function getTransactionContext(transaction) {
  return [
    transaction.session?.group?.course?.title,
    transaction.session?.group?.name,
    transaction.teacher ? `${transaction.teacher.name} ${transaction.teacher.surname}` : '',
  ].filter(Boolean).join(' · ')
}

function showMorePoints() {
  pointLimit.value += 5
}

function showMoreAttendances() {
  attendanceLimit.value += 5
}

function showMoreAchievements() {
  achievementLimit.value += 12
}

async function loadActivity() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentLearningData(currentUser.value.id, currentUser.value)
    student.value = data.student
    groups.value = Array.isArray(data.groups) ? data.groups : []
    attendances.value = Array.isArray(data.attendances) ? data.attendances : []
    pointSummary.value = data.pointSummary
    pointHistory.value = Array.isArray(data.pointHistory) ? data.pointHistory : []
    achievements.value = Array.isArray(data.achievements) ? data.achievements : []
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить историю активности.'
  } finally {
    loading.value = false
  }
}

onMounted(loadActivity)
</script>

<template>
  <main class="student-page">
    <p v-if="loading" class="muted">Загрузка истории...</p>
    <p v-else-if="error" class="error-message">{{ error }}</p>

    <template v-else>
      <section class="metrics-grid">
        <article class="metric-card">
          <span>Уровень</span>
          <strong>{{ studentLevel }}</strong>
          <small>{{ progressToNextLevel }}% до следующего уровня</small>
        </article>
        <article class="metric-card">
          <span>Баллы</span>
          <strong>{{ totalPoints }}</strong>
          <small>накоплено XP</small>
        </article>
        <article class="metric-card">
          <span>Посещаемость</span>
          <strong>{{ getAttendanceRate(safeAttendances) }}%</strong>
          <small>{{ safeAttendances.length }} отметок</small>
        </article>
      </section>

      <section class="activity-grid">
        <article class="info-panel">
          <div class="section-heading">
            <h2>Баллы</h2>
            <span>{{ safePointHistory.length }}</span>
          </div>

          <p v-if="!safePointHistory.length" class="empty-compact">Баллов пока нет.</p>

          <div v-else class="compact-list">
            <article v-for="transaction in visiblePointHistory" :key="transaction.id" class="compact-row">
              <time>{{ formatDate(transaction.createdAt) }}</time>
              <div>
                <strong>{{ getTransactionTitle(transaction) }}</strong>
                <p>
                  {{ getPointReasonLabel(transaction.reason) }}
                  <span v-if="getTransactionContext(transaction)"> · {{ getTransactionContext(transaction) }}</span>
                </p>
              </div>
              <span :class="['points-pill', transaction.amount >= 0 ? 'points-positive' : 'points-negative']">
                {{ transaction.amount > 0 ? '+' : '' }}{{ transaction.amount }} XP
              </span>
            </article>
          </div>

          <button v-if="canShowMorePoints" type="button" class="show-more-button" @click="showMorePoints">
            Показать ещё
          </button>
        </article>

        <article class="info-panel">
          <div class="section-heading">
            <h2>Достижения</h2>
            <span>{{ safeAchievements.length }}</span>
          </div>

          <p v-if="!safeAchievements.length" class="empty-compact">Достижений пока нет.</p>

          <div v-else class="achievement-grid">
            <button
              v-for="studentAchievement in visibleAchievements"
              :key="studentAchievement.id"
              type="button"
              class="achievement-tile"
              @click="selectedAchievement = studentAchievement"
            >
              <span class="achievement-icon" aria-hidden="true">
                <AchievementIcon :icon="studentAchievement.achievement?.icon" />
              </span>
              <strong>{{ studentAchievement.achievement?.title || 'Достижение' }}</strong>
            </button>
          </div>

          <button
            v-if="canShowMoreAchievements"
            type="button"
            class="show-more-button"
            @click="showMoreAchievements"
          >
            Показать ещё
          </button>
        </article>

        <article class="info-panel attendance-panel">
          <div class="section-heading">
            <h2>Посещаемость</h2>
            <span>{{ safeAttendances.length }}</span>
          </div>

          <dl class="attendance-summary">
            <div>
              <dt>Был</dt>
              <dd>{{ attendanceSummary.present }}</dd>
            </div>
            <div>
              <dt>Не был</dt>
              <dd>{{ attendanceSummary.absent }}</dd>
            </div>
            <div>
              <dt>Опоздал</dt>
              <dd>{{ attendanceSummary.late }}</dd>
            </div>
            <div>
              <dt>Уваж.</dt>
              <dd>{{ attendanceSummary.excused }}</dd>
            </div>
          </dl>

          <p v-if="!safeAttendances.length" class="empty-compact">Посещаемость пока не отмечена.</p>

          <div v-else class="compact-list">
            <article v-for="item in visibleAttendances" :key="item.id" class="compact-row">
              <time>{{ formatDate(item.session?.startTime || item.markedAt) }}</time>
              <div>
                <strong>{{ item.session?.courseTopic?.title || 'Тема занятия' }}</strong>
                <p>
                  {{ getAttendanceGroup(item)?.course?.title || 'Курс' }} ·
                  {{ getAttendanceGroup(item)?.name || 'Группа' }}
                </p>
              </div>
              <span class="status-pill">{{ getAttendanceStatusLabel(item.status) }}</span>
            </article>
          </div>

          <button
            v-if="canShowMoreAttendances"
            type="button"
            class="show-more-button"
            @click="showMoreAttendances"
          >
            Показать ещё
          </button>
        </article>
      </section>

      <div v-if="selectedAchievement" class="modal-backdrop" @click.self="selectedAchievement = null">
        <article class="achievement-modal">
          <button type="button" class="modal-close" @click="selectedAchievement = null">
            Закрыть
          </button>

          <div class="modal-icon" aria-hidden="true">
            <AchievementIcon :icon="selectedAchievement.achievement?.icon" />
          </div>

          <div class="modal-content">
            <h2>{{ selectedAchievement.achievement?.title || 'Достижение' }}</h2>
            <p>{{ selectedAchievement.achievement?.description || 'Описание не добавлено.' }}</p>
            <dl>
              <div>
                <dt>Получено</dt>
                <dd>{{ formatDateTime(selectedAchievement.earnedAt) }}</dd>
              </div>
              <div v-if="selectedAchievement.course || selectedAchievement.achievement?.course">
                <dt>Курс</dt>
                <dd>
                  {{ selectedAchievement.course?.title || selectedAchievement.achievement?.course?.title }}
                </dd>
              </div>
              <div v-if="selectedAchievement.comment">
                <dt>Комментарий</dt>
                <dd>{{ selectedAchievement.comment }}</dd>
              </div>
            </dl>
          </div>
        </article>
      </div>
    </template>
  </main>
</template>

<style scoped>
.student-page,
.info-panel,
.compact-list {
  display: grid;
  gap: 12px;
}

.metrics-grid,
.activity-grid {
  display: grid;
  gap: 14px;
}

.metrics-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.activity-grid {
  grid-template-columns: 1fr;
  align-items: start;
}

.attendance-panel {
  grid-column: auto;
}

.section-heading,
.compact-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.metric-card,
.info-panel,
.compact-row {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.92);
  box-shadow: 0 10px 24px rgba(28, 56, 52, 0.07);
}

.metric-card,
.info-panel {
  padding: 14px;
}

.compact-row {
  min-height: 66px;
  padding: 10px 12px;
  flex-wrap: nowrap;
}

.compact-row > div {
  flex: 1 1 auto;
  min-width: 180px;
}

.compact-row p,
.compact-row strong,
.compact-row time {
  overflow-wrap: anywhere;
}

.course-label,
.muted,
p,
small,
time,
.metric-card span,
.section-heading span,
dt {
  color: #607080;
}

h2,
strong,
dd {
  color: #172331;
}

h2,
p,
dl {
  margin: 0;
}

.metric-card strong {
  display: block;
  margin: 6px 0;
  font-size: 26px;
}

.empty-compact {
  margin: 0;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 12px;
  background: #ffffff;
  color: #526170;
  font-weight: 800;
}

.attendance-summary {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 8px;
}

.attendance-summary div {
  border-radius: 8px;
  padding: 10px;
  background: #f4f8f7;
}

.attendance-summary dt {
  font-size: 12px;
  font-weight: 850;
}

.attendance-summary dd {
  margin: 2px 0 0;
  font-size: 22px;
  font-weight: 900;
}

.achievement-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(92px, 1fr));
  gap: 10px;
}

.achievement-tile {
  min-height: 92px;
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 8px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 10px;
  background: #ffffff;
  color: #172331;
  font: inherit;
  text-align: center;
  cursor: pointer;
}

.achievement-tile strong {
  font-size: 13px;
  line-height: 1.25;
}

.achievement-icon,
.modal-icon {
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #fff4ce;
  color: #87620f;
}

.achievement-icon {
  width: 42px;
  height: 42px;
  font-size: 18px;
}

.modal-icon {
  width: 72px;
  height: 72px;
  font-size: 34px;
}

.status-pill,
.points-pill {
  display: inline-flex;
  align-items: center;
  flex: 0 0 auto;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 13px;
  font-weight: 850;
}

.status-pill {
  background: #eef6f4;
  color: #245c55;
}

.points-positive {
  background: #e8f7ed;
  color: #227047;
}

.points-negative {
  background: #ffe7e4;
  color: #a33a2f;
}

.show-more-button,
.modal-close {
  min-height: 38px;
  border: 0;
  border-radius: 8px;
  padding: 0 12px;
  background: #eef5f3;
  color: #245c55;
  font: inherit;
  font-weight: 900;
  cursor: pointer;
}

.show-more-button {
  justify-self: start;
}

.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 50;
  display: grid;
  place-items: center;
  padding: 24px;
  background: rgba(19, 32, 45, 0.42);
}

.achievement-modal {
  position: relative;
  width: min(560px, 100%);
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  gap: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 20px;
  background: #ffffff;
  box-shadow: 0 24px 54px rgba(19, 32, 45, 0.24);
}

.modal-close {
  position: absolute;
  top: 12px;
  right: 12px;
}

.modal-content {
  display: grid;
  gap: 12px;
  padding-right: 92px;
}

.modal-content dl {
  display: grid;
  gap: 8px;
}

.modal-content dt {
  font-size: 12px;
  font-weight: 900;
}

.modal-content dd {
  margin: 2px 0 0;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 920px) {
  .metrics-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 620px) {
  .metrics-grid {
    grid-template-columns: 1fr;
  }

  .compact-row {
    align-items: flex-start;
    flex-wrap: wrap;
  }

  .attendance-summary {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .achievement-modal {
    grid-template-columns: 1fr;
  }

  .modal-content {
    padding-right: 0;
  }
}
</style>
