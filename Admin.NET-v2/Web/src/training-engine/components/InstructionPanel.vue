<template>
	<!-- 指导语面板组件（Instruction Panel）
	     基于认知心理学实验的标准指导语格式化面板，包含：
	     1. 标题 + 简介介绍（center 对齐）
	     2. 操作步骤列表（有序列表 ol）
	     3. 按键说明（kbd 键盘标签 + 说明文字）
	     4. 开始前确认事项（警告黄色边框，高亮注意点）
	     5. 练习 / 开始按钮
	     
	     🧠 心理学原理：标准化的指导语有助于所有被试获得一致的初始设置，
	     减少实验者效应和个体间差异。清晰的按键说明降低操作失误率。
	     
	     📘 Vue 3 语法：
	     - v-if / v-else：条件渲染指令，当绑定的表达式为真时渲染元素
	     - v-for="item in keys"：列表渲染指令，遍历数组生成多个元素
	     - :key="item.key"：v-for 必须绑定的唯一 key 值，帮助 Vue 高效 diff
	     - @click="$emit('start')"：v-on 指令的缩写，监听点击事件
	     - :style 绑定（虽然此处未用）：动态 style 绑定 -->
	<div class="instruction-panel">
		<div class="instruction-panel__heading">
			<h2>{{ title }}</h2>
			<p v-if="intro">{{ intro }}</p>
			<p v-else><slot /></p>
		</div>
		<div v-if="steps?.length" class="instruction-panel__block">
			<strong>操作步骤</strong>
			<ol>
				<li v-for="step in steps" :key="step">{{ step }}</li>
			</ol>
		</div>
		<div v-if="keys?.length" class="instruction-panel__block">
			<strong>按键说明</strong>
			<div class="instruction-panel__keys">
				<span v-for="item in keys" :key="item.key">
					<!-- kbd 标签是 HTML5 的键盘输入语义标签，默认等宽字体 -->
					<kbd>{{ item.key }}</kbd>
					{{ item.label }}
				</span>
			</div>
		</div>
		<div v-if="notices?.length" class="instruction-panel__block instruction-panel__notices">
			<strong>开始前确认</strong>
			<ul>
				<li v-for="notice in notices" :key="notice">{{ notice }}</li>
			</ul>
		</div>
		<div class="instruction-panel__actions">
			<!-- 练习按钮：仅在传入了 practiceText 时显示 -->
			<el-button v-if="practiceText" size="large" @click="$emit('practice')">{{ practiceText }}</el-button>
			<el-button type="primary" size="large" @click="$emit('start')">{{ startText }}</el-button>
		</div>
	</div>
</template>

<script lang="ts" setup name="InstructionPanel">
/**
 * 指导语面板组件——在训练开始前展示任务说明和操作指引。
 *
 * 🧠 为什么需要这个组件：
 *   每个训练任务（N-back、Stroop、点探测等）都需要在开始前向被试说明规则。
 *   使用统一的指导层面板，确保样式一致且易于扩展。
 *   同时支持两种模式：显式传入 intro 字符串，或通过默认插槽传入更复杂的 HTML 内容。
 *
 * 📘 Vue 3 / TypeScript 语法：
 *   - `interface InstructionKey`：在 script setup 中定义局部类型，仅组件内部使用
 *   - `withDefaults(defineProps<...>(), defaults)`：Vue 3.3+ 的语法，
 *     比 Options API 的 default 更类型安全，自动推导默认值与 props 类型的匹配
 *   - `defineEmits<{ start: []; practice: [] }>()`：泛型标注 emit 事件名和参数类型，
 *     使用"函数调用签名"语法（Vue 3.3+），事件名和参数数组一一对应
 */
interface InstructionKey {
	key: string;
	label: string;
}

withDefaults(
	defineProps<{
		title: string;
		intro?: string;
		steps?: string[];
		keys?: InstructionKey[];
		notices?: string[];
		startText?: string;
		practiceText?: string;
	}>(),
	{
		startText: '开始',
	}
);
defineEmits<{ start: []; practice: [] }>();
</script>

<style scoped>
/* BEM 命名法（Block__Element--Modifier）：instruction-panel 是块（Block），
   heading/block/keys/actions 是元素（Element），notices 是修饰符（Modifier）。
   这种命名方式在大型项目中提供可预测的选择器结构。 */
.instruction-panel {
	max-width: 620px;
	width: min(620px, 94vw);
	line-height: 1.8;
	display: flex;
	flex-direction: column;
	align-items: stretch;
	gap: 18px;
}

.instruction-panel__heading {
	text-align: center;
}

.instruction-panel__heading h2 {
	margin: 0 0 10px;
	font-size: 28px;
}

.instruction-panel__heading p {
	margin: 0;
	color: rgba(255, 255, 255, 0.72);
}

.instruction-panel__block {
	padding: 14px 16px;
	border: 1px solid rgba(255, 255, 255, 0.14);
	border-radius: 8px;
	background: rgba(255, 255, 255, 0.05);
}

.instruction-panel__block strong {
	display: block;
	margin-bottom: 8px;
	color: rgba(255, 255, 255, 0.92);
}

.instruction-panel__block ol,
.instruction-panel__block ul {
	margin: 0;
	padding-left: 20px;
	color: rgba(255, 255, 255, 0.76);
}

.instruction-panel__keys {
	display: flex;
	flex-wrap: wrap;
	gap: 10px;
}

.instruction-panel__keys span {
	display: inline-flex;
	align-items: center;
	gap: 8px;
	color: rgba(255, 255, 255, 0.78);
}

.instruction-panel__actions {
	display: flex;
	flex-wrap: wrap;
	justify-content: center;
	gap: 12px;
}

kbd {
	min-width: 32px;
	padding: 2px 8px;
	text-align: center;
	border-radius: 6px;
	background: rgba(255, 255, 255, 0.14);
	border: 1px solid rgba(255, 255, 255, 0.18);
	color: #fff;
	font-family: inherit;
}

/* 注意事项块使用琥珀色边框/背景，视觉上区分于普通说明块，
   提示被试需要认真阅读确认事项 */
.instruction-panel__notices {
	border-color: rgba(245, 158, 11, 0.36);
	background: rgba(245, 158, 11, 0.08);
}
</style>
