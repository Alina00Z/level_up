<script setup>
import { onMounted, onUnmounted, ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { clearCurrentUser, getCurrentUser, onAuthChanged } from '../../api/authApi'

const router = useRouter()
const currentUser = ref(getCurrentUser())
let removeAuthListener = null

function getRoleLabel(role) {
  return role === 'Teacher' ? 'Преподаватель' : 'Ученик'
}

function signOut() {
  clearCurrentUser()
  currentUser.value = null
  router.push('/')
}

onMounted(() => {
  removeAuthListener = onAuthChanged((user) => {
    currentUser.value = user
  })
})

onUnmounted(() => {
  removeAuthListener?.()
})
</script>

<template>
  <header class="app-header">
    <RouterLink class="brand-link" to="/">
      <span class="brand-mark" aria-hidden="true">LU</span>
      <strong>Level Up</strong>
    </RouterLink>

    <nav class="nav-links" aria-label="Главная навигация">
      <RouterLink to="/">Курсы</RouterLink>
      <RouterLink v-if="currentUser?.role === 'Teacher'" to="/teacher/calendar">Кабинет</RouterLink>
      <RouterLink v-if="currentUser?.role === 'Student'" to="/student">Кабинет</RouterLink>
    </nav>

    <div class="header-actions">
      <template v-if="currentUser?.token">
        <span class="user-chip">
          {{ currentUser.name }} {{ currentUser.surname }}
          <small>{{ getRoleLabel(currentUser.role) }}</small>
        </span>
        <button type="button" class="secondary-button" @click="signOut">Выйти</button>
      </template>

      <template v-else>
        <RouterLink class="secondary-button" to="/login">Войти</RouterLink>
        <RouterLink class="primary-button" to="/register">Регистрация</RouterLink>
      </template>
    </div>
  </header>
</template>

<style scoped>
.app-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 18px;
  min-height: 72px;
  padding: 16px 32px;
  border-bottom: 1px solid #dce6e2;
  background: rgba(255, 255, 255, 0.88);
  color: #1d2733;
}

.brand-link,
.nav-links,
.header-actions {
  display: flex;
  align-items: center;
  gap: 12px;
}

.brand-link {
  color: #13202d;
  text-decoration: none;
}

.brand-mark {
  display: grid;
  width: 42px;
  height: 42px;
  place-items: center;
  border-radius: 12px;
  background: linear-gradient(145deg, #2f7c72, #f4b942);
  color: #ffffff;
  font-weight: 850;
}

.nav-links a {
  color: #51606e;
  font-weight: 750;
  text-decoration: none;
}

.nav-links a.router-link-active {
  color: #245c55;
}

.user-chip {
  display: grid;
  gap: 1px;
  color: #344251;
  font-size: 14px;
  font-weight: 750;
}

.user-chip small {
  color: #607080;
  font-size: 12px;
  font-weight: 750;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 40px;
  padding: 0 14px;
  border-radius: 8px;
  font-weight: 750;
  text-decoration: none;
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

@media (max-width: 760px) {
  .app-header {
    align-items: flex-start;
    flex-direction: column;
    padding: 14px 18px;
  }

  .header-actions {
    flex-wrap: wrap;
  }
}
</style>
