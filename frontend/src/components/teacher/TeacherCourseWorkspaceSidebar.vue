<script setup>
import { computed, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { getGroupStatusLabel } from '../../utils/statusLabels'

const emit = defineEmits([
  'select-view',
  'select-topic',
  'add-topic',
  'add-subtopic',
  'add-roadmap-section',
  'save-roadmap-section',
  'delete-roadmap-section',
])

const props = defineProps({
  course: {
    type: Object,
    default: null,
  },
  topics: {
    type: Array,
    default: () => [],
  },
  roadmapSections: {
    type: Array,
    default: () => [],
  },
  groups: {
    type: Array,
    default: () => [],
  },
  selectedView: {
    type: String,
    default: 'content',
  },
  selectedTopicId: {
    type: [Number, String],
    default: '',
  },
})

const openSections = ref({
  content: true,
  groups: false,
})

function toggleSection(section) {
  openSections.value[section] = !openSections.value[section]

  if (section === 'content') {
    emit('select-view', section)
  }
}

function selectPlainSection(section) {
  emit('select-view', section)
}

function isSelected(topicId, selectedTopicId) {
  return String(topicId) === String(selectedTopicId)
}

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

  const unsectioned = props.topics.filter((topic) => !topic.roadmapSectionId)

  return [
    ...sections,
    ...(unsectioned.length
      ? [{ section: { id: 'none', title: 'Без раздела', icon: '•' }, topics: unsectioned }]
      : []),
  ]
})
</script>

<template>
  <aside class="course-workspace-sidebar">
    <RouterLink class="back-link" to="/teacher/courses">Назад к курсам</RouterLink>

    <div class="sidebar-heading">
      <span>Курс</span>
      <strong>{{ course?.title || 'Курс' }}</strong>
    </div>

    <section class="sidebar-section">
      <button
        type="button"
        :class="['section-toggle', { active: selectedView === 'info' }]"
        @click="selectPlainSection('info')"
      >
        <span>Информация</span>
      </button>
    </section>

    <section class="sidebar-section">
      <button
        type="button"
        :class="['section-toggle', { active: selectedView === 'groups' }]"
        @click="toggleSection('groups')"
      >
        <span>Группы</span>
        <span>{{ openSections.groups ? '−' : '+' }}</span>
      </button>

      <div v-if="openSections.groups" class="section-body">
        <RouterLink
          class="icon-button create-group-button"
          :to="`/teacher/groups/create?courseId=${course?.id}`"
          title="Создать группу"
          aria-label="Создать группу"
        >
          +
        </RouterLink>

        <article v-if="!groups.length" class="empty-state">
          Группы пока не созданы.
        </article>

        <div v-else class="group-list">
          <RouterLink
            v-for="group in groups"
            :key="group.id"
            class="group-link"
            :to="`/teacher/groups/${group.id}`"
          >
            <strong>{{ group.name }}</strong>
            <span>{{ getGroupStatusLabel(group.status) }}</span>
          </RouterLink>
        </div>
      </div>
    </section>

    <section class="sidebar-section">
      <button
        type="button"
        :class="['section-toggle', { active: selectedView === 'content' }]"
        @click="toggleSection('content')"
      >
        <span>Содержание</span>
        <span>{{ openSections.content ? '−' : '+' }}</span>
      </button>

      <div v-if="openSections.content" class="section-body content-body">
        <div class="content-actions">
          <button type="button" class="primary-button" @click="emit('add-topic')">
            Добавить тему
          </button>
          <button
            type="button"
            class="icon-button"
            title="Добавить этап roadmap"
            aria-label="Добавить этап roadmap"
            @click="emit('add-roadmap-section')"
          >
            +
          </button>
        </div>

        <article v-if="!topics.length" class="empty-state">
          Темы пока не добавлены.
        </article>

        <div v-else class="topic-tree">
          <section v-for="group in roadmapGroups" :key="group.section.id" class="roadmap-stage">
            <div class="roadmap-stage-heading">
              <span class="stage-icon">{{ group.section.icon || '•' }}</span>
              <div v-if="group.section.id !== 'none'" class="stage-edit">
                <input v-model="group.section.title" type="text" @change="emit('save-roadmap-section', group.section)" />
                <small>{{ group.section.description || 'Этап курса' }}</small>
              </div>
              <div v-else>
                <strong>{{ group.section.title }}</strong>
              </div>
              <button
                v-if="group.section.id !== 'none'"
                type="button"
                class="stage-delete"
                title="Удалить этап"
                aria-label="Удалить этап"
                @click="emit('delete-roadmap-section', group.section)"
              >
                ×
              </button>
            </div>

            <div v-for="topic in group.topics" :key="topic.id" class="topic-group">
              <div class="topic-row">
                <button
                  type="button"
                  :class="['topic-link', { active: isSelected(topic.id, selectedTopicId) }]"
                  @click="emit('select-topic', topic.id)"
                >
                  <span class="topic-dot"></span>
                  <span>{{ topic.title }}</span>
                </button>

                <button
                  type="button"
                  class="icon-button"
                  title="Добавить подтему"
                  aria-label="Добавить подтему"
                  @click="emit('add-subtopic', topic)"
                >
                  +
                </button>
              </div>

              <div v-if="topic.subtopics?.length" class="subtopic-list">
                <button
                  v-for="subtopic in topic.subtopics"
                  :key="subtopic.id"
                  type="button"
                  :class="['topic-link', 'subtopic-link', { active: isSelected(subtopic.id, selectedTopicId) }]"
                  @click="emit('select-topic', subtopic.id)"
                >
                  <span class="topic-dot"></span>
                  <span>{{ subtopic.title }}</span>
                </button>
              </div>
            </div>
          </section>
        </div>
      </div>
    </section>
  </aside>
</template>

<style scoped>
.course-workspace-sidebar {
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

.back-link,
.primary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  border-radius: 8px;
  font-weight: 850;
  text-decoration: none;
}

.back-link {
  width: fit-content;
  padding: 0 12px;
  background: #eef6f4;
  color: #245c55;
}

.primary-button {
  width: 100%;
  border: 0;
  padding: 0 12px;
  background: #245c55;
  color: #ffffff;
  font: inherit;
  cursor: pointer;
}

.sidebar-heading {
  display: grid;
  gap: 5px;
  padding: 0 4px;
}

.sidebar-heading span,
.empty-state,
.group-link span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.sidebar-heading strong {
  color: #172331;
  font-size: 20px;
  font-weight: 900;
}

.sidebar-section,
.section-body,
.topic-tree,
.roadmap-stage,
.topic-group,
.topic-row,
.subtopic-list,
.group-list {
  display: grid;
  gap: 8px;
}

.content-actions {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 34px;
  gap: 8px;
}

.roadmap-stage {
  gap: 10px;
  padding: 10px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #fbfdfc;
}

.roadmap-stage-heading {
  display: grid;
  grid-template-columns: 28px minmax(0, 1fr) 28px;
  align-items: center;
  gap: 8px;
}

.stage-icon {
  display: grid;
  width: 28px;
  height: 28px;
  place-items: center;
  border-radius: 8px;
  background: #eef6f4;
  color: #245c55;
  font-weight: 900;
}

.stage-edit {
  display: grid;
  gap: 2px;
}

.stage-edit input {
  width: 100%;
  min-height: 30px;
  border: 0;
  background: transparent;
  color: #172331;
  font: inherit;
  font-weight: 900;
}

.stage-edit small {
  color: #607080;
  font-size: 12px;
  font-weight: 800;
}

.stage-delete {
  width: 28px;
  height: 28px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: #9aa7b4;
  font-size: 18px;
  font-weight: 900;
  cursor: pointer;
}

.stage-delete:hover {
  background: #ffe7e4;
  color: #a33a2f;
}

.topic-row {
  grid-template-columns: minmax(0, 1fr) 34px;
  align-items: center;
  gap: 8px;
}

.content-body {
  min-height: 0;
}

.topic-tree {
  max-height: calc(100vh - 360px);
  overflow-y: auto;
  padding-right: 2px;
}

.section-toggle {
  display: flex;
  align-items: center;
  justify-content: space-between;
  min-height: 42px;
  width: 100%;
  border: 0;
  border-radius: 8px;
  padding: 0 12px;
  background: #f3f7f5;
  color: #172331;
  font: inherit;
  font-weight: 900;
  cursor: pointer;
}

.section-toggle.active {
  background: #245c55;
  color: #ffffff;
}

.topic-link {
  display: grid;
  grid-template-columns: 12px minmax(0, 1fr);
  align-items: center;
  gap: 9px;
  width: 100%;
  min-height: 40px;
  padding: 8px 10px;
  border: 1px solid transparent;
  border-radius: 8px;
  background: transparent;
  color: #51606e;
  font: inherit;
  font-weight: 850;
  text-align: left;
  cursor: pointer;
}

.topic-link span:last-child {
  min-width: 0;
  overflow-wrap: anywhere;
  white-space: normal;
}

.topic-link.active {
  border-color: #245c55;
  background: #eef8f6;
  color: #172331;
}

.topic-dot {
  width: 9px;
  height: 9px;
  border-radius: 999px;
  background: #c9d6d1;
}

.topic-link.active .topic-dot {
  background: #245c55;
}

.subtopic-list {
  padding-left: 18px;
}

.icon-button {
  display: inline-grid;
  width: 34px;
  height: 34px;
  place-items: center;
  border: 1px solid #d6e2dd;
  border-radius: 8px;
  background: #ffffff;
  color: #245c55;
  font: inherit;
  font-size: 20px;
  font-weight: 900;
  line-height: 1;
  text-decoration: none;
  cursor: pointer;
}

.icon-button:hover {
  border-color: #245c55;
  background: #eef8f6;
}

.create-group-button {
  justify-self: start;
}

.group-link {
  display: grid;
  gap: 3px;
  padding: 10px;
  border-radius: 8px;
  color: #172331;
  text-decoration: none;
}

.group-link:hover {
  background: #eef8f6;
}

@media (max-width: 900px) {
  .course-workspace-sidebar {
    position: static;
    width: auto;
    height: auto;
    max-height: none;
    border-right: 0;
    border-bottom: 1px solid #dce6e2;
  }

  .topic-tree {
    max-height: none;
  }
}
</style>
