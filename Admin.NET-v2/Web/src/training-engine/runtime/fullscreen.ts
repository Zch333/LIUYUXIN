/**
 * 全屏管理工具集。
 *
 * 🧠 为什么训练需要全屏？
 * 1. **环境控制**：全屏模式下被试无法看到浏览器 UI（地址栏、书签栏、其他 Tab），
 *    减少外部干扰，保证实验环境的标准化
 * 2. **防作弊**：退出全屏时触发质控事件，记录 Trial 无效，防止被试切出去查答案
 * 3. **刺激呈现一致性**：全屏下浏览器行为更可预测（不会因为窗口尺寸变化影响刺激布局）
 *
 * 🎯 降级策略：
 * 全屏请求可能被用户拒绝或浏览器策略阻止（如用户手势要求）。
 * 此时训练**不中断**——降级为窗口模式继续运行，稳定性优先。
 * 但退出全屏事件仍会被记录在质控计数器中。
 *
 * 📘 TypeScript 语法：
 * - `Promise<boolean>` 表示 resolve 的值为 boolean 类型
 * - `async/await` 简化 Promise 处理：async 函数内的 await 等待 Promise resolve
 * - `try/catch` 捕获并处理异常，这里全屏被拒绝不是程序错误，只是退化为窗口模式，
 *   所以 catch 中 silently 处理（返回 false）
 * - `document.fullscreenElement` 返回当前全屏元素（没有则为 null），
 *   是判断是否处于全屏状态的权威方式
 * - `document.exitFullscreen()` 退出全屏的异步 API
 * - `fullscreenchange` 事件在进入/退出全屏时触发，是标准的事件接口
 *
 * @see MDN Fullscreen API: https://developer.mozilla.org/en-US/docs/Web/API/Fullscreen_API
 */

/**
 * 请求进入全屏模式。
 *
 * @param el - 要全屏显示的元素（默认为 document.documentElement，即整个页面）
 * @returns 是否成功进入全屏（false = 用户拒绝或浏览器不支持）
 */
export const enterFullscreen = async (el: HTMLElement = document.documentElement) => {
	if (document.fullscreenElement || !el.requestFullscreen) return false;
	try {
		await el.requestFullscreen();
		return true;
	} catch {
		// 用户拒绝/浏览器策略：不抛错，训练可降级非全屏继续（稳定性优先）
		return false;
	}
};

/**
 * 退出全屏模式。
 */
export const exitFullscreen = async () => {
	if (!document.fullscreenElement) return;
	try {
		await document.exitFullscreen();
	} catch {
		/* ignore（退出全屏极少失败，即使失败也不影响训练继续运行） */
	}
};

/**
 * 监听全屏退出事件（用户按 ESC 或 F11 等方式退出全屏时触发）。
 *
 * 📘 注意：全屏 API 的 `fullscreenchange` 事件在**进入**和**退出**全屏时都会触发，
 * 所以我们要检查 `!document.fullscreenElement` 来确认是退出事件。
 *
 * @param callback - 退出全屏时的回调函数（将触发质控计数）
 * @returns 清理函数（调用后移除监听）
 */
export const onFullscreenExit = (callback: () => void) => {
	const handler = () => {
		if (!document.fullscreenElement) callback();
	};
	document.addEventListener('fullscreenchange', handler);
	return () => document.removeEventListener('fullscreenchange', handler);
};
