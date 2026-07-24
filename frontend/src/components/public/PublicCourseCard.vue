<script setup>
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import { getDifficultyLabel, normalizeStatus } from '../../utils/statusLabels'
import { getTeacherNames } from '../../utils/formatters'

const props = defineProps({
  course: {
    type: Object,
    required: true,
  },
})

const visibleGroups = computed(() =>
  (props.course.groups || []).filter((group) => normalizeStatus(group.status) !== 'Archived')
)
</script>

<template>
  <article class="public-course-card">
    <div class="card-topline">
      <span class="course-label">
        {{ getDifficultyLabel(course.difficultyLevel) }} · {{ course.ageFrom }}-{{ course.ageTo }} лет
      </span>
      <span :class="['publish-pill', course.isPublished ? 'published' : 'draft']">
        {{ course.isPublished ? 'Опубликован' : 'Черновик' }}
      </span>
    </div>

    <div>
      <h3>{{ course.title }}</h3>
      <p>{{ course.description || 'Описание курса скоро появится.' }}</p>
    </div>

    <dl class="course-facts">
      <div>
        <dt>Преподаватели</dt>
        <dd>{{ getTeacherNames(course) }}</dd>
      </div>
      <div>
        <dt>Группы</dt>
        <dd>{{ visibleGroups.length }}</dd>
      </div>
    </dl>

    <RouterLink class="secondary-button" :to="`/courses/${course.id}`">
      Подробнее
    </RouterLink>
  </article>
</template>

<style scoped>
.public-course-card {
  display: grid;
  align-content: start;
  gap: 14px;
  min-height: 286px;
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.88);
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.card-topline {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
}

.course-label {
  color: #2f7c72;
  font-size: 14px;
  font-weight: 850;
}

.publish-pill {
  display: inline-flex;
  align-items: center;
  min-height: 28px;
  padding: 0 9px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 850;
}

.publish-pill.published {
  background: #e5f6ec;
  color: #18724b;
}

.publish-pill.draft {
  background: #e8efff;
  color: #315aa6;
}

h3 {
  color: #223141;
  font-size: 20px;
  font-weight: 900;
  line-height: 1.22;
  margin-bottom: 6px;
}

p {
  color: #607080;
  font-size: 14px;
  font-weight: 650;
  line-height: 1.55;
}

.course-facts {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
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
}

.secondary-button {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 44px;
  padding: 0 16px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font-weight: 750;
  text-decoration: none;
}

@media (max-width: 560px) {
  .card-topline,
  .course-facts {
    grid-template-columns: 1fr;
  }

  .card-topline {
    display: grid;
  }
}
</style>
