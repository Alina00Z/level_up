<script setup>
const props = defineProps({
  role: {
    type: String,
    default: 'student',
  },
  phone: {
    type: String,
    default: '',
  },
  password: {
    type: String,
    default: '',
  },
  remember: {
    type: Boolean,
    default: true,
  },
  error: {
    type: String,
    default: '',
  },
  loading: {
    type: Boolean,
    default: false,
  },
})

const emit = defineEmits([
  'update:role',
  'update:phone',
  'update:password',
  'update:remember',
  'submit',
])

const roleLabels = {
  student: 'Ученик',
  teacher: 'Преподаватель',
}
</script>

<template>
  <form class="auth-form" @submit.prevent="emit('submit')">
    <div class="role-switch" aria-label="Тип аккаунта">
      <button
        v-for="(label, value) in roleLabels"
        :key="value"
        type="button"
        :class="['role-option', { active: props.role === value }]"
        @click="emit('update:role', value)"
      >
        {{ label }}
      </button>
    </div>

    <label>
      <span>Телефон</span>
      <input
        :value="props.phone"
        type="text"
        autocomplete="username"
        @input="emit('update:phone', $event.target.value)"
      />
    </label>

    <label>
      <span>Пароль</span>
      <input
        :value="props.password"
        type="password"
        autocomplete="current-password"
        @input="emit('update:password', $event.target.value)"
      />
    </label>

    <label class="remember-row">
      <input
        :checked="props.remember"
        type="checkbox"
        @change="emit('update:remember', $event.target.checked)"
      />
      <span>Запомнить вход</span>
    </label>

    <p v-if="props.error" class="auth-error">{{ props.error }}</p>

    <div class="auth-actions">
      <button type="submit" class="primary-button" :disabled="props.loading">
        {{ props.loading ? 'Вход...' : 'Войти' }}
      </button>
      <RouterLink class="secondary-button" to="/register">Зарегистрироваться</RouterLink>
      <RouterLink class="secondary-button" to="/">На главную</RouterLink>
    </div>
  </form>
</template>

<style scoped>
.auth-form {
  display: grid;
  gap: 16px;
}

.role-switch {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  padding: 4px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #eef6f3;
}

.role-option {
  height: 38px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: #51606e;
  font-weight: 800;
}

.role-option.active {
  background: #ffffff;
  color: #245c55;
  box-shadow: 0 6px 14px rgba(28, 56, 52, 0.1);
}

label {
  display: grid;
  gap: 7px;
}

label span {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

input[type='text'],
input[type='password'] {
  width: 100%;
  height: 44px;
  padding: 0 12px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  background: #ffffff;
  color: #182536;
  font: inherit;
  outline: none;
}

.remember-row {
  display: flex;
  align-items: center;
  gap: 9px;
}

.auth-error {
  padding: 10px 12px;
  border-radius: 8px;
  background: #ffe7e4;
  color: #a33a2f;
  font-size: 14px;
  font-weight: 750;
}

.auth-actions {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.primary-button,
.secondary-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  height: 44px;
  padding: 0 16px;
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

button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}
</style>
