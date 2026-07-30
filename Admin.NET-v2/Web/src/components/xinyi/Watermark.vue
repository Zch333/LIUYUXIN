<template>
	<!-- 心忆轻训水印组件（Watermark）
	     覆盖在整个页面上的半透明文字水印，用于：
	     1. 防截图泄露（水印包含用户自定义文字 + 当前时间）
	     2. 版权声明（默认显示"心忆轻训"）
	     3. 操作追溯（时间戳精确到秒）
	     
	     🎯 设计：
	     - Canvas 绘制（非 CSS 伪元素），支持任意旋转角度
	     - 每 60 秒自动刷新时间戳
	     - 窗口 resize 时重绘适配
	     - pointer-events: none 允许点击穿透到下层内容
	     
	     📘 Vue 3 语法：
	     - ref() 用于引用 DOM 元素（<canvas ref="canvasRef" />）
	     - onMounted / onUnmounted 生命周期钩子，管理定时器和事件监听
	     - window.setInterval / addEventListener 清理是防止内存泄漏的关键 -->
	<canvas ref="canvasRef" class="xinyi-watermark" />
</template>

<script lang="ts" setup name="XinyiWatermark">
import { onMounted, onUnmounted, ref } from 'vue';

/**
 * 水印组件。
 * 使用 Canvas 2D API 绘制全屏水印文字，支持自定义文本内容和实时时间戳。
 *
 * @prop text - 水印文案（默认"心忆轻训"），通常为当前登录用户名
 *
 * 📘 Vue 3 Composition API：
 *   ref<HTMLCanvasElement | undefined>() 是泛型 ref，指定引用类型为 HTMLCanvasElement。
 *   初始值为 undefined（模板渲染前引用不存在）。
 *   在 onMounted 中，canvasRef.value 已绑定到 <canvas> DOM 元素。
 *
 * 📘 TypeScript 语法：
 *   `window.devicePixelRatio || 1`：高清屏（Retina）的物理像素/CSS 像素比。
 *   Canvas 需要以物理像素尺寸绘制才能在高清屏上清晰显示。
 *   `ctx.scale(dpr, dpr)` 让后续所有绘图操作自动缩放。
 */
const props = defineProps<{ text?: string }>();
const canvasRef = ref<HTMLCanvasElement>();
/** 定时器引用，组件卸载时清理 */
let timer: number | undefined;

/**
 * 核心绘制函数。
 * 在 Canvas 上绘制斜向排列的水印文字（-18 度旋转）。
 *
 * 🎨 水印策略：
 * - 全局透明度 0.1（极低可见度，不影响正文阅读）
 * - 旋转 -18 度（斜向文字更难被截屏工具去除）
 * - 280px 水平间隔 × 120px 垂直间隔，确保全屏覆盖
 */
const draw = () => {
	const canvas = canvasRef.value;
	if (!canvas) return;
	const dpr = window.devicePixelRatio || 1;
	canvas.width = window.innerWidth * dpr;
	canvas.height = window.innerHeight * dpr;
	canvas.style.width = `${window.innerWidth}px`;
	canvas.style.height = `${window.innerHeight}px`;
	const ctx = canvas.getContext('2d');
	if (!ctx) return;
	ctx.clearRect(0, 0, canvas.width, canvas.height);
	ctx.scale(dpr, dpr);
	ctx.globalAlpha = 0.1;
	ctx.font = '14px sans-serif';
	ctx.fillStyle = '#303133';
	ctx.rotate((-18 * Math.PI) / 180);
	const content = `${props.text || '心忆轻训'} ${new Date().toLocaleString()}`;
	for (let x = -window.innerWidth; x < window.innerWidth * 2; x += 280) {
		for (let y = 0; y < window.innerHeight * 2; y += 120) ctx.fillText(content, x, y);
	}
};

onMounted(() => {
	draw();
	/** 窗口 resize 时重新绘制水印 */
	window.addEventListener('resize', draw);
	/**
	 * 每 60 秒刷新水印的时间戳。
	 * 注意：setInterval 返回的是 number（浏览器定时器 ID），非 Node.js 的 Timeout 对象。
	 */
	timer = window.setInterval(draw, 60_000);
});

onUnmounted(() => {
	/** 清理：移除 resize 监听 + 清除定时器，防止内存泄漏 */
	window.removeEventListener('resize', draw);
	if (timer) window.clearInterval(timer);
});
</script>

<style scoped>
.xinyi-watermark {
	position: fixed;
	inset: 0;
	z-index: 3000;
	pointer-events: none;
}
</style>
