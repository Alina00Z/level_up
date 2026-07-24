<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import RegisterForm from '../../components/auth/RegisterForm.vue'
import { registerStudent, registerTeacher, setCurrentUser } from '../../api/authApi'

const router = useRouter()
const loading = ref(false)
const error = ref('')

const form = ref({
  name: '',
  surname: '',
  birthDate: '',
  email: '',
  phone: '',
  password: '',
  role: 'student',
})

function getDashboardPath(user) {
  return user.role === 'Teacher' ? '/teacher/calendar' : '/student'
}

async function registerAccount() {
  error.value = ''

  if (!form.value.name.trim() || !form.value.surname.trim() || !form.value.phone.trim() || !form.value.password.trim()) {
    error.value = 'Заполните имя, фамилию, телефон и пароль.'
    return
  }

  if (form.value.role === 'student' && !form.value.birthDate) {
    error.value = 'Укажите дату рождения ученика.'
    return
  }

  loading.value = true

  try {
    const payload = {
      name: form.value.name.trim(),
      surname: form.value.surname.trim(),
      email: form.value.email.trim() || null,
      phone: form.value.phone.trim(),
      password: form.value.password,
    }

    const user = form.value.role === 'student'
      ? await registerStudent({ ...payload, birthDate: form.value.birthDate })
      : await registerTeacher(payload)

    setCurrentUser(user)
    router.push(getDashboardPath(user))
  } catch (err) {
    error.value = err.message || 'Ошибка регистрации.'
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
          <h1>Регистрация</h1>
        </div>
      </div>

      <RegisterForm
        v-model:form="form"
        :error="error"
        :loading="loading"
        @submit="registerAccount"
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
  width: min(520px, 100%);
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
