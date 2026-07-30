<template>
	<!-- 心忆轻训指标网格组件（Metric Grid）
	     用于展示仪表板/统计页面中的关键指标卡片网格。
	     
	     🎯 功能：
	     - 接收一组 label-value 对，以等宽网格排列
	     - 每张卡片显示指标名称（小字）+ 指标值（大字 24px）
	     - grid 自动适应容器宽度（auto-fit），最小卡片宽度 150px
	     
	     📘 Vue 3 语法：
	     - v-for="item in items" :key="item.label"：列表渲染，每个 item 生成一个指标卡片
	     - {{ item.label }} / {{ item.value }}：文本插值
	     - 没有 script setup 逻辑——props 自动声明类型
	     
	     🎨 SCSS 嵌套语法：
	     .xinyi-metric { span { ... } strong { ... } } 是 SCSS 的父选择器嵌套，
	     编译为 .xinyi-metric span { ... } 和 .xinyi-metric strong { ... } -->
	<div class="xinyi-metric-grid">
		<div v-for="item in items" :key="item.label" class="xinyi-metric">
			<span>{{ item.label }}</span>
			<strong>{{ item.value }}</strong>
		</div>
	</div>
</template>

<script lang="ts" setup name="XinyiMetricGrid">
/**
 * 指标网格组件。
 * 用于在仪表板页面上以网格布局展示多个关键指标（如总人数、训练率、正确率等）。
 *
 * @prop items - 指标数组，每个元素包含 label（显示名）和 value（数值或字符串）
 *
 * 📘 TypeScript 语法：
 *   `defineProps<{ items: Array<{ label: string; value: string | number }> }>()`
 *   - Array<...> 等价于 T[] 的另一种写法，语义聚焦于"这是一个数组"
 *   - `{ label: string; value: string | number }` 是内联类型（inline type），
 *     无需提前定义 interface，适合"一次性"使用的小数据结构
 *   - `string | number` 联合类型：value 可以是字符串也可以是数字，
 *     模板中直接用 {{ value }} 会转为字符串显示
 *   - `(property)` 注意：props 内部的类型声明使用 `;` 或 `,` 分隔属性
 */
defineProps<{
	items: Array<{ label: string; value: string | number }>;
}>();
</script>

<style scoped lang="scss">
.xinyi-metric-grid {
	display: grid;
	grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
	gap: 10px;
}

.xinyi-metric {
	display: flex;
	flex-direction: column;
	gap: 6px;
	min-height: 74px;
	padding: 12px;
	background: var(--el-fill-color-lighter);
	border-radius: 6px;

	span {
		color: var(--el-text-color-secondary);
	}

	strong {
		font-size: 24px;
		color: var(--el-text-color-primary);
	}
}
</style>
