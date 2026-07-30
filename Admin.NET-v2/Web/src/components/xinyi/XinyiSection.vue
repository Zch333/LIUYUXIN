<template>
	<!-- 心忆轻训区域卡片组件（Section）
	     用于页面内容分块的容器卡片。
	     
	     🎯 功能：
	     - 标题 | 操作区 的顶栏布局
	     - 可选的副标题
	     - 通过具名插槽（actions）注入操作按钮
	     - 默认插槽注入正文内容
	     
	     📘 Vue 3 语法：
	     - <slot name="actions" /> 是具名插槽，父组件可以
	       <template #actions>...</template> 注入内容到该位置
	     - <slot /> 是默认插槽，没有 name 属性的插槽
	     - h2 / p 标签显示 title 和 subtitle props
	     
	     🎨 设计：白色背景 + 1px 浅灰色边框 + 6px 圆角，
	     与 Element Plus 的 el-card 类似但更轻量，增加标题栏 -->
	<div class="xinyi-section">
		<div class="xinyi-section__header">
			<div>
				<h2>{{ title }}</h2>
				<p v-if="subtitle">{{ subtitle }}</p>
			</div>
			<div class="xinyi-section__actions">
				<slot name="actions" />
			</div>
		</div>
		<slot />
	</div>
</template>

<script lang="ts" setup name="XinyiSection">
/**
 * 区域卡片组件。
 * 提供一个带标题栏的容器，用于组织页面内容块。
 * 支持可选的副标题和操作区（如"新增""刷新"按钮）。
 *
 * @prop title - 区域标题（必填）
 * @prop subtitle - 区域副标题（可选，用于补充说明或统计数字）
 *
 * 📘 Vue 3 + TypeScript 语法：
 *   `defineProps<{ title: string; subtitle?: string }>()` 声明了两个 props。
 *   "?" 代表可选。如果父组件不传 subtitle，则值为 undefined。
 *   模板中的 `v-if="subtitle"` 就是利用了这个特性——只有传了 subtitle 时才渲染。
 */
defineProps<{
	title: string;
	subtitle?: string;
}>();
</script>

<style scoped lang="scss">
.xinyi-section {
	display: flex;
	flex-direction: column;
	gap: 12px;
	padding: 14px;
	background: var(--el-bg-color);
	border: 1px solid var(--el-border-color-light);
	border-radius: 6px;
}

.xinyi-section__header {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 16px;

	h2 {
		margin: 0;
		font-size: 18px;
		font-weight: 600;
		color: var(--el-text-color-primary);
	}

	p {
		margin: 4px 0 0;
		color: var(--el-text-color-secondary);
	}
}

.xinyi-section__actions {
	display: flex;
	align-items: center;
	gap: 8px;
}
</style>
