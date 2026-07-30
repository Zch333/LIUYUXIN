import { now } from './clock';
import { scheduleStimulus, waitStimulusDuration } from './scheduler';
import {
	isValidTiming,
	qualityEventReasons,
	recordLongFrame,
	snapshotQuality,
	type QualityState,
} from './quality-control';
import { waitForKeyResponse } from '../runtime/keyboard';
import type { XyTrial } from '../types/trial';
import type { LosslessXinyiId } from '/@/utils/xinyi-id';

/**
 * 按键范式通用 Trial 运行参数。
 *
 * 🧠 所有需要键盘响应的范式（N-back、情绪 Stroop、点探测等）共享同一套运行机制：
 * 1. 等待 ISI → 2. 呈现刺激 → 3. 记录帧时刻 → 4. 维持刺激时长 → 5. 等待按键 →
 * 6. 清除刺激 → 7. 计算质控指标 → 8. 组装 XyTrial
 *
 * 📘 TypeScript 语法：`type RunKeyTrialOptions = { ... }` 定义匿名接口，
 * 就像把接口内联写在函数参数位置。适合一次性使用的类型定义，减少命名污染。
 *
 * @property correctCode - 当前 Trial 的正确按键码（如 N-back 匹配试次应为 'KeyJ' 表示"相同"）
 * @property validCodes - 所有允许的按键码数组（如 ['KeyJ', 'KeyF'] 表示"相同/不同"）
 * @property stimulusDurationMs - 刺激呈现时长
 * @property responseWindowMs - 按键响应窗口时长
 * @property isiMs - 刺激间间隔
 * @property show - 呈现刺激的回调函数（负责 DOM 操作，副作用外置）
 * @property clear - 清除刺激的回调函数
 * @property quality - 质控状态对象（记录失焦、切屏、长帧等事件计数）
 * @property target - 可选预分配 XyTrial 对象（对象池复用），避免每次 new 对象产生 GC 压力
 */
export type RunKeyTrialOptions = {
	taskId?: LosslessXinyiId | 0;
	trialIndex: number;
	trialType?: string;
	stimulusId?: LosslessXinyiId;
	difficultyLevel: string;
	stimulusType: string;
	stimulusContent: string;
	stimulusPayloadJson?: string;
	correctCode: string;
	validCodes: string[];
	stimulusDurationMs: number;
	responseWindowMs: number;
	isiMs: number;
	show: () => void;
	clear: () => void;
	quality: QualityState;
	/** 可选：写入预分配对象，降低 Trial 循环 GC（对象池） */
	target?: XyTrial;
};

/**
 * 运行单个按键范式的 Trial（N-back / Stroop / DotProbe 等复用）。
 *
 * 🧠 完整执行流程：
 * 1. `snapshotQuality(quality)` 记录质控基线计数
 * 2. `scheduleStimulus(isiMs)` 等待 ISI 间隔
 * 3. `show()` 呈现刺激（调用方负责 DOM 逻辑）
 * 4. `waitStimulusDuration()` 维持刺激，同时监听长帧
 * 5. `waitForKeyResponse()` 等待合法按键或超时
 * 6. `clear()` 清除刺激
 * 7. 比较质控快照，计算本 Trial 的质控事件差异
 * 8. 组装 XyTrial 对象返回
 *
 * 🎯 计时时序：
 *   scheduledShowTime = now() + isiMs      ← 计划时刻
 *   actualShowTime = await scheduleStimulus ← 实际帧时刻
 *   timingErrorMs = actualShowTime - scheduledShowTime  ← 计时偏差
 *
 * ⚠️ 注意呈现顺序：先记录 actualShowTime 再调用 show()，避免 show() 引发的
 * 同步布局（forced layout）污染时间戳。时间戳反映的是"帧开始时刻"，
 * 不是"DOM 更新完成时刻"。
 *
 * 📘 TypeScript 语法：`await` 等待 Promise resolve 后再继续执行，
 * 使异步代码看起来像同步流程。`?.` 可选链操作符：`onLongFrame?.(v)` 等效于
 * `if (onLongFrame) { onLongFrame(v); }` 的简写。
 *
 * @param options - 运行参数（含配置、回调、质控状态和可选对象池目标）
 * @returns 包含完整 Trial 数据的 XyTrial 对象（可能由对象池预分配）
 */
export async function runKeyTrial(options: RunKeyTrialOptions): Promise<XyTrial> {
	// step 1: 记录 Trial 开始前的质控计数器快照，以便 Trial 结束时计算增量
	const qualityBefore = snapshotQuality(options.quality);

	// step 2: ISI 等待 —— 计算计划呈现时刻并等待
	const scheduledShowTime = now() + options.isiMs;
	const actualShowTime = await scheduleStimulus(options.isiMs);

	// step 3: 呈现刺激 —— 先记实际时刻再 paint，减少 show() 同步布局对时间戳的污染
	options.show();

	// step 4: 维持刺激呈现并监测长帧
	await waitStimulusDuration(options.stimulusDurationMs, (frameDurationMs) =>
		recordLongFrame(options.quality, frameDurationMs)
	);

	// step 5: 监听键盘响应（合法按键或超时）
	const response = await waitForKeyResponse(options.validCodes, actualShowTime, options.responseWindowMs);

	// step 6: 清除刺激
	options.clear();

	// step 7: 计算质控事件 —— 对比 Trial 前后的计数器差异
	const isCorrect = !response.isTimeout && response.keyPressed === options.correctCode;
	const focusLost = options.quality.focusLostCount > qualityBefore.focusLostCount;
	const visibilityHidden = options.quality.visibilityHiddenCount > qualityBefore.visibilityHiddenCount;
	const fullscreenExit = options.quality.fullscreenExitCount > qualityBefore.fullscreenExitCount;
	const longFrame = options.quality.longFrameCount > qualityBefore.longFrameCount;
	const timingErrorMs = Math.abs(actualShowTime - scheduledShowTime);

	// step 8: 收集所有无效原因
	const invalidReasons = qualityEventReasons(qualityBefore, options.quality);
	if (!response.isTimeout && !isValidTiming(timingErrorMs, response.reactionTimeMs)) {
		invalidReasons.push('invalid_timing');
	}
	const isInvalid = invalidReasons.length > 0;

	// step 9: 组装 XyTrial —— 若提供了对象池 target 则写入预分配对象（零分配）
	const trial = options.target ?? ({} as XyTrial);
	trial.taskId = options.taskId;
	trial.trialIndex = options.trialIndex;
	trial.trialType = options.trialType;
	trial.stimulusId = options.stimulusId;
	trial.difficultyLevel = options.difficultyLevel;
	trial.stimulusType = options.stimulusType;
	trial.stimulusContent = options.stimulusContent;
	trial.stimulusPayloadJson = options.stimulusPayloadJson;
	trial.scheduledShowTime = scheduledShowTime;
	trial.actualShowTime = actualShowTime;
	trial.timingErrorMs = timingErrorMs;
	trial.responseTime = response.responseTime;
	trial.reactionTimeMs = response.reactionTimeMs;
	trial.keyPressed = response.keyPressed;
	trial.isCorrect = isCorrect;
	trial.isTimeout = response.isTimeout;
	trial.isFocusLost = focusLost;
	trial.isVisibilityHidden = visibilityHidden;
	trial.isFullscreenExit = fullscreenExit;
	trial.isLongFrame = longFrame;
	trial.isValidTrial = !isInvalid;
	trial.invalidReason = isInvalid ? invalidReasons.join(',') : undefined;
	return trial;
}
