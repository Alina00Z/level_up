<script setup>
import { computed } from 'vue'

const props = defineProps({
  growthCard: {
    type: Object,
    default: null,
  },
})

const insideLevelXp = computed(() =>
  props.growthCard.totalXp - props.growthCard.currentLevelXp
)
const progress = computed(() =>
  Math.min(100, Math.max(0, Number(props.growthCard?.progressPercent || 0)))
)
const isCloseToLevel = computed(() =>
  progress.value >= 80 && progress.value < 100
)
const isAlmostFull = computed(() => progress.value >= 95)
</script>

<template>
  <section :class="['growth-card', { close: isCloseToLevel, full: isAlmostFull }]">
    <div class="growth-main">
      <h2>Уровень {{ growthCard?.level || 1 }}</h2>
      <p>{{ growthCard?.totalXp || 0 }} XP накоплено</p>
    </div>

    <div class="progress-area">
      <div class="progress-copy">
        <strong>{{ progress }}%</strong>
        <span v-if="isCloseToLevel">Почти новый уровень</span>
        <span v-else>{{ growthCard?.xpToNextLevel || 0 }} XP до следующего уровня</span>
      </div>
      <div class="progress-track">
        <span :style="{ width: `${progress}%` }"></span>
      </div>
      <small>
        {{ insideLevelXp }} XP / {{ growthCard?.nextLevelXp || 0 }} XP
      </small>
    </div>

    <dl class="growth-stats">
      <div>
        <dt>Темы</dt>
        <dd>{{ growthCard?.completedTopics || 0 }}</dd>
      </div>
      <div>
        <dt>ДЗ</dt>
        <dd>{{ growthCard?.completedHomework || 0 }}</dd>
      </div>
      <div>
        <dt>Серия</dt>
        <dd>{{ growthCard?.activeStreakDays || 0 }} дн.</dd>
      </div>
      <div>
        <dt>Неделя</dt>
        <dd>{{ growthCard?.xpThisWeek || 0 }} XP</dd>
      </div>
    </dl>
  </section>
</template>

<style scoped>
.growth-card {
  display: grid;
  grid-template-columns: minmax(220px, 0.85fr) minmax(300px, 1.25fr);
  gap: 22px;
  padding: 24px;
  border: 1px solid #dce6e2;
  border-radius: 8px;
  background: #ffffff;
  box-shadow: 0 18px 42px rgba(28, 56, 52, 0.1);
}

.growth-card.close {
  border-color: #f0c45a;
}

.growth-main,
.progress-area {
  display: grid;
  align-content: center;
  gap: 10px;
}

.eyebrow,
p,
small,
dt {
  color: #607080;
  font-size: 13px;
  font-weight: 800;
}

h2 {
  margin: 0;
  color: #172331;
  font-size: 42px;
  line-height: 1;
}

p,
dl {
  margin: 0;
}

.progress-copy {
  display: flex;
  align-items: end;
  justify-content: space-between;
  gap: 12px;
}

.progress-copy strong {
  color: #172331;
  font-size: 34px;
  line-height: 1;
}

.progress-copy span {
  color: #245c55;
  font-size: 14px;
  font-weight: 900;
}

.progress-track {
  height: 18px;
  overflow: hidden;
  border-radius: 999px;
  background: #e2ebe7;
}

.progress-track span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: #2f7c72;
}

.growth-card.full .progress-track span {
  background: #7c5ccf;
}

.growth-stats {
  grid-column: 1 / -1;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 10px;
}

.growth-stats div {
  padding: 12px;
  border-radius: 8px;
  background: #f5f8f7;
}

dd {
  margin: 5px 0 0;
  color: #172331;
  font-size: 20px;
  font-weight: 950;
}

@media (max-width: 820px) {
  .growth-card,
  .growth-stats {
    grid-template-columns: 1fr;
  }
}
</style>
