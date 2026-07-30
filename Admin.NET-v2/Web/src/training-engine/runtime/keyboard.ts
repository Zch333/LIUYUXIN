/**
 * 键盘按键响应监听模块。
 *
 * 🧠 对于需要键盘响应的范式（N-back、情绪 Stroop、点探测），
 * 本模块提供统一的按键等待机制。关键设计：
 *
 * 1. **计时精确性**：使用 performance.now() 记录按键时间，
 *    不依赖 event.timeStamp（后者可能受系统时钟调整影响）
 *
 * 2. **超时检测准确性**：setTimeout 在后台标签页会被节流（Chrome 节流到
 *    最少 1000ms），导致超时误判。解决方案：
 *    - 超时触发后检查是否真的过了 deadline
 *    - 若未到 deadline，补设短时差 setTimeout（32ms 步长），继续等待
 *
 * 3. **按键捕获时机**：使用 capture 阶段（第三个参数 true）监听，
 *    在事件流的捕获阶段拦截，避免页面中其他事件处理器抢先调用
 *    preventDefault() 或 stopPropagation() 导致我们漏掉按键。
 *
 * 4. **小集合优化**：当 validCodes 长度 <= 4 时，用 Array.includes 替代
 *    Set 结构（实测小数据量时 Array.includes 更快，避免 Set 构造开销）。
 *
 * 📘 TypeScript 语法：
 * - `KeyboardEvent` 是 DOM 事件类型，包含按键事件的完整信息
 * - `event.code` 返回物理键的字符串标识（如 'KeyA'、'Digit1'），
 *   与键盘布局无关，适合做实验按键码。`event.key` 则返回字符（受键盘布局影响）
 * - `window.setTimeout` 返回 number 类型（计时器 ID），
 *   用于 clearTimeout 取消计时器
 * - `Promise<XyResponse>` 泛型 Promise，resolve 时传递 XyResponse 对象
 */

import { now } from '../core/clock';
import type { XyResponse } from '../types/response';

/**
 * 等待合法按键响应。
 *
 * 🧠 函数返回一个 Promise，在以下条件之一满足时 resolve：
 * 1. 用户按下 validCodes 中的某个键 → resolve({ keyPressed, responseTime, reactionTimeMs, isTimeout: false })
 * 2. 响应窗口超时 → resolve({ responseTime, reactionTimeMs: 0, isTimeout: true })
 *
 * 事件监听使用 capture 阶段（第三个参数 true），避免被页面其他事件处理器拦截。
 * 计时使用 performance.now() 而非 event.timeStamp，保证时间戳精度和单调性。
 *
 * @param validCodes - 允许的按键码数组（如 N-back 的 ['KeyJ', 'KeyF']）
 * @param startTime - 刺激实际呈现时刻（performance.now 域），用于计算反应时
 * @param timeoutMs - 响应窗口时长（毫秒），从 startTime 开始计算
 * @returns Promise<XyResponse> 包含按键信息和反应时
 */
export function waitForKeyResponse(validCodes: string[], startTime: number, timeoutMs: number): Promise<XyResponse> {
	return new Promise((resolve) => {
		let done = false;
		const deadline = startTime + Math.max(0, timeoutMs);
		// 小集合优化：validCodes.length <= 4 时直接用数组 includes（避免 Set 构造开销）
		const codeSet = validCodes.length <= 4 ? validCodes : null;

		/**
		 * 统一完成回调（无论按键还是超时，都通过此函数 resolve Promise）。
		 * 通过 done 标记防止重复 resolve（按键 + 超时同时触发的竞态）。
		 */
		const finish = (response: XyResponse) => {
			if (done) return;
			done = true;
			window.removeEventListener('keydown', handleKey, true);
			window.clearTimeout(timer);
			resolve(response);
		};

		/**
		 * 键盘事件处理器（capture 阶段）。
		 *
		 * event.preventDefault() 和 event.stopPropagation() 防止浏览器
		 * 默认行为干扰训练（如按空格滚动页面、按 F5 刷新、按方向键滚动）。
		 */
		const handleKey = (event: KeyboardEvent) => {
			const hit = codeSet ? codeSet.includes(event.code) : validCodes.includes(event.code);
			if (!hit) return;
			// 训练中禁止浏览器默认滚动/快捷键干扰
			event.preventDefault();
			event.stopPropagation();
			const responseTime = now();
			finish({
				keyPressed: event.code,
				responseTime,
				reactionTimeMs: Math.max(0, responseTime - startTime),
				isTimeout: false,
			});
		};

		/**
		 * 超时处理逻辑。
		 *
		 * 🧠 setTimeout 在后台标签页被浏览器节流（Chrome 最小 1000ms，
		 * Firefox 最小 1000ms），导致超时显著延迟。解决方案：
		 * 1. 超时触发后复检当前时间
		 * 2. 若未到 deadline，补设一个短间隔 setTimeout（32ms）
		 * 3. 如此反复直到真正到达 deadline
		 *
		 * 32ms ≈ 2 帧（@60Hz），在精度和性能间取得平衡。
		 */
		const onTimeout = () => {
			if (done) return;
			const t = now();
			// setTimeout 可能提前/延后：未到 deadline 则补等，避免假超时
			if (t < deadline) {
				timer = window.setTimeout(onTimeout, Math.min(32, deadline - t));
				return;
			}
			finish({
				responseTime: t,
				reactionTimeMs: 0,
				isTimeout: true,
			});
		};

		// 设置超时计时器
		let timer = window.setTimeout(onTimeout, Math.max(0, timeoutMs));
		// capture 阶段（true）监听，防止页面其它 handler 拦截
		window.addEventListener('keydown', handleKey, true);
	});
}
