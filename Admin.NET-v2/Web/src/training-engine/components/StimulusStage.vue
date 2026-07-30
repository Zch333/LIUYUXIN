<template>
	<!-- 刺激呈现舞台（Stimulus Stage）
	     训练任务中最核心的视觉组件——在屏幕中央呈现刺激内容。
	     🔹 内容（content）：显示的文本/符号/字母等刺激材料
	     🔹 颜色（color）：可选的字体颜色（情绪 Stroop 任务需要）
	     
	     🧠 心理学设计：
	     - 超大字号（72px）+ 加粗（700），确保远距离也能轻易识别
	     - 居中定位（grid place-items: center），减少眼动偏移
	     - 220×140px 最小尺寸，防止内容被挤压
	     
	     📘 Vue 3 语法：
	     - :style="{ color }" 是 v-bind:style 的缩写，动态绑定行内样式
	       Vue 会处理 style 绑定中的浏览器前缀和特殊 CSS 属性名转换
	     - {{ content }} 是文本插值（Mustache 语法），将变量渲染为文本内容 -->
	<div class="stimulus-stage" :style="{ color }">{{ content }}</div>
</template>

<script lang="ts" setup name="StimulusStage">
/**
 * 刺激呈现舞台组件。
 * 在训练 Trial 中显示刺激内容（字母、词、数字等）。
 *
 * 🧠 设计考量：组件的职责非常单一——只负责"显示内容"。
 * 刺激的生成（buildTrials）和时序控制（Trial 编排）在其他模块中完成。
 * 这种关注点分离（Separation of Concerns）使得：
 *   1. 刺激呈现组件可以在不同任务间复用
 *   2. 视觉调整不影响业务逻辑
 *   3. 更容易替换为更复杂的呈现方式（如图片、动画等）
 *
 * @prop content - 要显示的刺激文本
 * @prop color - 可选的字体颜色 CSS 值（如 '#d03050' 或 'red'）
 *
 * 📘 Vue 3 + TypeScript 语法：
 *   `defineProps<{ content: string; color?: string }>()` 使用 TypeScript 泛型
 *   声明 props 的类型。"?" 表示可选属性，父组件可以不传。
 *   这是 Vue 3.3+ 的类型推导语法，比 `defineProps({ content: { type: String, required: true } })`
 *   更简洁且类型安全。
 */
defineProps<{ content: string; color?: string }>();
</script>

<style scoped>
.stimulus-stage {
	min-width: 220px;
	min-height: 140px;
	display: grid;
	place-items: center;
	font-size: 72px;
	font-weight: 700;
}
</style>
