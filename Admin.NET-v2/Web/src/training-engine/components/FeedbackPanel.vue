<template>
	<!-- 反馈面板组件（Feedback Panel）
	     训练结束后向被试展示本轮训练的成绩摘要。
	     
	     🧠 心理学设计：
	     - 展示"正确/总数"和"平均反应时"两项客观指标
	     - ❗ 特别声明："这些结果只用于训练反馈和自我观察，不构成诊断"
	       这是非诊断化红线的前端实现——即使结果显示"异常"，也不做临床判定
	     - "完成"按钮返回到今日训练任务列表
	     
	     📘 Vue 3 语法：
	     - {{ correct }} / {{ total }} / {{ averageReactionTime }} 是文本插值，
	       自动响应式更新。
	     - @click="$emit('done')" 是事件绑定，触发父组件的 done 事件 -->
	<div class="feedback-panel">
		<h2>完成啦</h2>
		<p>正确 {{ correct }} / {{ total }}，平均反应时 {{ averageReactionTime }} ms。</p>
		<!-- ⚠️ 非诊断化宣言：
		     面向学生的任何文案禁止出现"焦虑症""心理疾病""诊断""你必须治疗"等临床判定语。
		     此处声明"不构成诊断"是标准的安全心理教育话术。 -->
		<p>这些结果只用于训练反馈和自我观察，不构成诊断。</p>
		<el-button type="primary" @click="$emit('done')">返回今日任务</el-button>
	</div>
</template>

<script lang="ts" setup name="FeedbackPanel">
/**
 * 训练反馈面板组件。
 * 展示本轮训练的成绩摘要，帮助被试了解自己的表现趋势。
 *
 * @prop total - Trial 总数
 * @prop correct - 正确的 Trial 数
 * @prop averageReactionTime - 平均反应时（毫秒）
 * @emits done - 用户点击"返回今日任务"按钮时触发
 *
 * 📘 TypeScript 语法：
 *   `defineProps<{ total: number; correct: number; averageReactionTime: number }>()`
 *   是 Vue 3.3+ 的运行时声明语法，使用纯 TypeScript 类型注解声明 props。
 *   `defineEmits<{ done: [] }>()` 使用"调用签名"语法声明事件。
 *   这种语法比 Options API 的 `emits: ['done']` 类型安全得多。
 */
defineProps<{ total: number; correct: number; averageReactionTime: number }>();
defineEmits<{ done: [] }>();
</script>

<style scoped>
.feedback-panel {
	text-align: center;
	line-height: 1.8;
}
</style>
