<script setup>
import { computed, ref, watch } from 'vue'
import { getDifficultyLabel } from '../../utils/statusLabels'
import { formatFullDate } from '../../utils/formatters'

const props = defineProps({
  course: {
    type: Object,
    required: true,
  },
  courseTeachers: {
    type: Array,
    default: () => [],
  },
  allTeachers: {
    type: Array,
    default: () => [],
  },
  actionLoading: {
    type: Boolean,
    default: false,
  },
  teacherError: {
    type: String,
    default: '',
  },
})

const emit = defineEmits(['publish', 'unpublish', 'add-teacher', 'remove-teacher'])

const selectedTeacherId = ref('')

const availableTeachers = computed(() => {
  const addedIds = new Set(props.courseTeachers.map((teacher) => Number(teacher.id)))
  return props.allTeachers.filter((teacher) => !addedIds.has(Number(teacher.id)))
})

watch(availableTeachers, (teachers) => {
  selectedTeacherId.value = teachers[0]?.id || ''
}, { immediate: true })
</script>

<template>
  <section class="info-panel">
    <article class="info-card">
      <div class="section-heading">
        <div>
          <span class="kicker">Информация</span>
          <h1>{{ course.title }}</h1>
        </div>
        <button
          v-if="!course.isPublished"
          type="button"
          class="primary-button"
          :disabled="actionLoading"
          @click="emit('publish')"
        >
          Опубликовать
        </button>
        <button
          v-else
          type="button"
          class="secondary-button"
          :disabled="actionLoading"
          @click="emit('unpublish')"
        >
          Снять с публикации
        </button>
      </div>

      <p>{{ course.description || 'Описание не указано.' }}</p>

      <dl class="facts-grid">
        <div>
          <dt>Возраст</dt>
          <dd>{{ course.ageFrom }}-{{ course.ageTo }} лет</dd>
        </div>
        <div>
          <dt>Сложность</dt>
          <dd>{{ getDifficultyLabel(course.difficultyLevel) }}</dd>
        </div>
        <div>
          <dt>Статус</dt>
          <dd>{{ course.isPublished ? 'Опубликован' : 'Черновик' }}</dd>
        </div>
        <div>
          <dt>Дата публикации</dt>
          <dd>{{ formatFullDate(course.publishedAt) }}</dd>
        </div>
      </dl>
    </article>

    <article class="info-card">
      <div class="section-heading">
        <h2>Преподаватели курса</h2>
        <span>{{ courseTeachers.length }}</span>
      </div>

      <article v-if="!courseTeachers.length" class="empty-panel">
        Преподаватели не добавлены.
      </article>

      <div v-else class="teacher-list">
        <article v-for="teacher in courseTeachers" :key="teacher.id" class="teacher-row">
          <div>
            <strong>{{ teacher.name }} {{ teacher.surname }}</strong>
            <p v-if="teacher.email">{{ teacher.email }}</p>
          </div>
          <button
            type="button"
            class="secondary-button"
            :disabled="actionLoading || courseTeachers.length <= 1"
            @click="emit('remove-teacher', teacher)"
          >
            Удалить
          </button>
        </article>
      </div>

      <form class="add-teacher-form" @submit.prevent="emit('add-teacher', selectedTeacherId)">
        <label>
          <span>Добавить преподавателя</span>
          <select v-model="selectedTeacherId" :disabled="!availableTeachers.length">
            <option value="" disabled>Выберите преподавателя</option>
            <option v-for="teacher in availableTeachers" :key="teacher.id" :value="teacher.id">
              {{ teacher.name }} {{ teacher.surname }}
            </option>
          </select>
        </label>

        <button type="submit" class="primary-button" :disabled="actionLoading || !availableTeachers.length">
          Добавить
        </button>
      </form>

      <p v-if="!availableTeachers.length" class="muted">Все преподаватели уже добавлены к курсу.</p>
      <p v-if="teacherError" class="error-message">{{ teacherError }}</p>
    </article>
  </section>
</template>

<style scoped>
.info-panel,
.info-card,
.teacher-list {
  display: grid;
  gap: 16px;
}

.info-card,
.empty-panel {
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(28, 56, 52, 0.08);
}

.section-heading,
.teacher-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.teacher-row {
  padding: 14px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
}

.facts-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.add-teacher-form {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 10px;
  align-items: end;
}

label {
  display: grid;
  gap: 7px;
}

label span,
.kicker,
dt,
.muted,
p,
.section-heading span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h1,
h2,
dd,
strong {
  color: #172331;
}

select {
  width: 100%;
  height: 42px;
  padding: 0 11px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 42px;
  padding: 0 14px;
  border-radius: 8px;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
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

.error-message {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}

@media (max-width: 900px) {
  .facts-grid,
  .add-teacher-form {
    grid-template-columns: 1fr;
  }
}
</style>
