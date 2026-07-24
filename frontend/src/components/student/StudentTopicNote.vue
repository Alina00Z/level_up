<script setup>
import { onMounted, ref, watch } from 'vue'
import { getMyTopicNote, saveMyTopicNote } from '../../api/studentsApi'

const props = defineProps({
  topicId: {
    type: [Number, String],
    required: true,
  },
})

const content = ref('')
const notes = ref('')
const understoodText = ref('')
const difficultText = ref('')
const loading = ref(false)
const saving = ref(false)
const message = ref('')
const error = ref('')

const emit = defineEmits(['saved'])

async function loadNote() {
  if (!props.topicId) return

  loading.value = true
  error.value = ''
  message.value = ''

  try {
    const note = await getMyTopicNote(props.topicId)
    content.value = note?.content || ''
    notes.value = note?.notes || note?.content || ''
    understoodText.value = note?.understoodText || ''
    difficultText.value = note?.difficultText || ''
  } catch (err) {
    content.value = ''
    notes.value = ''
    understoodText.value = ''
    difficultText.value = ''

    if (err.status === 404) {
      return
    }

    error.value = 'Не удалось загрузить тетрадь. Можно продолжить писать заметки и попробовать сохранить позже.'
  } finally {
    loading.value = false
  }
}

async function saveNote() {
  saving.value = true
  error.value = ''
  message.value = ''

  try {
    await saveMyTopicNote(props.topicId, {
      content: notes.value,
      notes: notes.value,
      understoodText: understoodText.value,
      difficultText: difficultText.value,
    })
    content.value = notes.value
    message.value = 'Сохранено.'
    emit('saved')
  } catch (err) {
    error.value = err.message || 'Не удалось сохранить тетрадь.'
  } finally {
    saving.value = false
  }
}

watch(() => props.topicId, loadNote)
onMounted(loadNote)
</script>

<template>
  <section class="note-panel">
    <div>
      <span class="section-label">Рабочая тетрадь</span>
    </div>

    <p v-if="loading" class="muted">Загрузка тетради...</p>
    <p v-if="error" class="error-message">{{ error }}</p>

    <template v-if="!loading">
      <p v-if="!notes && !understoodText && !difficultText" class="empty-hint">
        Начните вести рабочую тетрадь по этой теме.
      </p>

      <label>
        <span>Мои заметки</span>
        <textarea
          v-model="notes"
          rows="7"
          placeholder="Краткий конспект, вопросы и важные мысли."
        ></textarea>
      </label>

      <label>
        <span>Что я понял</span>
        <textarea
          v-model="understoodText"
          rows="5"
          placeholder="Запишите главные идеи, которые стали понятны."
        ></textarea>
      </label>

      <label>
        <span>Что было сложно</span>
        <textarea
          v-model="difficultText"
          rows="5"
          placeholder="Что хочется повторить или спросить у преподавателя."
        ></textarea>
      </label>
      <button type="button" class="primary-button" :disabled="saving" @click="saveNote">
        {{ saving ? 'Сохранение...' : 'Сохранить заметки' }}
      </button>
      <p v-if="message" class="success-message">{{ message }}</p>
    </template>
  </section>
</template>

<style scoped>
.note-panel {
  display: grid;
  gap: 14px;
  padding: 18px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.section-label,
.muted,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

label {
  display: grid;
  gap: 7px;
}

h3 {
  color: #172331;
}

textarea {
  width: 100%;
  min-height: 280px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  padding: 12px;
  resize: vertical;
  color: #172331;
  font: inherit;
  line-height: 1.55;
}

.empty-hint {
  margin: 0;
  padding: 12px;
  border-radius: 8px;
  background: #f3f7f5;
  color: #334155;
  font-size: 14px;
  font-weight: 800;
  line-height: 1.45;
}

.primary-button {
  width: fit-content;
  min-height: 42px;
  padding: 0 14px;
  border: 0;
  border-radius: 8px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.primary-button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.success-message {
  color: #227047;
  font-weight: 850;
}

.error-message {
  padding: 10px 12px;
  margin: 0;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-weight: 750;
}
</style>
