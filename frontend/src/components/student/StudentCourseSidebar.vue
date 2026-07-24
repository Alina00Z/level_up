<script setup>
import { computed } from 'vue'
import { RouterLink } from 'vue-router'

const props = defineProps({
  course: {
    type: Object,
    required: true,
  },
  topics: {
    type: Array,
    default: () => [],
  },
  roadmapSections: {
    type: Array,
    default: () => [],
  },
  progressItems: {
    type: Array,
    default: () => [],
  },
  selectedTopicId: {
    type: [Number, String],
    default: '',
  },
})

const emit = defineEmits(['select-topic'])

const progressMap = computed(() =>
  new Map(
    props.progressItems.map((item) => [
      Number(item.courseTopicId),
      item,
    ])
  )
)

const roadmapGroups = computed(() => {
  const sections = props.roadmapSections
    .slice()
    .sort((first, second) => Number(first.orderIndex) - Number(second.orderIndex))
    .map((section) => ({
      section,
      topics: props.topics.filter((topic) =>
        Number(topic.roadmapSectionId) === Number(section.id)
      ),
    }))
    .filter((group) => group.topics.length)

  const unsectioned = props.topics.filter((topic) => !topic.roadmapSectionId)

  return [
    ...sections,
    ...(unsectioned.length
      ? [{ section: { id: 'none', title: 'Без раздела', icon: '•' }, topics: unsectioned }]
      : []),
  ]
})

function getProgress(topicId) {
  return progressMap.value.get(Number(topicId)) || null
}

function getMastery(topicId) {
  return getProgress(topicId)?.masteryLevel || 'NotStarted'
}

function getMasteryLabel(topicId) {
  const labels = {
    NotStarted: 'Не начата',
    InProgress: 'Изучается',
    Completed: 'Освоена',
    Confident: 'Уверенно',
  }

  return labels[getMastery(topicId)] || labels.NotStarted
}

function isCompleted(topicId) {
  return Boolean(progressMap.value.get(Number(topicId))?.isCompleted)
}

function isSelected(topicId) {
  return String(topicId) === String(props.selectedTopicId)
}
</script>

<template>
  <aside class="course-sidebar">
    <RouterLink class="back-link" to="/student/courses">Назад к курсам</RouterLink>

    <div class="sidebar-heading">
      <span>Содержание курса</span>
      <strong>{{ course.title }}</strong>
    </div>

    <nav class="topic-tree" aria-label="Содержание курса">
      <article v-if="!topics.length" class="empty-state">
        Темы пока не добавлены.
      </article>

      <section v-for="group in roadmapGroups" :key="group.section.id" class="roadmap-stage">
        <div class="roadmap-heading">
          <span>{{ group.section.icon || '•' }}</span>
          <strong>{{ group.section.title }}</strong>
        </div>

        <div v-for="topic in group.topics" :key="topic.id" class="topic-group">
          <button
            type="button"
            :class="[
              'topic-link',
              `mastery-${getMastery(topic.id)}`,
              { active: isSelected(topic.id), completed: isCompleted(topic.id) },
            ]"
            @click="emit('select-topic', topic.id)"
          >
            <span class="topic-dot"></span>
            <span class="topic-text">
              <strong>{{ topic.title }}</strong>
              <small>
                {{ getMasteryLabel(topic.id) }}
                <span v-if="getProgress(topic.id)?.hasHomework"> · ДЗ</span>
                <span v-if="getProgress(topic.id)?.hasNote"> · заметки</span>
              </small>
            </span>
          </button>

          <div v-if="topic.subtopics?.length" class="subtopic-list">
            <button
              v-for="subtopic in topic.subtopics"
              :key="subtopic.id"
              type="button"
              :class="[
                'topic-link',
                'subtopic-link',
                `mastery-${getMastery(subtopic.id)}`,
                { active: isSelected(subtopic.id), completed: isCompleted(subtopic.id) },
              ]"
              @click="emit('select-topic', subtopic.id)"
            >
              <span class="topic-dot"></span>
              <span class="topic-text">
                <strong>{{ subtopic.title }}</strong>
                <small>
                  {{ getMasteryLabel(subtopic.id) }}
                  <span v-if="getProgress(subtopic.id)?.hasHomework"> · ДЗ</span>
                  <span v-if="getProgress(subtopic.id)?.hasNote"> · заметки</span>
                </small>
              </span>
            </button>
          </div>
        </div>
      </section>
    </nav>
  </aside>
</template>

<style scoped>
.course-sidebar {
  position: sticky;
  top: 0;
  align-self: flex-start;
  display: grid;
  align-content: start;
  gap: 18px;
  width: 292px;
  height: calc(100vh - 72px);
  max-height: calc(100vh - 72px);
  padding: 24px 18px;
  overflow-y: auto;
  border-right: 1px solid #dce6e2;
  background: #ffffff;
  box-shadow: 10px 0 28px rgba(28, 56, 52, 0.06);
}


.back-link {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  min-height: 38px;
  padding: 0 12px;
  border-radius: 8px;
  background: #eef6f4;
  color: #245c55;
  font-weight: 850;
  text-decoration: none;
}

.sidebar-heading {
  display: grid;
  gap: 5px;
  padding: 0 4px;
}

.sidebar-heading span,
.empty-state {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.sidebar-heading strong {
  color: #172331;
  font-size: 20px;
  font-weight: 900;
}

.topic-tree,
.roadmap-stage,
.topic-group,
.subtopic-list {
  display: grid;
  gap: 7px;
}

.roadmap-stage {
  gap: 10px;
  padding: 10px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #fbfdfc;
}

.roadmap-heading {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #172331;
  font-weight: 950;
}

.roadmap-heading span {
  display: grid;
  width: 28px;
  height: 28px;
  place-items: center;
  border-radius: 8px;
  background: #eef6f4;
  color: #245c55;
}

.subtopic-list {
  padding-left: 18px;
}

.topic-link {
  display: grid;
  grid-template-columns: 12px minmax(0, 1fr);
  align-items: start;
  gap: 9px;
  width: 100%;
  min-height: 42px;
  padding: 9px 11px;
  border: 1px solid transparent;
  border-radius: 8px;
  background: transparent;
  color: #51606e;
  font: inherit;
  font-weight: 850;
  text-align: left;
  cursor: pointer;
}

.topic-text {
  display: grid;
  gap: 3px;
  min-width: 0;
}

.topic-text strong {
  color: inherit;
  font-size: 14px;
  overflow-wrap: anywhere;
}

.topic-text small {
  color: #7a8793;
  font-size: 12px;
  font-weight: 800;
}

.topic-link.active {
  border-color: #245c55;
  background: #eef8f6;
  color: #172331;
}

.topic-link.completed {
  color: #1f7a55;
}

.topic-dot {
  width: 9px;
  height: 9px;
  border-radius: 999px;
  background: #c9d6d1;
}

.topic-link.completed .topic-dot {
  background: #2d9b68;
}

.topic-link.mastery-NotStarted .topic-dot {
  background: #c9d6d1;
}

.topic-link.mastery-InProgress .topic-dot {
  background: #2f80ed;
}

.topic-link.mastery-Completed .topic-dot {
  background: #2d9b68;
}

.topic-link.mastery-Confident .topic-dot {
  background: #8b5cf6;
  box-shadow: 0 0 0 3px rgba(139, 92, 246, 0.14);
}

.topic-link.mastery-InProgress {
  color: #2563a8;
}

.topic-link.mastery-Completed {
  color: #1f7a55;
}

.topic-link.mastery-Confident {
  color: #6d3fc4;
}

.topic-link.active .topic-dot {
  background: #245c55;
}

.subtopic-link {
  min-height: 38px;
  font-size: 14px;
}

@media (max-width: 900px) {
  .course-sidebar {
    position: static;
    width: auto;
    border-right: 0;
    border-bottom: 1px solid #dce6e2;
  }
}
</style>
