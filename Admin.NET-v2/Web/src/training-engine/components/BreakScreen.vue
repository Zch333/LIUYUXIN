<template>
	<!-- 休息屏组件（Break Screen）
	     在训练过程中适时插入的短暂休息页面。
	     
	     🧠 心理学设计：
	     - 连续训练会导致认知疲劳，影响后续 Trial 的表现
	     - 休息屏让被试眨眼、调整坐姿，恢复注意资源
	     - 建议语"可以眨眨眼、调整坐姿"是引导性提示而非命令语气，
	       保持低压力、支持性氛围
	     
	     🚨 触发场景：
	     - 连续多次错误后（情绪安全阀机制）
	     - 每完成一组 Trial（如每 20 个 Trial 后）
	     - 任务切换时
	     
	     📘 Vue 3 语法：
	     - @click="$emit('continue')" 触发自定义事件，父组件监听后开始下一阶段
	     - $emit 是 Vue 实例的内置方法，用于触发父组件通过 @eventName 监听的事件
	     这是 Vue 组件通信的基本原则：props 向下传递数据，events 向上传递消息 -->
	<div class="break-screen">
		<h2>短暂休息</h2>
		<p>可以眨眨眼、调整坐姿，然后继续。</p>
		<el-button type="primary" @click="$emit('continue')">继续</el-button>
	</div>
</template>

<script lang="ts" setup name="BreakScreen">
/**
 * 休息屏组件。
 *
 * 简单的展示组件。当被试需要短暂休息时由父组件条件渲染。
 * 只有一个 continue 事件，通知父组件被试准备好了继续训练。
 *
 * @emits continue - 用户点击"继续"按钮时触发
 *
 * 📘 TypeScript + Vue 3 语法：
 *   `defineEmits<{ continue: [] }>()` 在 Vue 3.3+ 中改写为"函数调用签名"语法。
 *   空数组 `[]` 表示事件不带额外参数。如果事件带参数，如 `confirm: [id: number]`，
 *   则数组中的元素描述参数名和类型。
 */
defineEmits<{ continue: [] }>();
</script>
