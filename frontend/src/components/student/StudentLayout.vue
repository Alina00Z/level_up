<script setup>
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { RouterView } from 'vue-router'
import StudentSidebar from './StudentSidebar.vue'

const route = useRoute()
const isCourseWorkspace = computed(() => route.name === 'student-course-workspace')
</script>

<template>
  <div :class="['student-layout', { 'course-workspace-layout': isCourseWorkspace }]">
    <StudentSidebar v-if="!isCourseWorkspace" />
    <section :class="['student-content', { 'course-workspace-content': isCourseWorkspace }]">
      <RouterView />
    </section>
  </div>
</template>

<style scoped>
.student-layout {
  display: flex;
  align-items: flex-start;
  min-height: calc(100vh - 72px);
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
}

.student-content {
  flex: 1;
  min-width: 0;
  min-height: calc(100vh - 72px);
  padding: 32px;
}

.course-workspace-content {
  min-height: calc(100vh - 72px);
  padding: 0;
}

@media (max-width: 900px) {
  .student-layout {
    display: block;
  }

  .student-content {
    padding: 22px;
  }
}
</style>
