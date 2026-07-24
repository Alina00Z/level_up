<script setup>
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import StudentCourseSidebar from '../../components/student/StudentCourseSidebar.vue'
import StudentTopicContent from '../../components/student/StudentTopicContent.vue'
import { getCurrentUser } from '../../api/authApi'
import {
  flattenTopics,
  loadStudentCoursesData,
} from '../../api/studentLearningApi'
import { getRoadmapSections } from '../../api/roadmapSectionsApi'

const route = useRoute()
const router = useRouter()
const currentUser = ref(getCurrentUser())
const courseEntry = ref(null)
const roadmapSections = ref([])
const loading = ref(false)
const error = ref('')
const selectedTopicId = ref('')

const course = computed(() => courseEntry.value?.course || null)
const topics = computed(() => course.value?.topics || [])
const flatTopics = computed(() => flattenTopics(topics.value))
const selectedTopic = computed(() =>
  flatTopics.value.find((topic) => String(topic.id) === String(selectedTopicId.value)) || null
)
const progressMap = computed(() =>
  new Map((courseEntry.value?.progress || []).map((item) => [Number(item.courseTopicId), item]))
)
const selectedTopicProgress = computed(() =>
  progressMap.value.get(Number(selectedTopicId.value)) || null
)
const courseProgressSummary = computed(() => {
  const total = flatTopics.value.length
  const completed = flatTopics.value.filter((topic) =>
    progressMap.value.get(Number(topic.id))?.isCompleted
  ).length
  const confident = flatTopics.value.filter((topic) =>
    progressMap.value.get(Number(topic.id))?.masteryLevel === 'Confident'
  ).length
  const inProgress = flatTopics.value.filter((topic) =>
    progressMap.value.get(Number(topic.id))?.masteryLevel === 'InProgress'
  ).length
  const percent = total ? Math.round((completed / total) * 100) : 0
  let label = 'Путь ещё не начат'

  if (total && confident === total) label = 'Уверенное освоение'
  else if (total && completed === total) label = 'Курс освоен'
  else if (completed || inProgress) label = 'В процессе'

  return { total, completed, percent, label }
})

const topicSessions = computed(() =>
  (courseEntry.value?.sessions || []).filter((session) =>
    Number(session.courseTopicId) === Number(selectedTopicId.value)
  )
)

const topicHomeworkItems = computed(() =>
  (courseEntry.value?.homeworkItems || []).filter((item) => {
    return Number(item.assignment?.courseTopicId) === Number(selectedTopicId.value)
  })
)

function selectTopic(topicId, options = {}) {
  selectedTopicId.value = topicId

  if (!options.skipRoute) {
    router.replace({
      path: route.path,
      query: {
        ...route.query,
        topicId,
        homeworkId: options.homeworkId || undefined,
      },
      hash: options.hash || '',
    })
  }
}

function selectTopicFromRoute() {
  const queryTopicId = route.query.topicId
  const queryHomeworkId = route.query.homeworkId
  const homeworkTopicId = queryHomeworkId
    ? courseEntry.value?.homeworkItems.find((item) =>
        String(item.assignment.id) === String(queryHomeworkId)
      )?.assignment?.courseTopicId
    : null
  const nextTopicId = queryTopicId || homeworkTopicId || flatTopics.value[0]?.id || ''

  if (nextTopicId) {
    selectedTopicId.value = nextTopicId
  }
}

async function scrollToHomeworkIfNeeded() {
  if (route.hash !== '#homework') return

  await nextTick()
  document.getElementById('homework')?.scrollIntoView({
    behavior: 'smooth',
    block: 'start',
  })
}

async function loadWorkspace() {
  if (!currentUser.value?.id) return

  loading.value = true
  error.value = ''

  try {
    const data = await loadStudentCoursesData(currentUser.value.id, currentUser.value)
    courseEntry.value = data.courses.find((item) =>
      Number(item.course.id) === Number(route.params.courseId)
    ) || null

    if (!courseEntry.value) {
      error.value = 'Курс не найден среди ваших курсов.'
      return
    }

    roadmapSections.value = await getRoadmapSections(route.params.courseId).catch(() => [])
    selectTopicFromRoute()
    await scrollToHomeworkIfNeeded()
  } catch (err) {
    error.value = err.message || 'Не удалось открыть курс.'
  } finally {
    loading.value = false
  }
}

watch(
  () => [route.query.topicId, route.query.homeworkId, route.hash],
  async () => {
    if (!courseEntry.value) return

    selectTopicFromRoute()
    await scrollToHomeworkIfNeeded()
  }
)

watch(
  () => route.params.courseId,
  async () => {
    await loadWorkspace()
  }
)

onMounted(loadWorkspace)
</script>

<template>
  <div class="course-workspace">
    <StudentCourseSidebar
      v-if="course"
      :course="course"
      :topics="topics"
      :roadmap-sections="roadmapSections"
      :progress-items="courseEntry?.progress || []"
      :selected-topic-id="selectedTopicId"
      @select-topic="selectTopic"
    />

    <main class="workspace-content">
      <p v-if="loading" class="muted">Загрузка курса...</p>
      <p v-else-if="error" class="error-message">{{ error }}</p>

      <StudentTopicContent
        v-else
        :topic="selectedTopic"
        :progress="selectedTopicProgress"
        :course-progress="courseProgressSummary"
        :sessions="topicSessions"
        :homework-items="topicHomeworkItems"
        :highlighted-homework-id="route.query.homeworkId"
        @homework-submitted="loadWorkspace"
      />
    </main>
  </div>
</template>

<style scoped>
.course-workspace {
  display: flex;
  align-items: flex-start;
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  color: #1d2733;
}

.workspace-content {
  flex: 1;
  min-width: 0;
  height: calc(100vh - 72px);
  padding: 32px;
  overflow-y: auto;
}

.course-progress-panel {
  display: grid;
  gap: 10px;
  margin-bottom: 16px;
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.muted {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 900px) {
  .workspace-content {
    margin-left: 0;
    padding: 22px;
  }
}
</style>
