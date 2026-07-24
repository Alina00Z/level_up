<script setup>
import { ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import LoginForm from '../../components/auth/LoginForm.vue'
import { loginStudent, loginTeacher, setCurrentUser } from '../../api/authApi'

const router = useRouter()
const route = useRoute()

const loading = ref(false)
const error = ref(route.query.reason === 'expired' ? 'Сессия истекла, войдите снова.' : '')

const form = ref({
  phone: '',
  password: '',
  role: 'student',
  remember: true,
})

function getDashboardPath(user) {
  return user.role === 'Teacher' ? '/teacher/calendar' : '/student'
}

async function signIn() {
  error.value = ''

  if (!form.value.phone.trim() || !form.value.password.trim()) {
    error.value = 'Введите телефон и пароль.'
    return
  }

  loading.value = true

  try {
    const payload = {
      phone: form.value.phone.trim(),
      password: form.value.password,
    }

    const user = form.value.role === 'student'
      ? await loginStudent(payload)
      : await loginTeacher(payload)

    setCurrentUser(user, form.value.remember)
    router.push(getDashboardPath(user))
  } catch (err) {
    error.value = err.message || 'Ошибка входа.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <main class="auth-page">
    <section class="auth-panel">
      <div class="auth-brand">
        <span class="brand-mark" aria-hidden="true">LU</span>
        <div>
          <p>Level Up</p>
          <h1>Вход в профиль</h1>
        </div>
      </div>

      <LoginForm
        v-model:role="form.role"
        v-model:phone="form.phone"
        v-model:password="form.password"
        v-model:remember="form.remember"
        :error="error"
        :loading="loading"
        @submit="signIn"
      />
    </section>
  </main>
</template>

<style scoped>
.auth-page {
  min-height: calc(100vh - 72px);
  display: grid;
  place-items: center;
  padding: 24px;
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 48%, #f9faf8 100%);
  color: #1d2733;
}

.auth-panel {
  width: min(440px, 100%);
  padding: 28px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.92);
  box-shadow: 0 18px 42px rgba(28, 56, 52, 0.14);
}

.auth-brand {
  display: flex;
  align-items: center;
  gap: 14px;
  margin-bottom: 24px;
}

.brand-mark {
  display: grid;
  width: 54px;
  height: 54px;
  place-items: center;
  border-radius: 16px;
  background: linear-gradient(145deg, #2f7c72, #f4b942);
  color: #ffffff;
  font-weight: 850;
}

.auth-brand p {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

.auth-brand h1 {
  margin: 0;
  color: #13202d;
  font-size: 28px;
}
</style>
