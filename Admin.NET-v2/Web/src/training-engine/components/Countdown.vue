<template>
	<!-- 倒计时组件（Countdown）
	     在训练各阶段之间显示倒计时数字。
	     🔹 开始训练前的准备倒计时（默认 3 秒）
	     🔹 Trial 间期的 ISI 倒计时（注视点后到刺激呈现前的等待）
	     
	     🧠 心理学设计：
	     - 固定时长的倒计时确保了每个 Trial 的呈现时序保持一致
	     - 倒计时数字的视觉呈现（72px 大号字体）让被试清晰感知时间
	     - 倒计时的"节奏感"有助于被试进入稳定的注意力状态
	     
	     📘 Vue 3 语法：
	     - ref() 创建响应式引用（数字/字符串/对象等，支持任意类型）
	     - onMounted() 是生命周期钩子，组件挂载到 DOM 后执行
	     - window.setInterval() / clearInterval() 浏览器定时器
	     
	     ⚠️ 注意：onMounted 中使用闭包引用了 timer 变量，
	     确保组件卸载时清理定时器以避免内存泄漏。 -->
	<div class="countdown">{{ current }}</div>
</template>

<script lang="ts" setup name="Countdown">
import { onMounted, ref } from 'vue';

/**
 * 倒计时组件。
 * 根据传入的 seconds 倒计时至 0，然后触发 done 事件。
 *
 * @prop seconds - 倒计时总秒数（默认 3 秒）
 * @emits done - 倒计时归零时触发
 *
 * 📘 Vue 3 Composition API 详解：
 *   1. `ref(props.seconds)` 创建响应式倒计时数值
 *      ref 会把值包装在 `{ value: ... }` 对象中，模板中自动解包无需 `.value`
 *   2. `window.setInterval(callback, 1000)` 每秒执行一次回调
 *   3. 当 current <= 0 时清理定时器并 emit 'done' 事件
 *   4. `withDefaults(defineProps<...>(), defaults)` 是 Vue 3.4+ 的标准写法，
 *      提供类型安全的默认值设置（替代 Options API 的 `default`）
 */
const props = withDefaults(defineProps<{ seconds?: number }>(), { seconds: 3 });
const emit = defineEmits<{ done: [] }>();
const current = ref(props.seconds);

onMounted(() => {
	/** 定时器引用——用于组件卸载时的清理，防止内存泄漏 */
	const timer = window.setInterval(() => {
		current.value -= 1;
		if (current.value <= 0) {
			window.clearInterval(timer);
			emit('done');
		}
	}, 1000);
});
</script>

<style scoped>
.countdown {
	font-size: 72px;
	font-weight: 700;
}
</style>
