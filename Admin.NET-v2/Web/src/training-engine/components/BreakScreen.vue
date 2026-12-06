<template>
	<!-- 休息屏组件（Break Screen）：申报书 1.3 & 2.1 — 模块间隙插入 5 秒正念呼吸动画 -->
	<div class="break-screen">
		<h2>短暂休息 · 5 秒正念呼吸</h2>
		<p class="break-subtitle">跟随光环节奏缓慢呼吸，让大脑清空缓存后再继续下一轮练习。</p>
		<div class="breathing-stage" aria-live="polite">
			<div class="breathing-ring" :class="phaseClass">
				<span class="breathing-phase">{{ phaseText }}</span>
				<span class="breathing-count">{{ remaining > 0 ? `${remaining}s` : '已充能' }}</span>
			</div>
		</div>
		<p class="break-tip">可以眨眨眼、放松肩颈；准备好后随时点击下方按钮继续。</p>
		<el-button type="primary" @click="$emit('continue')">
			{{ remaining > 0 ? `跳过并继续（${remaining}s）` : '继续训练' }}
		</el-button>
	</div>
</template>

<script lang="ts" setup name="BreakScreen">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';

defineEmits<{ continue: [] }>();

const remaining = ref(5);
let timer: ReturnType<typeof setInterval> | undefined;

const phaseText = computed(() => {
	if (remaining.value >= 4) return '吸气';
	if (remaining.value === 3) return '屏息';
	if (remaining.value >= 1) return '呼气';
	return '放松完成';
});

const phaseClass = computed(() => {
	if (remaining.value >= 4) return 'is-inhale';
	if (remaining.value === 3) return 'is-hold';
	return 'is-exhale';
});

onMounted(() => {
	timer = setInterval(() => {
		if (remaining.value > 0) {
			remaining.value -= 1;
		} else if (timer) {
			clearInterval(timer);
			timer = undefined;
		}
	}, 1000);
});

onBeforeUnmount(() => {
	if (timer) clearInterval(timer);
});
</script>

<style scoped>
.break-screen {
	display: flex;
	flex-direction: column;
	align-items: center;
	gap: 14px;
	padding: 28px 20px;
	text-align: center;
}

.break-subtitle,
.break-tip {
	margin: 0;
	color: var(--el-text-color-secondary);
	font-size: 14px;
}

.breathing-stage {
	display: flex;
	align-items: center;
	justify-content: center;
	height: 156px;
}

.breathing-ring {
	display: flex;
	flex-direction: column;
	align-items: center;
	justify-content: center;
	width: 112px;
	height: 112px;
	border-radius: 50%;
	background: radial-gradient(circle, rgba(64, 158, 255, 0.28) 0%, rgba(64, 158, 255, 0.08) 70%);
	border: 2px solid var(--el-color-primary);
	transition: transform 0.9s ease-in-out, box-shadow 0.9s ease-in-out;
}

.breathing-ring.is-inhale {
	transform: scale(1.2);
	box-shadow: 0 0 24px rgba(64, 158, 255, 0.35);
}

.breathing-ring.is-hold {
	transform: scale(1.22);
	box-shadow: 0 0 28px rgba(103, 194, 58, 0.35);
}

.breathing-ring.is-exhale {
	transform: scale(0.95);
	box-shadow: 0 0 12px rgba(64, 158, 255, 0.18);
}

.breathing-phase {
	font-size: 16px;
	font-weight: 600;
	color: var(--el-color-primary);
}

.breathing-count {
	margin-top: 4px;
	font-size: 13px;
	color: var(--el-text-color-regular);
}
</style>
