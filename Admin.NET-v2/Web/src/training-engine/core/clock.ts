/**
 * 高精度时钟工具函数集（科研级计时）。
 *
 * 🎯 心理学实验对计时精度要求极高（毫秒级），传统 Date.now() 受系统时钟调整和
 * 浏览器计时器节流影响，不适合 Trial 级计时。
 *
 * ✅ 本模块统一使用 performance.now() —— 单调递增的高精度时间源，
 * 配合 requestAnimationFrame（rAF）回调，在帧边界同步，实现亚毫秒级精度。
 *
 * 📘 关键设计决策：
 * - 训练路径禁止使用 Date.now()、setTimeout/setInterval 做 Trial 计时
 * - rAF 在浏览器标签页后台时会被自动暂停——这正是我们需要的：后台页不产生有效数据
 * - setTimeout 最小精度 ~4ms，后台页被节流到 >=1000ms，完全不可接受
 *
 * 📘 TypeScript 语法：
 * - `(): number => ...` 是箭头函数，省略 return 关键字时单行表达式直接返回
 * - `Promise<number>` 是泛型（Generic），表示一个 resolve 值为 number 类型的 Promise
 * - `async/await` 是异步编程语法糖，async 函数返回 Promise，await 等待 Promise 完成
 *
 * 📘 performance.now() 返回 DOMHighResTimeStamp（浮点数毫秒），
 * 精度可达微秒级（取决于硬件），且不受系统时间调整影响（单调递增）。
 */

/** 返回当前高精度时间戳（performance 域）。等价于 performance.now() 的简写封装。 */
export const now = (): number => performance.now();

/**
 * 等待下一帧回调，返回该帧的时间戳。
 *
 * 利用 requestAnimationFrame（rAF）的机制：浏览器在每次重绘前调用 rAF 回调，
 * 回调参数是当前帧的精确时间戳（与 performance.now() 同域）。
 *
 * 🎯 rAF 的三个优势：
 * 1. 与显示器刷新率同步（通常 60Hz ~ 16.67ms 一帧），避免不必要的 CPU 空转
 * 2. 帧时间戳精确到微秒级（硬件依赖），适合实验计时
 * 3. 后台标签页自动暂停，符合质控要求
 *
 * @returns Promise，resolve 值为下一帧的 DOMHighResTimeStamp
 */
export const nextFrame = (): Promise<number> =>
	new Promise<number>((resolve) => {
		requestAnimationFrame((t) => resolve(t));
	});

/**
 * 等到 performance 时间轴达到 targetTime（含）。
 * 使用 rAF 轮询循环，避免 setTimeout 在后台页被节流导致计时漂移失控。
 *
 * ⚠️ 边界处理：若首帧时间戳已超过 targetTime（说明调用时 target 已过），
 * 直接返回当前帧时间戳，不再多等一帧造成不必要延迟。
 *
 * @param targetTime - 目标时刻（performance.now 域）
 * @returns 到达目标后的实际帧时间戳
 */
export const waitUntilFrame = async (targetTime: number): Promise<number> => {
	let frameTime = await nextFrame();
	// 防止 target 已过仍多等一帧：若首帧已过 target 直接返回
	while (frameTime < targetTime) {
		frameTime = await nextFrame();
	}
	return frameTime;
};

/**
 * 高精度延迟函数。
 *
 * 短延迟优先用 rAF 对齐帧边界；长延迟（如 ISI > 16.67ms）同样用 rAF 尾段对齐，
 * 始终不依赖 setTimeout 或 Date.now。
 *
 * 🎯 实现策略：
 * - 计算目标时刻 = 当前 + ms
 * - 委托 waitUntilFrame 循环等待
 * - 返回实际到达时刻，供调用方计算真实延迟偏差
 *
 * @param ms - 期望延迟的毫秒数（0 或负数时立即返回）
 * @returns 实际到达时刻（performance.now 域）
 */
export const delayMs = async (ms: number): Promise<number> => {
	if (ms <= 0) return now();
	return waitUntilFrame(now() + ms);
};
