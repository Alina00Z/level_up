<script setup>
import { computed } from 'vue'
import { VueMonacoEditor } from '@guolao/vue-monaco-editor'

const props = defineProps({
  modelValue: {
    type: String,
    default: '',
  },
  language: {
    type: String,
    default: 'python',
  },
  readonly: {
    type: Boolean,
    default: false,
  },
  height: {
    type: String,
    default: '260px',
  },
})

const emit = defineEmits(['update:modelValue'])

const editorLanguage = computed(() => {
  const map = {
    python: 'python',
    javascript: 'javascript',
    csharp: 'csharp',
    cpp: 'cpp',
    java: 'java',
  }

  return map[props.language] || 'plaintext'
})

const options = computed(() => ({
  automaticLayout: true,
  minimap: { enabled: false },
  readOnly: props.readonly,
  scrollBeyondLastLine: false,
  fontSize: 14,
  tabSize: 2,
}))
</script>

<template>
  <div class="code-editor-shell" :style="{ height }">
    <VueMonacoEditor
      :value="modelValue"
      :language="editorLanguage"
      theme="vs-dark"
      :options="options"
      height="100%"
      @change="emit('update:modelValue', $event || '')"
    >
      <template #default>
        <div class="editor-state">Загрузка редактора...</div>
      </template>
      <template #failure>
        <textarea
          class="fallback-editor"
          :value="modelValue"
          :readonly="readonly"
          @input="emit('update:modelValue', $event.target.value)"
        ></textarea>
      </template>
    </VueMonacoEditor>
  </div>
</template>

<style scoped>
.code-editor-shell {
  overflow: hidden;
  border: 1px solid #263238;
  border-radius: 8px;
  background: #1e1e1e;
}

.editor-state {
  display: grid;
  height: 100%;
  place-items: center;
  color: #d8dee9;
  font-weight: 800;
}

.fallback-editor {
  width: 100%;
  height: 100%;
  border: 0;
  background: #1e1e1e;
  color: #d8dee9;
  font: 14px ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, 'Liberation Mono', monospace;
  outline: none;
  padding: 12px;
  resize: none;
}
</style>
