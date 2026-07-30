/**
 * 页面可见性监听模块。
 *
 * 🧠 训练过程中监测两类导致数据无效的页面状态变化：
 *
 * 1. **页面不可见（Visibility Hidden）**：通过 `document.visibilityState` API 检测。
 *    用户切换到其他 Tab、最小化浏览器窗口、或锁屏时触发。
 *    → 此时屏幕内容被试不可见，当前 Trial 数据无效。
 *    → 与切屏（Tab Switch）对应同一物理事件。
 *
 * 2. **页面失焦（Window Blur）**：通过 `window.blur` 事件检测。
 *    用户点击了其他窗口（非浏览器 Tab，而是打开其他应用程序）时触发。
 *    → 失焦不等同于页面不可见（例如用户点击了浏览器菜单），但也可能表示注意力转移。
 *    → 比 visibilityChange 更敏感（触发更频繁），可能产生误报，故作为独立计数。
 *
 * 🎯 为什么监听两个不同的事件？
 * - `visibilitychange`：确切表示页面内容不可见（切 Tab），数据**一定**无效
 * - `blur`：表示窗口失去焦点，可能包含误报（用户只是点击了浏览器菜单栏），
 *   但仍值得记录——如果失焦频繁发生，可能反映设备性能问题或环境干扰
 *
 * 📘 TypeScript 语法：
 * - `() => void` 是"无参数、无返回值"的函数类型签名
 * - `document.addEventListener(event, handler)` 是标准的 DOM 事件注册方式
 * - 返回的清理函数（cleanup function）用于在组件卸载或训练结束时解除监听，
 *   防止内存泄漏和重复绑定（见 training-guards.ts 的 dispose 模式）
 *
 * @param onHidden - 页面变为不可见时的回调（必选，触发切屏计数）
 * @param onBlur - 窗口失焦时的回调（可选，触发失焦计数）
 * @returns 一个清理函数（调用后移除所有监听）
 */
export const watchVisibility = (onHidden: () => void, onBlur?: () => void) => {
	const visibilityHandler = () => {
		if (document.visibilityState === 'hidden') onHidden();
	};
	const blurHandler = () => onBlur?.();
	document.addEventListener('visibilitychange', visibilityHandler);
	window.addEventListener('blur', blurHandler);
	return () => {
		document.removeEventListener('visibilitychange', visibilityHandler);
		window.removeEventListener('blur', blurHandler);
	};
};
