<template>
	<!-- 注视点组件（Fixation Cross）
	     在认知实验中，注视点用于在 Trial 间期（ISI, Inter-Stimulus Interval）
	     保持被试的中央注视，减少眼动对刺激加工的影响。
	     
	     🧠 心理学原理：
	     - 被试的眼动会引入额外的反应时变异
	     - 注视点将注意力固定在屏幕中央，确保刺激出现在视网膜中央凹区域
	     - 标准 ISI 注视点持续 500~1000ms（由父组件传入 duration 控制）
	     参考：Posner (1980) 视觉注意的"cue-target"范式
	     
	     🎯 实现：使用 CSS 居中的 "+" 字符，64px 字体。
	     不需要 props 或响应式逻辑——纯展示组件（dumb component）。
	     
	     📘 Vue 3 语法：
	     <script setup> 可以没有显式的 defineProps/defineEmits，
	     就是一个空的 setup 脚本——组件仅依赖模板和控制台样式。 -->
	<div class="fixation">+</div>
</template>

<script lang="ts" setup name="FixationCross">
/**
 * 注视点（Fixation Cross）组件。
 *
 * 最简单的 Vue 组件之一：无 props、无 emits、无逻辑。
 * 仅在 Trial 间期渲染一个 "+" 符号让被试集中注意力。
 *
 * 🕐 注意：组件的显示/隐藏和持续时间由父组件（Trial runner）控制，
 * 通过 v-if 或 v-show 在适当时机渲染/移除本组件。
 * 本组件不自己管理显示时长。
 */
</script>

<style scoped>
.fixation {
	font-size: 64px;
}
</style>
