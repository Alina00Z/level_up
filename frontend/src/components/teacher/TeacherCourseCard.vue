<script setup>
import { computed } from 'vue'
import { getDifficultyLabel } from '../../utils/statusLabels'
import { getTeacherNames } from '../../utils/formatters'

const props = defineProps({
  course: {
    type: Object,
    required: true,
  },
  loadingAction: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['open', 'publish', 'unpublish'])

const groupsCount = computed(() => props.course.groups?.length || 0)
const topicsCount = computed(() => props.course.topics?.length || 0)
</script>

<template>
  <article class="teacher-course-card">
    <div class="card-main">
      <div class="card-topline">
        <span class="course-label">
          {{ getDifficultyLabel(course.difficultyLevel) }} · {{ course.ageFrom }}-{{ course.ageTo }} лет
        </span>
        <span :class="['status-pill', course.isPublished ? 'published' : 'draft']">
          {{ course.isPublished ? 'Опубликован' : 'Черновик' }}
        </span>
      </div>

      <h3>{{ course.title }}</h3>
      <p>{{ course.description || 'Описание не указано' }}</p>

      <dl class="course-facts">
        <div>
          <dt>Группы</dt>
          <dd>{{ groupsCount }}</dd>
        </div>
        <div>
          <dt>Темы</dt>
          <dd>{{ topicsCount }}</dd>
        </div>
        <div class="wide-fact">
          <dt>Преподаватели</dt>
          <dd>{{ getTeacherNames(course) }}</dd>
        </div>
      </dl>
    </div>

    <div class="card-actions">
      <button type="button" class="primary-button" @click="emit('open', course)">
        Открыть
      </button>

      <button
        v-if="!course.isPublished"
        type="button"
        class="secondary-button"
        :disabled="loadingAction"
        @click="emit('publish', course)"
      >
        Опубликовать
      </button>

      <button
        v-else
        type="button"
        class="secondary-button"
        :disabled="loadingAction"
        @click="emit('unpublish', course)"
      >
        Снять с публикации
      </button>
    </div>
  </article>
</template>

<style scoped>
.teacher-course-card {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 18px;
  align-items: start;
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.9);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.card-main {
  display: grid;
  gap: 12px;
  min-width: 0;
}

.card-topline {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.course-label {
  color: #2f7c72;
  font-size: 13px;
  font-weight: 850;
}

h3 {
  color: #223141;
  font-size: 20px;
  font-weight: 900;
  line-height: 1.22;
}

p {
  color: #607080;
  font-size: 14px;
  line-height: 1.55;
}

.course-facts {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

dt {
  color: #607080;
  font-size: 13px;
  font-weight: 700;
}

dd {
  color: #263645;
  font-weight: 760;
  overflow-wrap: anywhere;
}

.wide-fact {
  min-width: 0;
}

.status-pill {
  display: inline-flex;
  align-items: center;
  min-height: 28px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 850;
}

.status-pill.published {
  background: #e5f6ec;
  color: #18724b;
}

.status-pill.draft {
  background: #e8efff;
  color: #315aa6;
}

.card-actions {
  display: grid;
  justify-items: end;
  gap: 10px;
}

.primary-button,
.secondary-button {
  min-width: 150px;
  height: 42px;
  padding: 0 14px;
  border-radius: 8px;
  font-weight: 750;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.secondary-button {
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
}

button {
  cursor: pointer;
  font: inherit;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.58;
}

@media (max-width: 760px) {
  .teacher-course-card,
  .course-facts {
    grid-template-columns: 1fr;
  }

  .card-actions {
    justify-items: stretch;
  }

  .primary-button,
  .secondary-button {
    width: 100%;
  }
}
</style>
