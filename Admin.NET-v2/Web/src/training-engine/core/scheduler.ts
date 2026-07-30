import { nextFrame, now, waitUntilFrame } from './clock';

/**
 * 刺激呈现调度：在 ISI（刺激间间隔）结束后精确呈现下一个刺激。
 *
 * 🧠 实验流程：
 *   [刺激 A 清除] → [ISI 等待期] → [刺激 B 呈现]（本函数处理此步骤）
 * ISI 期间屏幕保持空白或注视点，给被试准备时间，也用于分离相邻 Trial 的神经响应。
 *
 * @param delayMs - ISI 时长（毫秒）。若 <= 0 表示不需要等待，直接等下一帧即可
 * @returns 实际呈现帧的时刻（performance.now 域）
 */
export async function scheduleStimulus(delayMs: number): Promise<number> {
	if (delayMs <= 0) return nextFrame();
	return waitUntilFrame(now() + delayMs);
}

/**
 * 维持刺激呈现指定时长，期间逐帧检测长帧事件。
 *
 * 🧠 实验流程（延续 scheduleStimulus）：
 *   [刺激呈现] → [维持 stimulusDurationMs] → [刺激清除]
 * 在维持期间，用户可以看到刺激并准备/执行按键响应。
 *
 * ⚠️ 长帧检测逻辑：如果在维持期间有一帧耗时 >50ms（<20fps），可能是 GC 抖动或
 * 系统负载瞬时过高——调用 onLongFrame 回调通知质控系统记录。
 * 这里采用"标记而非中断"策略：不回滚 Trial，只是记录异常供后续数据清洗用。
 * 稳定性优先：哪怕帧率波动也不中断训练流程。
 *
 * @param durationMs - 刺激持续时长（毫秒）。0 表示不等待立即返回（如点探测探针阶段）
 * @param onLongFrame - 可选回调，检测到长帧时调用，参数为实际帧时长
 * @returns 维持结束时的帧时间戳（performance.now 域）
 */
export async function waitStimulusDuration(
	durationMs: number,
	onLongFrame?: (frameDurationMs: number) => void
): Promise<number> {
	if (durationMs <= 0) return now();

	const endAt = now() + durationMs;
	let previousFrameTime = await nextFrame();
	if (previousFrameTime >= endAt) return previousFrameTime;

	while (previousFrameTime < endAt) {
		const frameTime = await nextFrame();
		const frameDuration = frameTime - previousFrameTime;
		// 长帧阈值 50ms：与 20fps 底线一致，标记而非中断（稳定性优先）
		if (frameDuration > 50) onLongFrame?.(frameDuration);
		previousFrameTime = frameTime;
	}
	return previousFrameTime;
}
