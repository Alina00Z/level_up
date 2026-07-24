<script setup>
const props = defineProps({
  form: {
    type: Object,
    required: true,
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

const emit = defineEmits(['update:form', 'submit'])

const roleLabels = {
  student: 'Ученик',
  teacher: 'Преподаватель',
}

function updateField(field, value) {
  emit('update:form', {
    ...props.form,
    [field]: value,
  })
}
</script>

<template>
  <form class="auth-form" @submit.prevent="emit('submit')">
    <div class="role-switch" aria-label="Тип аккаунта">
      <button
        v-for="(label, role) in roleLabels"
        :key="role"
        type="button"
        :class="['role-option', { active: props.form.role === role }]"
        @click="updateField('role', role)"
      >
        {{ label }}
      </button>
    </div>

    <div class="form-grid">
      <label>
        <span>Имя</span>
        <input
          :value="props.form.name"
          type="text"
          autocomplete="given-name"
          @input="updateField('name', $event.target.value)"
        />
      </label>

      <label>
        <span>Фамилия</span>
        <input
          :value="props.form.surname"
          type="text"
          autocomplete="family-name"
          @input="updateField('surname', $event.target.value)"
        />
      </label>
    </div>

    <label v-if="props.form.role === 'student'">
      <span>Дата рождения</span>
      <input
        :value="props.form.birthDate"
        type="date"
        @input="updateField('birthDate', $event.target.value)"
      />
    </label>

    <label>
      <span>Email</span>
      <input
        :value="props.form.email"
        type="email"
        autocomplete="email"
        @input="updateField('email', $event.target.value)"
      />
    </label>

    <label>
      <span>Телефон</span>
      <input
        :value="props.form.phone"
        type="text"
        autocomplete="tel"
        @input="updateField('phone', $event.target.value)"
      />
    </label>

    <label>
      <span>Пароль</span>
      <input
        :value="props.form.password"
        type="password"
        autocomplete="new-password"
        @input="updateField('password', $event.target.value)"
      />
    </label>

    <p v-if="props.error" class="auth-error">{{ props.error }}</p>

    <div class="auth-actions">
      <button type="submit" class="primary-button" :disabled="props.loading">
        {{ props.loading ? 'Создание...' : 'Создать аккаунт' }}
      </button>
      <RouterLink class="secondary-button" to="/login">Уже есть аккаунт? Войти</RouterLink>
      <RouterLink class="secondary-button" to="/">На главную</RouterLink>
    </div>
  </form>
</template>

<style scoped>
.auth-form {
  display: grid;
  gap: 16px;
}

.role-switch,
.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
}

.role-switch {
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

input {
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

@media (max-width: 560px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>
