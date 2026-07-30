<template>
	<!-- 响应提示组件（Response Hint）
	     显示在刺激下方的小字提示，引导被试进行按键操作。
	     
	     🔹 通常出现在 Trial 进行期间，告诉被试当前需要按什么键
	     🔹 使用插槽（slot）接收内容，灵活适配不同任务的按键提示
	     
	     🧠 心理学设计：
	     - 低对比度文字（rgba alpha 0.72），不干扰中心刺激的注意力
	     - 小号字体（14px），视觉上不喧宾夺主
	     - 位置在刺激下方，提供最低限度的操作指引
	     
	     📘 Vue 3 语法：
	     - <slot /> 是插槽的默认出口，父组件传入的文本/HTML 会渲染在这里
	     - 没有 props、没有 emits——这是一个最简单的"纯展示""哑组件"
	     
	     🎯 使用示例：
	     <ResponseHint>匹配按 J，不匹配按 K</ResponseHint> -->
	<div class="response-hint"><slot /></div>
</template>

<script lang="ts" setup name="ResponseHint">
/**
 * 响应提示组件。
 *
 * 纯展示（dumb）组件，无 props、无 emits、无响应式逻辑。
 * 通过默认插槽接收提示文案，由父组件条件渲染控制显示时机。
 *
 * 📘 Vue 3 + TypeScript 语法：
 *   组件脚本虽然为空 `<script setup>`，但 `name: "ResponseHint"` 会在
 *   组件注册时自动从文件名推导。加上 `name` 参数是为了在 Vue Devtools 中
 *   显示为"ResponseHint"而非猜测的组件名。
 */
</script>

<style scoped>
.response-hint {
	color: rgba(255, 255, 255, 0.72);
	font-size: 14px;
}
</style>
