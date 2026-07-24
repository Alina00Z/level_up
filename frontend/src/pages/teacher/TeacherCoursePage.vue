<script setup>
import { computed, nextTick, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import TeacherCourseWorkspaceSidebar from '../../components/teacher/TeacherCourseWorkspaceSidebar.vue'
import TeacherCourseTopicEditor from '../../components/teacher/TeacherCourseTopicEditor.vue'
import TeacherCourseInfoPanel from '../../components/teacher/TeacherCourseInfoPanel.vue'
import TeacherCourseGroupsPanel from '../../components/teacher/TeacherCourseGroupsPanel.vue'
import TeacherCourseHomeworkPanel from '../../components/teacher/TeacherCourseHomeworkPanel.vue'
import {
  addTeacherToCourse,
  getCourse,
  getCourseTeachers,
  publishCourse,
  removeTeacherFromCourse,
  unpublishCourse,
} from '../../api/coursesApi'
import {
  createTopic,
  deleteTopic,
  getTopicsByCourse,
  updateTopic,
  updateTopicLessonTexts,
} from '../../api/courseTopicsApi'
import {
  createTopicHomeworkAssignment,
  deleteHomeworkAssignment,
  getHomeworkByCourse,
  getHomeworkByTopic,
  updateHomeworkAssignment,
} from '../../api/homeworkApi'
import { getGroupsByCourse } from '../../api/groupsApi'
import {
  createRoadmapSection,
  deleteRoadmapSection,
  getRoadmapSections,
  updateRoadmapSection,
} from '../../api/roadmapSectionsApi'
import { getTeachers } from '../../api/teachersApi'

const route = useRoute()

const course = ref(null)
const topics = ref([])
const roadmapSections = ref([])
const groups = ref([])
const courseTeachers = ref([])
const allTeachers = ref([])
const selectedView = ref('content')
const selectedTopicId = ref('')
const selectedTopicDraft = ref(null)
const selectedTopicHomework = ref([])
const courseHomework = ref([])
const highlightedHomeworkId = ref('')
const homeworkDraft = ref(createHomeworkDraft())
const loading = ref(false)
const pageError = ref('')
const topicError = ref('')
const homeworkPageError = ref('')
const teacherError = ref('')
const actionLoading = ref(false)
const topicSaving = ref(false)
const homeworkSaving = ref(false)
const courseHomeworkLoading = ref(false)
const roadmapSaving = ref(false)

const flatTopics = computed(() => topics.value.flatMap((topic) => [
  topic,
  ...(topic.subtopics || []),
]))

const selectedTopic = computed(() =>
  flatTopics.value.find((topic) => Number(topic.id) === Number(selectedTopicId.value)) || null
)

function createHomeworkDraft(assignment = null) {
  return {
    id: assignment?.id || null,
    title: assignment?.title || '',
    teacherText: assignment?.teacherText || '',
    studentText: assignment?.studentText || '',
    maxPoints: assignment?.maxPoints ?? 0,
    requiresSubmission: assignment?.requiresSubmission ?? true,
    codeLanguage: assignment?.codeLanguage || '',
    starterCode: assignment?.starterCode || '',
    isRequired: assignment?.isRequired ?? true,
  }
}

function makeTopicDraft(topic) {
  if (!topic) return null

  return {
    id: topic.id,
    courseId: topic.courseId,
    parentTopicId: topic.parentTopicId,
    title: topic.title || '',
    description: topic.description || '',
    orderIndex: topic.orderIndex || 1,
    basePoints: topic.basePoints || 0,
    completionRule: topic.completionRule ?? 1,
    lessonTeacherText: topic.lessonTeacherText || '',
    lessonStudentText: topic.lessonStudentText || '',
    roadmapSectionId: topic.roadmapSectionId || '',
  }
}

async function loadCoursePage() {
  loading.value = true
  pageError.value = ''
  topicError.value = ''
  teacherError.value = ''

  try {
    const courseId = route.params.id
    const [courseData, topicsData, roadmapData, groupsData, teachersData, allTeachersData] = await Promise.all([
      getCourse(courseId),
      getTopicsByCourse(courseId),
      getRoadmapSections(courseId),
      getGroupsByCourse(courseId),
      getCourseTeachers(courseId),
      getTeachers(),
    ])

    course.value = courseData
    topics.value = topicsData || []
    roadmapSections.value = roadmapData || []
    groups.value = groupsData || []
    courseTeachers.value = teachersData || []
    allTeachers.value = allTeachersData || []
    selectedView.value = route.query.mode === 'homework' ? 'homework' : 'content'

    const routeTopicId = route.query.topicId
    const firstTopicId = routeTopicId || topics.value[0]?.id || topics.value[0]?.subtopics?.[0]?.id || ''
    if (firstTopicId) {
      await selectTopic(firstTopicId)
      await applyHomeworkRouteFocus()
    } else {
      selectedTopicId.value = ''
      selectedTopicDraft.value = null
      selectedTopicHomework.value = []
    }

    if (selectedView.value === 'homework') {
      await loadCourseHomework()
    }
  } catch (err) {
    pageError.value = err.message || 'Не удалось загрузить курс.'
  } finally {
    loading.value = false
  }
}

async function refreshCourseShell() {
  const courseId = route.params.id
  const [courseData, groupsData, teachersData] = await Promise.all([
    getCourse(courseId),
    getGroupsByCourse(courseId),
    getCourseTeachers(courseId),
  ])

  course.value = courseData
  groups.value = groupsData || []
  courseTeachers.value = teachersData || []
}

async function refreshTopics(keepSelection = true) {
  const [topicsData, roadmapData] = await Promise.all([
    getTopicsByCourse(route.params.id),
    getRoadmapSections(route.params.id),
  ])

  topics.value = topicsData || []
  roadmapSections.value = roadmapData || []

  if (!keepSelection) return

  if (selectedTopicId.value && selectedTopic.value) {
    selectedTopicDraft.value = makeTopicDraft(selectedTopic.value)
    return
  }

  const firstTopicId = topics.value[0]?.id || topics.value[0]?.subtopics?.[0]?.id || ''
  if (firstTopicId) {
    await selectTopic(firstTopicId)
  } else {
    selectedTopicId.value = ''
    selectedTopicDraft.value = null
    selectedTopicHomework.value = []
  }
}

async function selectTopic(topicId) {
  if (!topicId) return

  selectedView.value = 'content'
  selectedTopicId.value = topicId
  selectedTopicDraft.value = makeTopicDraft(selectedTopic.value)
  homeworkDraft.value = createHomeworkDraft()
  topicError.value = ''

  try {
    selectedTopicHomework.value = await getHomeworkByTopic(topicId) || []
  } catch (err) {
    topicError.value = err.message || 'Не удалось загрузить домашние задания темы.'
  }
}

async function loadCourseHomework() {
  if (!route.params.id) return

  courseHomeworkLoading.value = true
  homeworkPageError.value = ''

  try {
    courseHomework.value = await getHomeworkByCourse(route.params.id) || []
  } catch (err) {
    homeworkPageError.value = err.message || 'Не удалось загрузить домашние задания курса.'
  } finally {
    courseHomeworkLoading.value = false
  }
}

async function applyHomeworkRouteFocus() {
  const homeworkId = route.query.homeworkId

  if (!homeworkId) return

  highlightedHomeworkId.value = String(homeworkId)
  const homework = selectedTopicHomework.value.find((item) =>
    String(item.id) === String(homeworkId)
  )

  if (homework) {
    editHomework(homework)
  }

  await nextTick()
  document.getElementById(`teacher-homework-${homeworkId}`)?.scrollIntoView({
    behavior: 'smooth',
    block: 'center',
  })
}

async function selectView(view) {
  selectedView.value = view

  if (view === 'homework') {
    await loadCourseHomework()
  }
}

async function addCourseTopic(parentTopic = null) {
  if (!course.value) return

  topicError.value = ''

  try {
    const siblings = parentTopic ? parentTopic.subtopics || [] : topics.value
    const created = await createTopic({
      courseId: Number(course.value.id),
      parentTopicId: parentTopic?.id || null,
      title: parentTopic ? 'Новая подтема' : 'Новая тема',
      description: '',
      orderIndex: siblings.length + 1,
      basePoints: 0,
      completionRule: 1,
      lessonTeacherText: '',
      lessonStudentText: '',
      roadmapSectionId: parentTopic?.roadmapSectionId || null,
    })

    await refreshTopics(false)
    await selectTopic(created.id)
  } catch (err) {
    topicError.value = err.message || 'Не удалось создать тему.'
  }
}

async function saveSelectedTopic() {
  if (!selectedTopicDraft.value) return

  topicSaving.value = true
  topicError.value = ''

  try {
    const draft = selectedTopicDraft.value
    await updateTopic(draft.id, {
      id: draft.id,
      courseId: draft.courseId,
      parentTopicId: draft.parentTopicId,
      title: draft.title,
      description: draft.description,
      orderIndex: Number(draft.orderIndex),
      basePoints: Number(draft.basePoints),
      completionRule: Number(draft.completionRule),
      roadmapSectionId: draft.roadmapSectionId ? Number(draft.roadmapSectionId) : null,
    })
    await updateTopicLessonTexts(draft.id, {
      lessonTeacherText: draft.lessonTeacherText,
      lessonStudentText: draft.lessonStudentText,
    })
    await refreshTopics()
  } catch (err) {
    topicError.value = err.message || 'Не удалось сохранить тему.'
  } finally {
    topicSaving.value = false
  }
}

async function addRoadmapSection() {
  if (!course.value) return

  roadmapSaving.value = true
  topicError.value = ''

  try {
    await createRoadmapSection(course.value.id, {
      title: 'Новый этап',
      description: '',
      icon: '★',
      orderIndex: roadmapSections.value.length + 1,
    })
    roadmapSections.value = await getRoadmapSections(course.value.id) || []
  } catch (err) {
    topicError.value = err.message || 'Не удалось создать раздел roadmap.'
  } finally {
    roadmapSaving.value = false
  }
}

async function saveRoadmapSection(section) {
  roadmapSaving.value = true
  topicError.value = ''

  try {
    await updateRoadmapSection(section.id, {
      title: section.title,
      description: section.description,
      icon: section.icon,
      orderIndex: Number(section.orderIndex),
    })
    roadmapSections.value = await getRoadmapSections(course.value.id) || []
  } catch (err) {
    topicError.value = err.message || 'Не удалось сохранить раздел roadmap.'
  } finally {
    roadmapSaving.value = false
  }
}

async function removeRoadmapSection(section) {
  roadmapSaving.value = true
  topicError.value = ''

  try {
    await deleteRoadmapSection(section.id)
    await refreshTopics()
  } catch (err) {
    topicError.value = err.message || 'Не удалось удалить раздел roadmap.'
  } finally {
    roadmapSaving.value = false
  }
}

function getDeleteTopicErrorMessage(err) {
  const message = err.message || ''

  if (message.includes('подтем')) {
    return 'Нельзя удалить тему, у которой есть подтемы.'
  }

  return message || 'Не удалось удалить тему.'
}

async function removeSelectedTopic() {
  if (!selectedTopicDraft.value) return

  topicSaving.value = true
  topicError.value = ''

  try {
    const deletedTopicId = selectedTopicDraft.value.id
    await deleteTopic(deletedTopicId)

    if (Number(selectedTopicId.value) === Number(deletedTopicId)) {
      selectedTopicId.value = ''
      selectedTopicDraft.value = null
      selectedTopicHomework.value = []
      homeworkDraft.value = createHomeworkDraft()
    }

    await refreshTopics()
  } catch (err) {
    topicError.value = getDeleteTopicErrorMessage(err)
  } finally {
    topicSaving.value = false
  }
}

function editHomework(assignment) {
  homeworkDraft.value = createHomeworkDraft(assignment)
}

function resetHomeworkDraft() {
  homeworkDraft.value = createHomeworkDraft()
}

async function saveHomework() {
  if (!selectedTopic.value) return

  homeworkSaving.value = true
  topicError.value = ''

  const payload = {
    courseTopicId: Number(selectedTopic.value.id),
    title: homeworkDraft.value.title,
    teacherText: homeworkDraft.value.teacherText,
    studentText: homeworkDraft.value.studentText,
    maxPoints: Number(homeworkDraft.value.maxPoints),
    requiresSubmission: homeworkDraft.value.requiresSubmission,
    codeLanguage: homeworkDraft.value.codeLanguage,
    starterCode: homeworkDraft.value.starterCode,
    isRequired: homeworkDraft.value.isRequired,
  }

  try {
    if (homeworkDraft.value.id) {
      await updateHomeworkAssignment(homeworkDraft.value.id, {
        ...payload,
        sessionId: 0,
        dueDate: null,
      })
    } else {
      await createTopicHomeworkAssignment(selectedTopic.value.id, payload)
    }

    selectedTopicHomework.value = await getHomeworkByTopic(selectedTopic.value.id) || []
    if (selectedView.value === 'homework') {
      await loadCourseHomework()
    }
    resetHomeworkDraft()
  } catch (err) {
    topicError.value = err.message || 'Не удалось сохранить домашнее задание.'
  } finally {
    homeworkSaving.value = false
  }
}

async function removeHomework(assignment) {
  if (!selectedTopic.value) return

  homeworkSaving.value = true
  topicError.value = ''

  try {
    await deleteHomeworkAssignment(assignment.id)
    selectedTopicHomework.value = await getHomeworkByTopic(selectedTopic.value.id) || []
  } catch (err) {
    topicError.value = err.message || 'Не удалось удалить домашнее задание.'
  } finally {
    homeworkSaving.value = false
  }
}

async function removeCourseHomework(assignment) {
  homeworkSaving.value = true
  homeworkPageError.value = ''

  try {
    await deleteHomeworkAssignment(assignment.id)
    await loadCourseHomework()

    if (selectedTopic.value && Number(selectedTopic.value.id) === Number(assignment.courseTopicId)) {
      selectedTopicHomework.value = await getHomeworkByTopic(selectedTopic.value.id) || []
    }
  } catch (err) {
    homeworkPageError.value = err.message || 'Не удалось удалить домашнее задание.'
  } finally {
    homeworkSaving.value = false
  }
}

async function editCourseHomework(assignment) {
  if (assignment.courseTopicId) {
    await selectTopic(assignment.courseTopicId)
  } else {
    selectedView.value = 'content'
  }

  editHomework(assignment)
  highlightedHomeworkId.value = String(assignment.id)

  await nextTick()
  document.getElementById(`teacher-homework-${assignment.id}`)?.scrollIntoView({
    behavior: 'smooth',
    block: 'center',
  })
}

async function startCourseHomeworkCreation() {
  selectedView.value = 'content'
  resetHomeworkDraft()

  if (!selectedTopic.value) {
    const firstTopicId = topics.value[0]?.id || topics.value[0]?.subtopics?.[0]?.id || ''
    if (firstTopicId) {
      await selectTopic(firstTopicId)
    }
  }

  await nextTick()
  document.getElementById('teacher-homework-form')?.scrollIntoView({
    behavior: 'smooth',
    block: 'center',
  })
}

async function publish() {
  if (!course.value) return

  actionLoading.value = true
  pageError.value = ''

  try {
    await publishCourse(course.value.id)
    await refreshCourseShell()
  } catch (err) {
    pageError.value = err.message || 'Не удалось опубликовать курс.'
  } finally {
    actionLoading.value = false
  }
}

async function unpublish() {
  if (!course.value) return

  actionLoading.value = true
  pageError.value = ''

  try {
    await unpublishCourse(course.value.id)
    await refreshCourseShell()
  } catch (err) {
    pageError.value = err.message || 'Не удалось снять курс с публикации.'
  } finally {
    actionLoading.value = false
  }
}

async function addTeacher(teacherId) {
  teacherError.value = ''

  if (!teacherId) {
    teacherError.value = 'Выберите преподавателя.'
    return
  }

  actionLoading.value = true

  try {
    await addTeacherToCourse(route.params.id, teacherId)
    await refreshCourseShell()
  } catch (err) {
    teacherError.value = err.message || 'Не удалось добавить преподавателя.'
  } finally {
    actionLoading.value = false
  }
}

async function removeTeacher(teacher) {
  teacherError.value = ''

  if (courseTeachers.value.length <= 1) {
    teacherError.value = 'Нельзя удалить последнего преподавателя курса.'
    return
  }

  actionLoading.value = true

  try {
    await removeTeacherFromCourse(route.params.id, teacher.id)
    await refreshCourseShell()
  } catch (err) {
    teacherError.value = err.message || 'Не удалось удалить преподавателя.'
  } finally {
    actionLoading.value = false
  }
}

onMounted(loadCoursePage)
</script>

<template>
  <main class="teacher-course-workspace">
    <p v-if="loading" class="state-message">Загрузка курса...</p>
    <p v-else-if="pageError" class="error-message">{{ pageError }}</p>

    <template v-else-if="course">
      <TeacherCourseWorkspaceSidebar
        :course="course"
        :topics="topics"
        :roadmap-sections="roadmapSections"
        :groups="groups"
        :selected-view="selectedView"
        :selected-topic-id="selectedTopicId"
        @select-view="selectView"
        @select-topic="selectTopic"
        @add-topic="addCourseTopic()"
        @add-subtopic="addCourseTopic"
        @add-roadmap-section="addRoadmapSection"
        @save-roadmap-section="saveRoadmapSection"
        @delete-roadmap-section="removeRoadmapSection"
      />

      <section class="workspace-content">
        <TeacherCourseTopicEditor
          v-if="selectedView === 'content'"
          :topic-draft="selectedTopicDraft"
          :roadmap-sections="roadmapSections"
          :homework-items="selectedTopicHomework"
          :homework-draft="homeworkDraft"
          :highlighted-homework-id="highlightedHomeworkId"
          :topic-saving="topicSaving"
          :homework-saving="homeworkSaving"
          :error="topicError"
          @save-topic="saveSelectedTopic"
          @delete-topic="removeSelectedTopic"
          @edit-homework="editHomework"
          @save-homework="saveHomework"
          @delete-homework="removeHomework"
          @reset-homework="resetHomeworkDraft"
        >
          <template #empty-action>
            <button type="button" class="primary-button" @click="addCourseTopic()">
              Добавить первую тему
            </button>
          </template>
        </TeacherCourseTopicEditor>

        <TeacherCourseInfoPanel
          v-else-if="selectedView === 'info'"
          :course="course"
          :course-teachers="courseTeachers"
          :all-teachers="allTeachers"
          :action-loading="actionLoading"
          :teacher-error="teacherError"
          @publish="publish"
          @unpublish="unpublish"
          @add-teacher="addTeacher"
          @remove-teacher="removeTeacher"
        />

        <TeacherCourseGroupsPanel
          v-else-if="selectedView === 'groups'"
          :course="course"
          :groups="groups"
        />

        <TeacherCourseHomeworkPanel
          v-else
          :homework-items="courseHomework"
          :groups="groups"
          :loading="courseHomeworkLoading"
          :saving="homeworkSaving"
          :error="homeworkPageError"
          @create-homework="startCourseHomeworkCreation"
          @edit-homework="editCourseHomework"
          @delete-homework="removeCourseHomework"
          @reload="loadCourseHomework"
        />
      </section>
    </template>
  </main>
</template>

<style scoped>
.teacher-course-workspace {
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

.state-message,
.error-message {
  margin: 32px;
  font-size: 14px;
  font-weight: 800;
}

.state-message {
  color: #607080;
}

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
}

.primary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 42px;
  padding: 0 14px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}

@media (max-width: 900px) {
  .teacher-course-workspace {
    display: block;
  }

  .workspace-content {
    height: auto;
    padding: 22px;
    overflow: visible;
  }
}
</style>
