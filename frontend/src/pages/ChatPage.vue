<template>
  <section class="homework-section chat-page-section">
    <div class="max_width">
      <!-- Шапка чата -->
    <div class="chat-header-panel">
      <button type="button" class="secondary-button" @click="goBack">
        ← Назад к заданиям
      </button>
      <div class="chat-title-info">
        <h2>{{ homeworkTitle || 'Загрузка...' }}</h2>
      </div>
    </div>

    <!-- Одноколоночная карточка чата на всю ширину -->
    <article class="homework-card chat-main-card">
      <div class="chat-messages-container">
        
        <!-- Окно сообщений -->
        <div ref="messageBox" class="chat-window">
          <div v-if="!messages.length" class="empty-state chat-empty">
            В этом чате пока нет сообщений. Начните обсуждение первым!
          </div>

          <div 
            v-for="m in messages" 
            :key="m.id" 
            :class="['message-row', { 'is-me': m.senderId === currentUser?.id }]"
          >
            <div class="message-bubble">
              <div class="message-meta">
                <span :class="['role-pill', `role-${m.senderType}`]">
                  {{ m.senderFullName || (m.senderType === 'Teacher' ? 'Преподаватель' : 'Ученик') }}
                </span>
                <small class="message-time">{{ formatTime(m.sentAt) }}</small>
              </div>
              <p class="message-text">{{ m.text }}</p>
            </div>
          </div>
        </div>

        <!-- Поле ввода -->
        <div class="chat-input-zone">
          <textarea 
            v-model="text" 
            @keydown.enter.prevent="send"
            placeholder="Напишите сообщение... (Enter для отправки)"
            rows="2"
          ></textarea>
          <button 
            type="button" 
            class="primary-button send-btn" 
            :disabled="!text.trim() || !chatRoomId" 
            @click="send"
          >
            Отправить
          </button>
        </div>

      </div>
    </article>
    </div>
    
  </section>
</template>




<script setup>
import { ref, onMounted, onBeforeUnmount, nextTick } from "vue"
import { useRoute, useRouter } from "vue-router"
import { apiFetch, getCurrentUser } from "@/api/apiClient"
import { startConnection, getConnection, stopConnection } from "@/services/chatSignalR"

const route = useRoute()
const router = useRouter()

const messages = ref([])
const text = ref("")
const chatRoomId = ref(null)
const messageBox = ref(null)
const currentUser = ref(getCurrentUser())
const homeworkTitle = ref("");

// Читаем параметры из нового пути /chat/:homeworkId/:groupId
const homeworkId = route.params.homeworkId
const groupId = route.params.groupId

function scrollToBottom() {
  nextTick(() => {
    if (messageBox.value) {
      messageBox.value.scrollTop = messageBox.value.scrollHeight
    }
  })
}

onMounted(async () => {
  try {
    // 1. Получаем историю чата
    const data = await apiFetch(`http://localhost:5282/api/chat/assignment/${homeworkId}/group/${groupId}`)
    chatRoomId.value = data.id;
    messages.value = data.messages;
    homeworkTitle.value = data.homeworkTitle;
    scrollToBottom()

    // 2. Инициализируем сокеты
    await startConnection()
    const conn = getConnection()

    // 3. Слушаем входящие сообщения
    conn.on("ReceiveMessage", (msg) => {
      if (!messages.value.some(m => m.id === msg.id)) {
        messages.value.push(msg)
        scrollToBottom()
      }
    })

    // 4. Подключаемся к комнате по двум параметрам (строкам)
    await conn.invoke("JoinRoom", homeworkId.toString(), groupId.toString())

  } catch (err) {
    console.error("Ошибка инициализации чата:", err.message)
  }
})

onBeforeUnmount(async () => {
  const conn = getConnection()
  if (conn && conn.state === "Connected") {
    conn.off("ReceiveMessage")
    await conn.invoke("LeaveRoom", homeworkId.toString(), groupId.toString())
  }
  await stopConnection()
})

async function send() {
  if (!text.value.trim() || !chatRoomId.value) return

  const textToSend = text.value
  text.value = ""

  try {
    await apiFetch("http://localhost:5282/api/chat/message", {
      method: "POST",
      body: JSON.stringify({
        chatRoomId: chatRoomId.value,
        text: textToSend
      })
    })
  } catch (err) {
    console.error("Ошибка отправки:", err.message)
    text.value = textToSend
  }
}

function goBack() {
  router.back()
}

function formatTime(dateStr) {
  return new Date(dateStr).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
}
</script>




<style scoped>
.chat-page-section {
  display: grid;
  gap: 16px;
  /* max-width: 1000px; Сузили блок для лучшей читаемости длинных строк */
  padding: 24px;
  background: linear-gradient(180deg, #f6f8fb 0%, #eef4f1 42%, #f9faf8 100%);
  
  display: flex;
  justify-content: center;
}
.max_width {
  max-width: 1000px;
  width: 100%;
}

.chat-header-panel {
  display: flex;
  align-items: center;
  gap: 20px;
  border-bottom: 1px solid #dce6e2;
  padding-bottom: 16px;
}

.chat-title-info {
  display: grid;
  gap: 4px;
}

.section-label,
.muted,
small,
dt {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2,
h4 {
  color: #172331;
  margin: 0;
}

/* Одноколоночный контейнер */
.chat-main-card {
  display: block; /* Убрали двухколоночный grid */
  background: #ffffff;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  padding: 18px;
}

/* Окно сообщений занимает всю ширину */
.chat-messages-container {
  display: grid;
  gap: 16px;
  width: 100%;
}

.chat-window {
  height: 480px;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 14px;
  padding-right: 8px;
}

.chat-empty {
  margin: auto 0;
  text-align: center;
  border: 1px dashed #cfdcd7;
  color: #607080;
  font-size: 13px;
  font-weight: 800;
  background: #ffffff;
}

.message-row {
  display: flex;
  width: 100%;
}

.message-bubble {
  display: grid;
  gap: 6px;
  max-width: 75%;
  padding: 12px 14px;
  border-radius: 8px;
  background: #f8fafc;
  border: 1px solid #f1f5f9;
}

.message-row.is-me {
  justify-content: flex-end;
}

.message-row.is-me .message-bubble {
  background: #fdfdfd; 
  border-left: 4px solid #245c55;
}

.message-meta {
  display: flex;
  align-items: center;
  gap: 8px;
}

.message-time {
  color: #94a3b8;
  font-size: 11px;
  font-weight: 700;
}

.message-text {
  color: #172331;
  font-size: 14px;
  font-weight: 500;
  line-height: 1.4;
  margin: 0;
  white-space: pre-wrap;
  word-break: break-word;
}

.role-pill {
  display: inline-flex;
  align-items: center;
  min-height: 22px;
  padding: 2px 8px;
  border-radius: 4px;
  font-size: 12px;
  font-weight: 850;
}

.role-Student {
  background: #eaf2ff;
  color: #2d5f9a;
}

.role-Teacher {
  background: #e9f7ef;
  color: #24724d;
}

.chat-input-zone {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 12px;
  align-items: end;
  border-top: 1px solid #dce6e2;
  padding-top: 16px;
}

textarea {
  width: 100%;
  min-height: 60px;
  max-height: 120px;
  border: 1px solid #cfdcd7;
  border-radius: 8px;
  padding: 10px 11px;
  resize: vertical;
  font: inherit;
  background: #ffffff;
}

.primary-button,
.secondary-button {
  width: fit-content;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 8px;
  font: inherit;
  font-weight: 850;
  cursor: pointer;
}

.primary-button {
  border: 0;
  background: #245c55;
  color: #ffffff;
}

.primary-button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.secondary-button {
  border: 1px solid #d6e2dd;
  background: #ffffff;
  color: #245c55;
}

.send-btn {
  min-height: 60px;
  padding: 0 22px;
}

@media (max-width: 768px) {
  .chat-input-zone {
    grid-template-columns: 1fr;
  }
  .send-btn {
    width: 100%;
    min-height: 42px;
  }
}
</style>
