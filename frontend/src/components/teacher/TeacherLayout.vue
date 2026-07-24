<script setup>
import { computed } from 'vue'
import { RouterView } from 'vue-router'
import { useRoute } from 'vue-router'
import TeacherSidebar from './TeacherSidebar.vue'

const route = useRoute()
const isCourseWorkspace = computed(() => route.name === 'teacher-course')
</script>

<template>
  <div :class="['teacher-layout', { 'course-workspace-layout': isCourseWorkspace }]">
    <TeacherSidebar v-if="!isCourseWorkspace" />
    <section :class="['teacher-content', { 'course-workspace-content': isCourseWorkspace }]">
      <RouterView />
    </section>
  </div>
</template>

<style scoped>
.teacher-layout {
  display: flex;
  align-items: flex-start;
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
}

.teacher-content {
  flex: 1;
  min-width: 0;
  min-height: calc(100vh - 72px);
  padding: 32px;
}

.course-workspace-layout {
  display: block;
}

.course-workspace-content {
  min-height: calc(100vh - 72px);
  padding: 0;
}

@media (max-width: 900px) {
  .teacher-layout {
    display: block;
  }

  .teacher-content {
    padding: 22px;
  }
}
</style>
