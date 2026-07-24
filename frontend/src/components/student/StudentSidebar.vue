<script setup>
import { RouterLink } from 'vue-router'
</script>

<template>
  <aside class="student-sidebar">
    <div class="sidebar-heading">
      <span>Level Up</span>
      <strong>Ученик</strong>
    </div>

    <nav class="sidebar-nav" aria-label="Навигация ученика">
      <RouterLink to="/student">Главная</RouterLink>
      <RouterLink to="/student/calendar">Календарь</RouterLink>
      <RouterLink to="/student/courses">Курсы</RouterLink>
      <RouterLink to="/student/activity">История активности</RouterLink>
    </nav>
  </aside>
</template>

<style scoped>
.student-sidebar {
  position: sticky;
  top: 0;
  z-index: 15;
  display: grid;
  align-content: start;
  flex: 0 0 248px;
  width: 248px;
  height: 100vh;
  padding: 24px 18px;
  overflow-y: auto;
  border-right: 1px solid #dce6e2;
  background: #ffffff;
  box-shadow: 10px 0 28px rgba(28, 56, 52, 0.06);
}

.sidebar-heading {
  display: grid;
  gap: 4px;
  padding: 0 10px 20px;
}

.sidebar-heading span {
  color: #607080;
  font-size: 13px;
  font-weight: 850;
}

.sidebar-heading strong {
  color: #172331;
  font-size: 20px;
  font-weight: 900;
}

.sidebar-nav {
  display: grid;
  gap: 8px;
}

.sidebar-nav a {
  min-height: 44px;
  display: flex;
  align-items: center;
  padding: 0 12px;
  border-radius: 8px;
  color: #51606e;
  font-weight: 850;
  text-decoration: none;
}

.sidebar-nav a.router-link-exact-active {
  background: #245c55;
  color: #ffffff;
}

@media (max-width: 900px) {
  .student-sidebar {
    position: static;
    height: auto;
    width: auto;
    border-right: 0;
    border-bottom: 1px solid #dce6e2;
  }

  .sidebar-nav {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }
}
</style>
