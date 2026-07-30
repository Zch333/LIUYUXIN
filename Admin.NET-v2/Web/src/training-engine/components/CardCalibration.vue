<template>
	<!-- 卡片校准组件（Card Calibration）
	     训练前用于校准屏幕物理尺寸的工具——让被试将屏幕上的蓝色矩形
	     调整为与标准银行卡/校园卡完全等大，从而计算像素与毫米的换算比例。
	     
	     🧠 为什么需要屏幕校准：
	     - 认知实验中，刺激的物理尺寸（毫米）比像素尺寸更一致
	     - 不同显示器、分辨率和 DPI 下，同样像素数的刺激差异很大
	     - 校准后，刺激呈现可以"毫米"为单位统一，确保刺激视觉角度一致
	     
	     💳 标准卡片尺寸：使用 ISO/IEC 7810 ID1 规格（银行卡标准）
	     - 宽度：85.60 mm
	     - 高度：53.98 mm
	     
	     📘 Vue 3 语法：
	     - v-model="rectWidthPx" 双向绑定滑块值，<el-slider> 是 Element Plus 的滑块组件
	     - computed() 计算属性：依赖其他响应式数据自动更新
	     - window.screen.width/height 是纯浏览器 API，非 Vue 特有
	     
	     📘 TypeScript 语法：
	     - `computed(() => ...)` 返回一个只读的响应式引用（ref）
	     - `devicePixelRatio` 是物理像素 / CSS 像素的比例，高清屏 > 1 -->
	<div class="xy-calib">
		<p class="xy-calib__tip">
			请取出一张标准银行卡/校园卡贴在屏幕上，拖动滑块使蓝色矩形与卡片<strong>完全等大</strong>后点击"完成校准"。
		</p>
		<div class="xy-calib__card" :style="{ width: rectWidthPx + 'px', height: rectHeightPx + 'px' }">
			<span class="xy-calib__hint">≈ {{ (rectWidthPx / (pixelsPerMmPreview || 1)).toFixed(1) }} mm 宽</span>
		</div>
		<el-slider v-model="rectWidthPx" :min="120" :max="900" :step="1" />
		<div class="xy-calib__actions">
			<el-button @click="skip">跳过（标记未校准）</el-button>
			<el-button type="primary" @click="confirm">完成校准</el-button>
		</div>
	</div>
</template>

<script setup lang="ts">
/**
 * 卡片校准组件。
 *
 * 通过物理卡片比对，计算屏幕的"像素每毫米（pixelsPerMm）"换算率。
 * 校准结果是一个 CalibrationSnapshot 对象，包含像素换算率、屏幕规格等信息。
 *
 * 📘 Vue 3 语法：
 *   `<script setup lang="ts">` 是 Composition API 的终极语法糖。
 *   所有顶级的 import、变量、函数都会自动暴露给模板。
 *   注意 Props 和 Emits 需要使用 `defineProps` / `defineEmits` 显式声明。
 *
 * 📘 TypeScript 语法：
 *   `computed(() => Math.round(rectWidthPx.value * ASPECT))` 中的 `.value` 是因为：
 *   - ref 和 computed 在 `<script setup>` 中需要 `.value` 访问
 *   - 在模板中会自动解包，不需要 `.value`
 */
import { computed, ref } from 'vue';
import {
	ID1_CARD_WIDTH_MM,
	ID1_CARD_HEIGHT_MM,
	computePixelsPerMm,
	noneCalibration,
	type CalibrationSnapshot,
} from '../core/calibration';

/** 本组件向外 emit 校准结果，父组件负责持久化存储 */
const emit = defineEmits<{ (e: 'done', snapshot: CalibrationSnapshot): void }>();

/**
 * ID1 卡片宽高比（53.98 / 85.60），用于保持蓝色矩形的准确形状。
 * 之所以用高度/宽度而不是反过来，是因为滑块控制宽度（水平滑动更自然），高度由比例自动计算。
 */
const ASPECT = ID1_CARD_HEIGHT_MM / ID1_CARD_WIDTH_MM;

/**
 * 校准矩形宽度（像素），由滑块控制，范围 120~900px。
 * ref() 创建响应式基本类型值，初始值 320px 约等于 85.6mm 在中等 DPI 屏幕上的像素数。
 */
const rectWidthPx = ref(320);

/**
 * 根据宽高比自动计算矩形高度。
 * computed() 是计算属性——依赖的 rectWidthPx 变化时自动重新计算。
 * 与 watch 不同，computed 有缓存：只有依赖变化时才重新计算。
 */
const rectHeightPx = computed(() => Math.round(rectWidthPx.value * ASPECT));

/**
 * 实时预览：根据当前滑块位置的宽度估算 pixelsPerMm。
 * 用于显示"≈ XX.X mm 宽"的实时提示。
 */
const pixelsPerMmPreview = computed(() => computePixelsPerMm(rectWidthPx.value));

/**
 * 确认校准——构造校准快照并 emit 给父组件。
 * 校准快照包含：像素/毫米换算率、设备像素比、屏幕尺寸、校准时间戳。
 */
const confirm = () => {
	emit('done', {
		rectWidthPx: rectWidthPx.value,
		pixelsPerMm: computePixelsPerMm(rectWidthPx.value),
		devicePixelRatio: window.devicePixelRatio || 1,
		screenWidth: window.screen?.width ?? 0,
		screenHeight: window.screen?.height ?? 0,
		calibratedAt: new Date().toISOString(),
		source: 'card',
	});
};

/**
 * 跳过校准——向父组件发送"未校准"标记。
 * 使用 noneCalibration() 返回一个标记为未校准的 snapshot。
 * 跳过校准的后果：刺激可能在不同屏幕上有不统一的视觉尺寸。
 */
const skip = () => emit('done', noneCalibration());
</script>

<style scoped>
.xy-calib {
	max-width: 960px;
	margin: 0 auto;
	text-align: center;
}
.xy-calib__card {
	margin: 24px auto;
	border: 2px solid #409eff;
	border-radius: 10px;
	background: rgba(64, 158, 255, 0.08);
	display: flex;
	align-items: center;
	justify-content: center;
}
.xy-calib__hint {
	color: #409eff;
	font-size: 12px;
}
.xy-calib__actions {
	margin-top: 16px;
	display: flex;
	gap: 12px;
	justify-content: center;
}
</style>
