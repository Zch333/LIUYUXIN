/**
 * 指针/点击响应监听模块。
 *
 * 🧠 对于需要鼠标点击/触摸响应的范式（如空间跨度中点击方块、情绪日志中勾选数字），
 * 使用 Pointer Events API 统一处理鼠标和触屏输入。
 *
 * 🎯 为什么使用 pointerdown 而不是 click？
 * - `click` 事件存在约 300ms 的延迟（移动端区分单击/双击的等待时间）
 * - `pointerdown` 在指针按下时立即触发，无延迟，对实验计时至关重要
 * - Pointer Events 统一了鼠标（mouse）、触屏（touch）和触控笔（pen）的输入
 *
 * 📘 TypeScript 语法：
 * - `PointerEvent` 是标准指针事件类型，继承自 MouseEvent
 * - `| undefined` 联合类型：返回值可能是 PointerEvent（有按键）或 undefined（超时）
 * - `window.clearTimeout(timer)` 取消超时计时器
 * - `window.addEventListener('pointerdown', handler, true)` 第三个参数 true
 *   表示在 capture 阶段捕获事件，比 bubble 阶段更早拦截
 *
 * @see Pointer Events API: https://developer.mozilla.org/en-US/docs/Web/API/PointerEvent
 */

/**
 * 等待用户点击（或触摸），超时返回 undefined。
 *
 * 🧠 用于空间跨度等可视化交互范式：
 * 用户不需要按键盘，而是用鼠标/手指点击屏幕上的目标。
 * 通过 global pointerdown 捕获（capture 阶段）确保不会丢失点击。
 *
 * 📘 函数返回 Promise<PointerEvent | undefined>：
 * - 有点击 → resolve(event)，调用方可以从 event 获取点击坐标等
 * - 超时 → resolve(undefined)，调用方据此标记超时 Trial
 *
 * @param timeoutMs - 等待超时（毫秒）
 * @returns Promise，点击时 resolve 事件对象，超时时 resolve undefined
 */
export const waitForClick = (timeoutMs: number) =>
	new Promise<PointerEvent | undefined>((resolve) => {
		let done = false;
		const finish = (event?: PointerEvent) => {
			if (done) return;
			done = true;
			window.removeEventListener('pointerdown', handler, true);
			window.clearTimeout(timer);
			resolve(event);
		};
		const handler = (event: PointerEvent) => finish(event);
		const timer = window.setTimeout(() => finish(), timeoutMs);
		window.addEventListener('pointerdown', handler, true);
	});
