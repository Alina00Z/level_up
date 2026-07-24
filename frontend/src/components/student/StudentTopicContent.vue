<script setup>
import { computed } from 'vue'
import StudentTopicHomework from './StudentTopicHomework.vue'
import StudentTopicNote from './StudentTopicNote.vue'

const props = defineProps({
  topic: {
    type: Object,
    default: null,
  },
  progress: {
    type: Object,
    default: null,
  },
  courseProgress: {
    type: Object,
    default: null,
  },
  sessions: {
    type: Array,
    default: () => [],
  },
  homeworkItems: {
    type: Array,
    default: () => [],
  },
  highlightedHomeworkId: {
    type: [Number, String],
    default: '',
  },
})

const emit = defineEmits(['homework-submitted'])

const topicSessions = computed(() =>
  props.sessions
    .filter((session) => Number(session.courseTopicId) === Number(props.topic?.id))
    .sort((first, second) => new Date(first.startTime) - new Date(second.startTime))
)

const masteryMeta = computed(() => {
  const mastery = props.progress?.masteryLevel || 'NotStarted'
  const items = {
    NotStarted: { label: 'Не начата', className: 'not-started' },
    InProgress: { label: 'Изучается', className: 'in-progress' },
    Completed: { label: 'Освоена', className: 'completed' },
    Confident: { label: 'Уверенно освоена', className: 'confident' },
  }

  return items[mastery] || items.NotStarted
})

const topicProgressText = computed(() => {
  if (!props.progress) return '0%'

  const completedParts = [
    props.progress.attendanceCompleted,
    props.progress.homeworkCompleted,
    props.progress.isManuallyCompleted,
  ].filter(Boolean).length

  if (props.progress.isCompleted) return '100%'
  return `${Math.round((completedParts / 3) * 100)}%`
})
</script>

<template>
  <section v-if="topic" class="topic-content">
    <section v-if="courseProgress" class="course-progress-panel">
      <div>
        <span class="section-label">Путь по курсу</span>
        <strong>
          Пройдено {{ courseProgress.completed }} из {{ courseProgress.total }} тем — {{ courseProgress.percent }}%
        </strong>
      </div>
      <div class="progress-track">
        <span :style="{ width: `${courseProgress.percent}%` }"></span>
      </div>
      <small>{{ courseProgress.label }}</small>
    </section>

    <header class="topic-heading">
      <div>
        <h1>{{ topic.title }}</h1>
        <p v-if="topic.description">{{ topic.description }}</p>
      </div>
      <div class="topic-status">
        <strong :class="['mastery-pill', masteryMeta.className]">{{ masteryMeta.label }}</strong>
        <small>Прогресс темы: {{ topicProgressText }}</small>
        <small v-if="topic.basePoints">Базовые баллы: {{ topic.basePoints }} XP</small>
      </div>
    </header>

    <section class="topic-columns">
      <article class="lesson-panel">
        <div>
          <span class="section-label">Урок</span>
        </div>

        <p v-if="topic.lessonStudentText" class="lesson-text">
          {{ topic.lessonStudentText }}
        </p>
        <article v-else class="empty-state">
          Материал урока пока не добавлен.
        </article>
      </article>

      <StudentTopicNote :topic-id="topic.id" @saved="emit('homework-submitted')" />
    </section>

    <StudentTopicHomework
      :homework-items="homeworkItems"
      :highlighted-homework-id="highlightedHomeworkId"
      @submitted="emit('homework-submitted')"
    />
  </section>

  <article v-else class="empty-state">
    Выберите тему слева, чтобы открыть урок, тетрадь и домашнее задание.
  </article>
</template>

<style scoped>
.topic-content,
.topic-heading,
.lesson-panel,
.course-progress-panel {
  display: grid;
  gap: 16px;
}

.topic-heading,
.lesson-panel,
.course-progress-panel,
.empty-state {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.topic-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
}

.topic-status {
  display: grid;
  justify-items: end;
  gap: 6px;
}

.section-label,
p,
small {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.empty-state {
  color: #334155;
  font-size: 14px;
  font-weight: 800;
  line-height: 1.5;
}

h1,
h2,
h3,
strong {
  color: #172331;
}

.course-progress-panel strong {
  display: block;
  margin-top: 4px;
  color: #172331;
  font-size: 18px;
  font-weight: 900;
}

.progress-track {
  height: 10px;
  overflow: hidden;
  border-radius: 999px;
  background: #e4ece8;
}

.progress-track span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: #245c55;
}

.mastery-pill {
  display: inline-flex;
  align-items: center;
  min-height: 30px;
  padding: 0 10px;
  border-radius: 8px;
  font-size: 13px;
  font-weight: 900;
}

.mastery-pill.not-started {
  background: #eef2f4;
  color: #607080;
}

.mastery-pill.in-progress {
  background: #e7f0ff;
  color: #2563a8;
}

.mastery-pill.completed {
  background: #e5f6ed;
  color: #1f7a55;
}

.mastery-pill.confident {
  background: #f1eaff;
  color: #6d3fc4;
}

.topic-columns {
  display: grid;
  grid-template-columns: minmax(0, 0.9fr) minmax(360px, 1fr);
  gap: 16px;
  align-items: start;
}

.lesson-text {
  color: #172331;
  font-size: 15px;
  font-weight: 650;
  line-height: 1.7;
  white-space: pre-wrap;
}

@media (max-width: 1100px) {
  .topic-columns {
    grid-template-columns: 1fr;
  }

  .topic-heading {
    grid-template-columns: 1fr;
  }

  .topic-status {
    justify-items: start;
  }
}
</style>
