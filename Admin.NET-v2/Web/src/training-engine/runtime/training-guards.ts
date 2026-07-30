/**
 * 训练质控监听统一挂载工具。
 *
 * 🧠 一次训练过程中需要同时监听多类质控事件：
 * - 全屏退出（fullscreenchange）
 * - 页面可见性变化（visibilitychange）
 * - 窗口失焦（blur）
 *
 * 如果每个地方都自己 addEventListener，很容易出现：
 * - 重复挂载：同一监听器绑定多次，导致质控重复计数（假阳性）
 * - 忘记卸除：组件卸载后监听器仍存在，导致内存泄漏和幽灵计数
 *
 * ✅ 本模块解决这两个问题：
 * - 一次调用 attachTrainingGuards() 挂载所有质控监听
 * - 返回的 dispose 函数一次调用来解除所有监听
 * - 通过 disposed 标记防止重复 dispose（Failsafe）
 *
 * 📘 TypeScript 语法：
 * - `type ... = () => void` 定义函数类型别名
 * - `let disposed = false` 闭包变量：返回的函数"记住"了 disposed 的状态，
 *   这是 JavaScript 闭包（Closure）的典型运用
 * - 多个监听器用组合模式（Composite Pattern）统一管理生命周期
 */

import type { QualityState } from '../core/quality-control';
import { onFullscreenExit } from './fullscreen';
import { watchVisibility } from './visibility';

/** 训练质控监听拆卸函数类型：调用后移除所有已挂载的质控监听器 */
export type TrainingGuardsDispose = () => void;

/**
 * 统一挂载训练质控监听。
 *
 * 🧠 挂载以下监听器：
 * 1. 全屏退出 → quality.fullscreenExitCount++
 * 2. 页面不可见 → quality.visibilityHiddenCount++
 * 3. 窗口失焦 → quality.focusLostCount++
 *
 * ⚠️ 严禁重复调用而不 dispose：每次调用都会绑定新的监听器，
 * 如果不调用 dispose，旧监听器会泄漏并导致重复计数。
 * 建议调用模式：
 * ```
 * const guards = attachTrainingGuards(quality);
 * // ... 训练循环 ...
 * guards(); // 训练结束后一次性移除所有监听
 * ```
 *
 * @param quality - 质控状态对象（监听器直接修改其计数器）
 * @returns dispose 函数（调用后移除所有已挂载的监听器）
 */
export const attachTrainingGuards = (quality: QualityState): TrainingGuardsDispose => {
	const offFullscreen = onFullscreenExit(() => {
		quality.fullscreenExitCount++;
	});
	const offVisibility = watchVisibility(
		() => {
			quality.visibilityHiddenCount++;
		},
		() => {
			quality.focusLostCount++;
		}
	);
	let disposed = false;
	return () => {
		if (disposed) return; // 防重复调用
		disposed = true;
		offFullscreen();
		offVisibility();
	};
};
