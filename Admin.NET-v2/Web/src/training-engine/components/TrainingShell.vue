<template>
	<!-- 训练外壳组件（Training Shell）
	     训练期间的全屏布局容器，包裹 TraingingLayout 公共布局。
	     提供：
	     - 顶部标题栏（左：任务名称 / 右：退出按钮）
	     - 中央插槽（slot）用于插入具体任务的内容
	     
	     🎯 设计决策：使用 TrainingLayout 作为基础布局外壳，
	     保持训练期间全屏沉浸式体验（低干扰、无侧边栏/导航）。
	     
	     📘 Vue 3 语法：
	     - <slot /> 是插槽出口，父组件插入的内容会渲染在这里
	     - @click="$emit('exit')" 是内联事件处理，emit 触发父组件监听的事件
	     - v-if/v-for 没有在此模板中使用，但需要注意它们的绑定优先级 -->
	<TrainingLayout>
		<div class="training-shell">
			<header>
				<strong>{{ title }}</strong>
				<el-button text type="info" @click="$emit('exit')">退出</el-button>
			</header>
			<section>
				<slot />
			</section>
		</div>
	</TrainingLayout>
</template>

<script lang="ts" setup name="TrainingShell">
/**
 * TrainingShell 组件——训练外壳。
 *
 * 🧠 功能：作为所有训练任务的外层容器，提供统一的顶栏布局和退出功能。
 * 各种训练任务（N-back、Stroop、点探测等）的内容通过插槽（slot）注入。
 *
 * 为什么不在每个任务组件中各自写布局？
 *   - 统一性：所有任务共享相同的外观与行为
 *   - 一致性：退出按钮的位置、标题样式保持一致
 *
 * 📘 Vue 3 语法：
 *   `<script setup>` 是 Vue 3 Composition API 的编译语法糖。
 *   顶层的 import、变量、函数自动暴露给模板，无需 return。
 *   `defineProps` 声明组件接收的 props（自动推导类型）。
 *   `defineEmits` 声明组件可 emit 的事件（类型安全）。
 *   `name` 参数是组件名称，用于 Vue Devtools 调试显示。
 */
import TrainingLayout from '/@/layouts/TrainingLayout.vue';

defineProps<{ title: string }>();
defineEmits<{ exit: [] }>();
</script>

<style scoped lang="scss">
/**
 * scoped 样式：样式仅作用于当前组件，不会泄漏到外部。
 * Vue 会为每个 DOM 元素添加一个 data-v-xxxxx 属性，CSS 选择器也会对应加上。
 * lang="scss" 表示使用 SCSS 语法（支持嵌套、变量、mixins 等 CSS 预处理器功能）。
 */
.training-shell {
	min-height: 100vh;
	display: flex;
	flex-direction: column;
}

header {
	display: flex;
	justify-content: space-between;
	align-items: center;
	padding: 12px 18px;
	border-bottom: 1px solid rgba(255, 255, 255, 0.12);
}

section {
	flex: 1;
	display: grid;
	place-items: center;
	padding: 24px;
}
</style>
