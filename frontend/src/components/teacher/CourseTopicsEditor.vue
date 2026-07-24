<script setup>
const props = defineProps({
  topics: {
    type: Array,
    required: true,
  },
  allowEmpty: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits(['update:topics'])

function createTopic(orderIndex) {
  return {
    title: '',
    description: '',
    orderIndex,
    basePoints: 0,
    completionRule: 1,
    subtopics: [],
  }
}

function createSubtopic(orderIndex) {
  return {
    title: '',
    description: '',
    orderIndex,
    basePoints: 0,
    completionRule: 1,
  }
}

function cloneTopics() {
  return props.topics.map((topic) => ({
    ...topic,
    subtopics: (topic.subtopics || []).map((subtopic) => ({ ...subtopic })),
  }))
}

function updateTopics(nextTopics) {
  emit('update:topics', nextTopics)
}

function updateTopicField(topicIndex, field, value) {
  const nextTopics = cloneTopics()
  nextTopics[topicIndex][field] = value
  updateTopics(nextTopics)
}

function updateSubtopicField(topicIndex, subtopicIndex, field, value) {
  const nextTopics = cloneTopics()
  nextTopics[topicIndex].subtopics[subtopicIndex][field] = value
  updateTopics(nextTopics)
}

function addTopic() {
  const nextTopics = cloneTopics()
  nextTopics.push(createTopic(nextTopics.length + 1))
  updateTopics(nextTopics)
}

function removeTopic(topicIndex) {
  const nextTopics = cloneTopics()
  nextTopics.splice(topicIndex, 1)
  nextTopics.forEach((topic, index) => {
    topic.orderIndex = index + 1
  })
  updateTopics(nextTopics)
}

function addSubtopic(topicIndex) {
  const nextTopics = cloneTopics()
  const topic = nextTopics[topicIndex]
  topic.subtopics.push(createSubtopic(topic.subtopics.length + 1))
  updateTopics(nextTopics)
}

function removeSubtopic(topicIndex, subtopicIndex) {
  const nextTopics = cloneTopics()
  const topic = nextTopics[topicIndex]
  topic.subtopics.splice(subtopicIndex, 1)
  topic.subtopics.forEach((subtopic, index) => {
    subtopic.orderIndex = index + 1
  })
  updateTopics(nextTopics)
}
</script>

<template>
  <section class="topics-editor">
    <div class="section-heading">
      <button type="button" class="secondary-button" @click="addTopic">
        Добавить тему
      </button>
    </div>

    <div class="topic-list">
      <article v-for="(topic, topicIndex) in topics" :key="topicIndex" class="topic-card">
        <div class="topic-header">
          <div>
            <span class="course-label">Тема {{ topicIndex + 1 }}</span>
            <h3>{{ topic.title || 'Новая тема' }}</h3>
          </div>

          <button
            type="button"
            class="secondary-button"
            :disabled="topics.length === 1 && !allowEmpty"
            @click="removeTopic(topicIndex)"
          >
            Удалить тему
          </button>
        </div>

        <div class="course-form">
          <label>
            <span>Название темы</span>
            <input
              :value="topic.title"
              type="text"
              @input="updateTopicField(topicIndex, 'title', $event.target.value)"
            />
          </label>

          <label>
            <span>Описание темы</span>
            <textarea
              :value="topic.description"
              rows="3"
              @input="updateTopicField(topicIndex, 'description', $event.target.value)"
            ></textarea>
          </label>

          <div class="form-grid">
            <label>
              <span>Порядок</span>
              <input
                :value="topic.orderIndex"
                type="number"
                min="1"
                @input="updateTopicField(topicIndex, 'orderIndex', Number($event.target.value))"
              />
            </label>

            <label>
              <span>Баллы</span>
              <input
                :value="topic.basePoints"
                type="number"
                min="0"
                @input="updateTopicField(topicIndex, 'basePoints', Number($event.target.value))"
              />
            </label>

            <label>
              <span>Правило прохождения</span>
              <select
                :value="topic.completionRule ?? 1"
                @change="updateTopicField(topicIndex, 'completionRule', Number($event.target.value))"
              >
                <option :value="0">Вручную</option>
                <option :value="1">По посещаемости</option>
                <option :value="2">По домашнему заданию</option>
                <option :value="3">ДЗ и посещаемость</option>
              </select>
            </label>
          </div>
        </div>

        <div class="subtopic-section">
          <div class="subtopic-heading">
            <h4>Подтемы</h4>
            <button type="button" class="secondary-button" @click="addSubtopic(topicIndex)">
              Добавить подтему
            </button>
          </div>

          <p v-if="!topic.subtopics.length" class="muted">
            Подтем пока нет. Можно сохранить тему без подтем.
          </p>

          <div v-else class="subtopic-list">
            <article
              v-for="(subtopic, subtopicIndex) in topic.subtopics"
              :key="subtopicIndex"
              class="subtopic-card"
            >
              <div class="topic-header">
                <span class="course-label">
                  Подтема {{ topicIndex + 1 }}.{{ subtopicIndex + 1 }}
                </span>
                <button
                  type="button"
                  class="secondary-button"
                  @click="removeSubtopic(topicIndex, subtopicIndex)"
                >
                  Удалить подтему
                </button>
              </div>

              <div class="course-form">
                <label>
                  <span>Название подтемы</span>
                  <input
                    :value="subtopic.title"
                    type="text"
                    @input="updateSubtopicField(topicIndex, subtopicIndex, 'title', $event.target.value)"
                  />
                </label>

                <label>
                  <span>Описание подтемы</span>
                  <textarea
                    :value="subtopic.description"
                    rows="2"
                    @input="updateSubtopicField(topicIndex, subtopicIndex, 'description', $event.target.value)"
                  ></textarea>
                </label>

                <div class="form-grid">
                  <label>
                    <span>Порядок</span>
                    <input
                      :value="subtopic.orderIndex"
                      type="number"
                      min="1"
                      @input="updateSubtopicField(topicIndex, subtopicIndex, 'orderIndex', Number($event.target.value))"
                    />
                  </label>

                  <label>
                    <span>Баллы</span>
                    <input
                      :value="subtopic.basePoints"
                      type="number"
                      min="0"
                      @input="updateSubtopicField(topicIndex, subtopicIndex, 'basePoints', Number($event.target.value))"
                    />
                  </label>

                  <label>
                    <span>Правило прохождения</span>
                    <select
                      :value="subtopic.completionRule ?? 1"
                      @change="updateSubtopicField(topicIndex, subtopicIndex, 'completionRule', Number($event.target.value))"
                    >
                      <option :value="0">Вручную</option>
                      <option :value="1">По посещаемости</option>
                      <option :value="2">По домашнему заданию</option>
                      <option :value="3">ДЗ и посещаемость</option>
                    </select>
                  </label>
                </div>
              </div>
            </article>
          </div>
        </div>
      </article>
    </div>

    <p v-if="!topics.length" class="muted">
      Темы пока не добавлены.
    </p>
  </section>
</template>

<style scoped>
.topics-editor {
  display: grid;
  gap: 16px;
}

.section-heading,
.topic-header,
.subtopic-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
}

.kicker,
.course-label,
label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.course-label {
  color: #2f7c72;
}

h2,
h3,
h4 {
  color: #13202d;
}

.topic-list,
.subtopic-list,
.course-form,
.subtopic-section {
  display: grid;
  gap: 14px;
}

.topic-card,
.subtopic-card {
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
}

.topic-card {
  display: grid;
  gap: 16px;
  padding: 16px;
}

.subtopic-card {
  display: grid;
  gap: 14px;
  padding: 14px;
  background: #f8fbfa;
}

.muted {
  color: #607080;
}

label {
  display: grid;
  gap: 7px;
}

input,
textarea,
select {
  width: 100%;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

input {
  height: 42px;
  padding: 0 11px;
}

select {
  height: 42px;
  padding: 0 11px;
}

textarea {
  resize: vertical;
  min-height: 78px;
  padding: 10px 11px;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.secondary-button {
  height: 40px;
  padding: 0 14px;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font: inherit;
  font-weight: 750;
  cursor: pointer;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.58;
}

@media (max-width: 560px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
