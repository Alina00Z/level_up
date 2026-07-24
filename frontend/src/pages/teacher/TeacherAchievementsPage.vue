<script setup>
import { computed, onMounted, ref } from 'vue'
import {
  activateAchievement,
  createAchievement,
  deactivateAchievement,
  deleteAchievement,
  getAchievements,
  updateAchievement,
} from '../../api/achievementsApi'
import AchievementIcon from '../../components/common/AchievementIcon.vue'
import { getMyCourses } from '../../api/coursesApi'
import { getAchievementConditionTypeLabel, normalizeAchievementConditionType } from '../../utils/statusLabels'
import { achievementIconOptions } from '../../utils/achievementIcons'

const achievements = ref([])
const courses = ref([])
const loading = ref(false)
const saving = ref(false)
const error = ref('')
const success = ref('')
const editingId = ref(null)

const conditionOptions = [
  { value: 1, label: 'Баллы' },
  { value: 2, label: 'Посещаемость' },
  { value: 3, label: 'Домашние задания' },
  { value: 4, label: 'Пройденные темы' },
  { value: 5, label: 'Завершение курса' },
  { value: 6, label: 'Идеальная посещаемость' },
]

const form = ref({
  title: '',
  description: '',
  icon: 'trophy',
  isManual: false,
  conditionType: 1,
  requiredValue: 1,
  courseId: '',
  isActive: true,
})

const sortedAchievements = computed(() =>
  [...achievements.value].sort((first, second) => Number(first.id) - Number(second.id))
)

function resetForm() {
  editingId.value = null
  form.value = {
    title: '',
    description: '',
    icon: 'trophy',
    isManual: false,
    conditionType: 1,
    requiredValue: 1,
    courseId: '',
    isActive: true,
  }
  success.value = ''
  error.value = ''
}

function startEdit(achievement) {
  editingId.value = achievement.id
  form.value = {
    title: achievement.title || '',
    description: achievement.description || '',
    icon: achievement.icon || 'trophy',
    isManual: Boolean(achievement.isManual),
    conditionType: Number(achievement.conditionType ?? 1),
    requiredValue: Number(achievement.requiredValue || 1),
    courseId: achievement.courseId ? String(achievement.courseId) : '',
    isActive: Boolean(achievement.isActive),
  }
  success.value = ''
  error.value = ''
}

function buildPayload() {
  return {
    title: form.value.title.trim(),
    description: form.value.description.trim(),
    icon: form.value.icon,
    isManual: form.value.isManual,
    conditionType: form.value.isManual ? null : Number(form.value.conditionType),
    requiredValue: form.value.isManual ? null : Math.max(1, Number(form.value.requiredValue || 1)),
    courseId: form.value.courseId ? Number(form.value.courseId) : null,
    isActive: form.value.isActive,
  }
}

function getCourseTitle(achievement) {
  if (achievement.course?.title) return achievement.course.title

  const course = courses.value.find((item) => Number(item.id) === Number(achievement.courseId))
  return course?.title || 'Глобальное достижение'
}

function getConditionLabel(achievement) {
  if (achievement.isManual) return 'Ручная выдача'

  return getAchievementConditionTypeLabel(
    achievement.conditionTypeName || normalizeAchievementConditionType(achievement.conditionType)
  )
}

function selectIcon(iconKey) {
  form.value.icon = iconKey
}

async function loadData() {
  loading.value = true
  error.value = ''

  try {
    const [achievementsResult, coursesResult] = await Promise.all([
      getAchievements(),
      getMyCourses(),
    ])

    achievements.value = achievementsResult || []
    courses.value = coursesResult || []
  } catch (err) {
    error.value = err.message || 'Не удалось загрузить достижения.'
  } finally {
    loading.value = false
  }
}

async function saveAchievement() {
  if (!form.value.title.trim()) {
    error.value = 'Название достижения обязательно.'
    return
  }

  if (!form.value.description.trim()) {
    error.value = 'Описание достижения обязательно.'
    return
  }

  if (!form.value.icon) {
    error.value = 'Выберите иконку достижения.'
    return
  }

  saving.value = true
  error.value = ''
  success.value = ''

  try {
    const payload = buildPayload()

    if (editingId.value) {
      await updateAchievement(editingId.value, payload)
      success.value = 'Достижение обновлено.'
    } else {
      await createAchievement(payload)
      success.value = 'Достижение создано.'
    }

    resetForm()
    await loadData()
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить достижение.'
  } finally {
    saving.value = false
  }
}

async function toggleAchievement(achievement) {
  error.value = ''
  success.value = ''

  try {
    if (achievement.isActive) {
      await deactivateAchievement(achievement.id)
      success.value = 'Достижение деактивировано.'
    } else {
      await activateAchievement(achievement.id)
      success.value = 'Достижение активировано.'
    }

    await loadData()
  } catch (err) {
    error.value = err.message || 'Не удалось изменить статус достижения.'
  }
}

async function removeAchievement(achievement) {
  const confirmed = window.confirm(`Удалить достижение "${achievement.title}"?`)

  if (!confirmed) return

  error.value = ''
  success.value = ''

  try {
    await deleteAchievement(achievement.id)
    success.value = 'Достижение удалено или деактивировано.'
    await loadData()
  } catch (err) {
    error.value = err.message || 'Не удалось удалить достижение.'
  }
}

onMounted(loadData)
</script>

<template>
  <main class="teacher-achievements-page">
    <section class="page-toolbar">
      <div>
        <span class="eyebrow">Геймификация</span>
        <h1>Достижения</h1>
      </div>
      <button v-if="editingId" class="secondary-button" type="button" @click="resetForm">
        Отменить редактирование
      </button>
    </section>

    <p v-if="loading" class="muted">Загрузка достижений...</p>
    <p v-if="error" class="error-message">{{ error }}</p>
    <p v-if="success" class="success-message">{{ success }}</p>

    <section class="achievements-grid">
      <form class="achievement-form" @submit.prevent="saveAchievement">
        <div class="form-heading">
          <h2>{{ editingId ? 'Редактирование достижения' : 'Создание достижения' }}</h2>
          <p>Достижения могут быть глобальными или привязанными к конкретному курсу.</p>
        </div>

        <label>
          Название
          <input v-model="form.title" type="text" placeholder="Например: 100 баллов" required />
        </label>

        <label>
          Описание
          <textarea
            v-model="form.description"
            rows="4"
            placeholder="За что ученик получает это достижение"
            required
          />
        </label>

        <div class="icon-picker">
          <span>Иконка</span>
          <div class="icon-grid" role="listbox" aria-label="Иконка достижения">
            <button
              v-for="iconOption in achievementIconOptions"
              :key="iconOption.key"
              type="button"
              :class="{ selected: form.icon === iconOption.key }"
              :title="iconOption.label"
              @click="selectIcon(iconOption.key)"
            >
              <AchievementIcon :icon="iconOption.key" />
            </button>
          </div>
        </div>

        <fieldset class="segmented-field">
          <legend>Тип выдачи</legend>
          <label :class="{ selected: !form.isManual }">
            <input v-model="form.isManual" type="radio" :value="false" />
            Автоматическое
          </label>
          <label :class="{ selected: form.isManual }">
            <input v-model="form.isManual" type="radio" :value="true" />
            Ручное
          </label>
        </fieldset>

        <template v-if="!form.isManual">
          <label>
            Условие
            <select v-model.number="form.conditionType">
              <option v-for="option in conditionOptions" :key="option.value" :value="option.value">
                {{ option.label }}
              </option>
            </select>
          </label>

          <label>
            Значение
            <input v-model.number="form.requiredValue" type="number" min="1" />
          </label>
        </template>

        <label>
          Курс
          <select v-model="form.courseId">
            <option value="">Глобальное достижение</option>
            <option v-for="course in courses" :key="course.id" :value="String(course.id)">
              {{ course.title }}
            </option>
          </select>
        </label>

        <label class="checkbox-row">
          <input v-model="form.isActive" type="checkbox" />
          Активно и может выдаваться автоматически
        </label>

        <button class="primary-button" type="submit" :disabled="saving">
          {{ saving ? 'Сохранение...' : editingId ? 'Сохранить изменения' : 'Создать достижение' }}
        </button>
      </form>

      <section class="achievement-list">
        <article v-if="!loading && !sortedAchievements.length" class="empty-state">
          <strong>Достижений пока нет</strong>
          <p>Создайте первое достижение, чтобы ученики получали награды за прогресс.</p>
        </article>

        <article
          v-for="achievement in sortedAchievements"
          :key="achievement.id"
          class="achievement-card"
        >
          <div class="achievement-icon" aria-hidden="true">
            <AchievementIcon :icon="achievement.icon" />
          </div>

          <div class="achievement-content">
            <div class="card-heading">
              <div>
                <h2>{{ achievement.title }}</h2>
                <p>{{ achievement.description }}</p>
              </div>
              <span :class="['status-pill', achievement.isActive ? 'active' : 'inactive']">
                {{ achievement.isActive ? 'Активно' : 'Выключено' }}
              </span>
            </div>

            <dl class="meta-grid">
              <div>
                <dt>Тип</dt>
                <dd>{{ getConditionLabel(achievement) }}</dd>
              </div>
              <div v-if="!achievement.isManual">
                <dt>Значение</dt>
                <dd>{{ achievement.requiredValue }}</dd>
              </div>
              <div>
                <dt>Курс</dt>
                <dd>{{ getCourseTitle(achievement) }}</dd>
              </div>
            </dl>

            <div class="card-actions">
              <button class="secondary-button" type="button" @click="startEdit(achievement)">
                Редактировать
              </button>
              <button class="secondary-button" type="button" @click="toggleAchievement(achievement)">
                {{ achievement.isActive ? 'Деактивировать' : 'Активировать' }}
              </button>
              <button class="danger-button" type="button" @click="removeAchievement(achievement)">
                Удалить
              </button>
            </div>
          </div>
        </article>
      </section>
    </section>
  </main>
</template>

<style scoped>
.teacher-achievements-page {
  display: grid;
  gap: 18px;
}

.page-toolbar,
.card-heading,
.card-actions,
.form-row {
  display: flex;
  gap: 12px;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
}

.eyebrow {
  color: #607080;
  font-size: 13px;
  font-weight: 850;
}

h1,
h2,
p {
  margin: 0;
}

h1 {
  color: #172331;
  font-size: 30px;
  font-weight: 900;
}

h2 {
  color: #172331;
  font-size: 18px;
  font-weight: 900;
}

.achievements-grid {
  display: grid;
  grid-template-columns: minmax(280px, 380px) minmax(0, 1fr);
  gap: 18px;
  align-items: start;
}

.achievement-form,
.achievement-card,
.empty-state {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 18px 44px rgba(28, 56, 52, 0.08);
}

.achievement-form {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.form-heading {
  display: grid;
  gap: 6px;
}

.form-heading p,
.achievement-content p,
.muted,
.empty-state p {
  color: #607080;
  line-height: 1.55;
}

label {
  display: grid;
  gap: 7px;
  color: #2c3b48;
  font-size: 14px;
  font-weight: 850;
}

.icon-picker {
  display: grid;
  gap: 9px;
  color: #2c3b48;
  font-size: 14px;
  font-weight: 850;
}

.icon-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 8px;
}

.icon-grid button {
  width: 100%;
  aspect-ratio: 1;
  display: grid;
  place-items: center;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #fbfdfc;
  color: #245c55;
  font-size: 22px;
  cursor: pointer;
}

.icon-grid button.selected {
  border-color: #245c55;
  background: #e7f3f1;
  box-shadow: 0 0 0 3px rgba(36, 92, 85, 0.12);
}

.segmented-field {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  margin: 0;
  border: 0;
  padding: 0;
}

.segmented-field legend {
  grid-column: 1 / -1;
  color: #2c3b48;
  font-size: 14px;
  font-weight: 850;
}

.segmented-field label {
  min-height: 42px;
  display: flex;
  align-items: center;
  justify-content: center;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #fbfdfc;
  color: #607080;
  font-weight: 900;
  cursor: pointer;
}

.segmented-field label.selected {
  border-color: #245c55;
  background: #245c55;
  color: #ffffff;
}

.segmented-field input {
  position: absolute;
  inline-size: 1px;
  block-size: 1px;
  opacity: 0;
}

input,
select,
textarea {
  width: 100%;
  min-height: 42px;
  border: 1px solid #cfdcd8;
  border-radius: 8px;
  padding: 10px 12px;
  background: #fbfdfc;
  color: #172331;
  font: inherit;
}

textarea {
  resize: vertical;
}

.form-row label {
  flex: 1 1 140px;
}

.checkbox-row {
  grid-template-columns: auto 1fr;
  align-items: center;
}

.checkbox-row input {
  width: 18px;
  min-height: 18px;
}

.achievement-list {
  display: grid;
  gap: 12px;
}

.achievement-card {
  display: grid;
  grid-template-columns: 58px minmax(0, 1fr);
  gap: 14px;
  padding: 16px;
}

.achievement-icon {
  width: 58px;
  height: 58px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #e7f3f1;
  color: #245c55;
  font-size: 24px;
  font-weight: 900;
}

.achievement-content {
  display: grid;
  gap: 14px;
}

.status-pill {
  display: inline-flex;
  align-items: center;
  min-height: 28px;
  border-radius: 999px;
  padding: 0 10px;
  font-size: 12px;
  font-weight: 900;
}

.status-pill.active {
  background: #e4f6ec;
  color: #176c3a;
}

.status-pill.inactive {
  background: #eef1f4;
  color: #5b6470;
}

.meta-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
  margin: 0;
}

dt {
  color: #607080;
  font-size: 12px;
  font-weight: 850;
}

dd {
  margin: 4px 0 0;
  color: #172331;
  font-weight: 850;
}

.primary-button,
.secondary-button,
.danger-button {
  min-height: 40px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  font-weight: 900;
  cursor: pointer;
}

.primary-button {
  background: #245c55;
  color: #ffffff;
}

.secondary-button {
  background: #eef5f3;
  color: #245c55;
}

.danger-button {
  background: #fff0ee;
  color: #b13b2e;
}

.primary-button:disabled {
  cursor: wait;
  opacity: 0.7;
}

.error-message,
.success-message {
  margin: 0;
  border-radius: 8px;
  padding: 12px 14px;
  font-weight: 850;
}

.error-message {
  background: #fff0ee;
  color: #b13b2e;
}

.success-message {
  background: #e4f6ec;
  color: #176c3a;
}

.empty-state {
  display: grid;
  gap: 6px;
  padding: 18px;
  color: #172331;
}

@media (max-width: 980px) {
  .achievements-grid {
    grid-template-columns: 1fr;
  }

  .meta-grid {
    grid-template-columns: 1fr;
  }
}
</style>
