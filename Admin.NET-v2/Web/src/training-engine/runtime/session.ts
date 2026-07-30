/**
 * 训练 Session（会话）生命周期管理。
 *
 * 🧠 一次训练 Session 的完整生命周期：
 * 1. startTrainingSession()：调后端 API 创建 Session 记录，获取配置、Token 等
 * 2. 执行 Trial 循环（runKeyTrial / 各范式自己的 Trial 运行逻辑）
 * 3. finishTrainingSession()：汇总 Trials、计算签名、上传数据到后端
 *
 * 🎯 Session 上下文（TrainingSessionContext）贯穿整个训练过程，
 * 存储了后端返回的配置、自适应难度推荐、HMAC 会话令牌等关键数据。
 *
 * 📘 TypeScript 语法：
 * - `as` 类型断言（Type Assertion）：告诉编译器"我知道这个表达式的类型比你推断的更具体"
 * - `??` 空值合并：`a ?? b` 当 a 为 null/undefined 时取 b，否则取 a
 * - `typeof x === 'string'` 运行时类型守卫（Type Guard），
 *   在 if 块内 TypeScript 会自动收窄类型（type narrowing）
 * - `Record<string, unknown>` 表示"键为字符串、值为 unknown 的对象"，
 *   unknown 比 any 安全，因为使用时必须进行类型检查
 */

import { xinyiApi, type XinyiRecord } from '/@/api/xinyi';
import { parseRecommendedDifficulty, type BackendDifficultyRecommendation } from '../core/adaptive';
import { now } from '../core/clock';
import {
	optionalLosslessXinyiId,
	requireLosslessXinyiId,
	type LosslessXinyiId,
} from '/@/utils/xinyi-id';
import { summarizeTrials } from '../core/scoring';
import type { XyTrial } from '../types/trial';
import { ensureTrialSigningAvailable, ensureTrialSigningEnvironment, signTrials } from './integrity';
import { uploadTrainingSession } from './uploader';

/**
 * 训练 Session 上下文 —— 在一次训练的整个生命周期中携带的状态。
 *
 * @property sessionId - 后端 Session 主键
 * @property participantId - 训练被试 ID
 * @property taskId - 任务记录主键
 * @property taskType - 任务类型编码（与后端 TaskType 枚举对应）
 * @property taskName - 任务名称（UI 展示用）
 * @property paramsJson - 任务参数的 JSON 原文（含 Trial 数、时间参数等）
 * @property difficultyRuleJson - 难度规则配置 JSON
 * @property recommendedDifficultyJson - 后端自适应难度推荐的 JSON 原文
 * @property recommendedDifficulty - 解析后的难度推荐对象
 * @property sessionToken - HMAC 会话令牌（仅内存存在，不落盘防泄露）
 * @property startTime - Session 开始时间（ISO 8601）
 */
export interface TrainingSessionContext {
	sessionId: LosslessXinyiId;
	participantId: LosslessXinyiId;
	taskId: LosslessXinyiId;
	taskType: number;
	taskName?: string;
	paramsJson?: string;
	difficultyRuleJson?: string;
	/** 后端自适应难度推荐 JSON 原文 */
	recommendedDifficultyJson?: string;
	/** 解析后的推荐（主路径） */
	recommendedDifficulty?: BackendDifficultyRecommendation | null;
	/** 当次 HMAC sessionToken（仅内存，不落盘） */
	sessionToken?: string;
	startTime: string;
}

/**
 * 开始一次训练 Session：调后端 API 创建会话记录，获取配置和令牌。
 *
 * 🧠 此函数是训练流程的入口点。
 * 调后端 `XyTrainingController.StartSession` 或等效 API，创建 Session 记录，
 * 返回该 Session 的各种配置参数和 HMAC 会话令牌。
 *
 * 📘 `as` 类型断言在此处将后端通用返回记录转换为 XinyiRecord，
 * 因为我们知道该 API 的返回值结构。类型断言不做运行时检查，
 * 仅编译期告知编译器，所以需确保后端 API 确实返回了这些字段。
 *
 * @param taskType - 任务类型编码
 * @param taskId - 可选，任务记录 ID（0 表示由后端自动分配）
 * @returns Session 上下文
 */
export const startTrainingSession = async (taskType: number, taskId: unknown = 0): Promise<TrainingSessionContext> => {
	// 正式训练必须能在浏览器端生成 HMAC；先预检，避免创建无法完成的孤儿 Session。
	ensureTrialSigningEnvironment();
	const requestedTaskId = optionalLosslessXinyiId(taskId, 'taskId');
	const session = await xinyiApi.startSession({ taskId: requestedTaskId, taskType });
	const record = session as XinyiRecord;
	const recommendedDifficultyJson =
		typeof record.recommendedDifficultyJson === 'string' ? record.recommendedDifficultyJson : undefined;
	const sessionToken = ensureTrialSigningAvailable(
		typeof record.sessionToken === 'string' ? record.sessionToken : undefined
	);
	return {
		sessionId: requireLosslessXinyiId(record.sessionId, 'sessionId'),
		participantId: requireLosslessXinyiId(record.participantId, 'participantId'),
		taskId: requireLosslessXinyiId(record.taskId ?? requestedTaskId, 'taskId'),
		taskType: Number(record.taskType ?? taskType),
		taskName: typeof record.taskName === 'string' ? record.taskName : undefined,
		paramsJson: typeof record.paramsJson === 'string' ? record.paramsJson : undefined,
		difficultyRuleJson: typeof record.difficultyRuleJson === 'string' ? record.difficultyRuleJson : undefined,
		recommendedDifficultyJson,
		recommendedDifficulty: parseRecommendedDifficulty(recommendedDifficultyJson),
		sessionToken,
		startTime: typeof record.startTime === 'string' ? record.startTime : new Date().toISOString(),
	};
};

/**
 * 解析任务参数 JSON，返回配置对象。
 *
 * 📘 TypeScript 语法：`Record<string, unknown>` 是索引签名类型，
 * 表示一个"键为 string、值为 unknown"的对象。unknown 是类型安全的 any：
 * 不能直接调用 unknown 值上的方法，必须先通过 typeof 检查或类型断言。
 *
 * @param paramsJson - JSON 字符串（可能为空/未定义）
 * @returns 解析后的参数对象（可能为空对象）
 */
export const parseTaskParams = (paramsJson?: string): Record<string, unknown> => {
	if (!paramsJson) return {};
	try {
		return JSON.parse(paramsJson);
	} catch {
		return {};
	}
};

/**
 * 从参数对象中读取数字型参数（支持多个键名尝试）。
 *
 * 🎯 支持多个键名是因为不同版本的配置可能使用不同的字段名
 * （如 totalTrials、trialCount、trialsPerSession），
 * 按优先级逐个尝试，提高兼容性。
 *
 * @param params - 参数对象
 * @param keys - 要尝试的键名数组（按优先级排序）
 * @param fallback - 所有键都不存在或非正数时的默认值
 * @returns 正数值或 fallback
 */
export const readNumberParam = (params: Record<string, unknown>, keys: string[], fallback: number) => {
	for (const key of keys) {
		const value = Number(params[key]);
		if (Number.isFinite(value) && value > 0) return value;
	}
	return fallback;
};

/**
 * 从参数对象中读取字符串型参数（支持多个键名尝试）。
 *
 * @param params - 参数对象
 * @param keys - 要尝试的键名数组
 * @param fallback - 默认值
 * @returns 字符串值或 fallback
 */
export const readStringParam = (params: Record<string, unknown>, keys: string[], fallback = '') => {
	for (const key of keys) {
		const value = params[key];
		if (typeof value === 'string' && value.trim()) return value.trim();
		if (typeof value === 'number' && Number.isFinite(value)) return String(value);
	}
	return fallback;
};

/**
 * 生成训练场景的随机数种子。
 *
 * 🧠 种子策略：若配置中指定了 randomSeed，优先使用（保证确定性）；
 * 否则使用 "scope:sessionId:taskId:startTime" 的组合（保证每次训练不同，
 * 但可通过 sessionId 和 startTime 回溯重建序列）。
 *
 * @param session - Session 上下文
 * @param params - 任务参数
 * @param scope - 场景标记（如 'nback'、'stroop'）
 * @returns 种子字符串
 */
export const trainingSeed = (session: TrainingSessionContext | undefined, params: Record<string, unknown>, scope: string) =>
	readStringParam(params, ['randomSeed', 'seed'], `${scope}:${session?.sessionId ?? 'practice'}:${session?.taskId ?? 0}:${session?.startTime ?? 'local'}`);

/**
 * 手动创建一个 XyTrial 对象（非键盘范式使用）。
 *
 * 🧠 对于非键盘范式（如情绪日志中用户选择数字、空间跨度中点击方块），
 * 不能使用 runKeyTrial 的通用流程，而是通过 UI 收集响应后手动构造 Trial。
 *
 * 📘 参数解构：`{ taskId, trialIndex, ... }: { ... }` 是命名参数模式，
 * 函数接受一个对象参数，通过解构赋值提取各字段。优点是：
 * - 调用处参数名自文档化（调用处写 `{ trialIndex: 5 }` 而不是 `createManualTrial(undefined, 5, ...)`）
 * - 可选参数不需要在中间位置补 undefined
 * - 类型安全（IDE 可以提示各字段名和类型）
 *
 * @param input - 命名参数对象
 * @returns 构造好的 XyTrial 对象
 */
export const createManualTrial = (input: {
	taskId?: LosslessXinyiId | 0;
	trialIndex?: number;
	trialType: string;
	difficultyLevel: string;
	stimulusType: string;
	stimulusContent: string;
	stimulusPayloadJson?: string;
	scheduledShowTime?: number;
	actualShowTime?: number;
	responseTime?: number;
	reactionTimeMs?: number;
	keyPressed?: string;
	isCorrect?: boolean;
	isTimeout?: boolean;
	isValidTrial?: boolean;
	invalidReason?: string;
}): XyTrial => {
	const scheduledShowTime = input.scheduledShowTime ?? input.actualShowTime ?? now();
	const actualShowTime = input.actualShowTime ?? scheduledShowTime;
	const responseTime = input.responseTime ?? now();
	const reactionTimeMs = input.reactionTimeMs ?? Math.max(0, responseTime - actualShowTime);

	return {
		taskId: input.taskId,
		trialIndex: input.trialIndex ?? 1,
		trialType: input.trialType,
		difficultyLevel: input.difficultyLevel,
		stimulusType: input.stimulusType,
		stimulusContent: input.stimulusContent,
		stimulusPayloadJson: input.stimulusPayloadJson,
		scheduledShowTime,
		actualShowTime,
		timingErrorMs: actualShowTime - scheduledShowTime,
		responseTime,
		reactionTimeMs,
		keyPressed: input.keyPressed,
		isCorrect: input.isCorrect ?? true,
		isTimeout: input.isTimeout ?? false,
		isFocusLost: false,
		isVisibilityHidden: false,
		isFullscreenExit: false,
		isLongFrame: false,
		isValidTrial: input.isValidTrial ?? true,
		invalidReason: input.invalidReason,
	};
};

/**
 * 完成训练 Session：数据汇总 → 完整性签名 → 上传。
 *
 * 🧠 执行顺序：
 * 1. summarizeTrials() 计算汇总统计
 * 2. 强制校验 sessionToken，并计算 HMAC-SHA256 完整性签名
 * 3. 调 uploadTrainingSession() 上传数据（含缓存重试机制）
 *
 * @param session - Session 上下文
 * @param trials - 本次 Session 的所有 Trial 数据
 * @param qualityTelemetry - 质控遥测数据（如各事件计数、帧率统计等）
 * @returns upload 是否成功（true=成功；false=已缓存待重试）
 */
export const finishTrainingSession = async (
	session: TrainingSessionContext,
	trials: XyTrial[],
	qualityTelemetry: Record<string, unknown> = {}
) => {
	const summary = summarizeTrials(trials);
	const sessionToken = ensureTrialSigningAvailable(session.sessionToken);
	// v2 摘要须含质控标记 + 难度，与后端 XyTrialIntegrity.TrialDigest 同构
	const integritySignature = await signTrials(
		sessionToken,
		session.sessionId,
		summary.totalTrialsCount,
		summary.correctTrialsCount,
		trials.map((t) => ({
			trialIndex: t.trialIndex ?? 0,
			reactionTimeMs: t.reactionTimeMs ?? 0,
			isCorrect: !!t.isCorrect,
			isTimeout: !!t.isTimeout,
			isFocusLost: !!t.isFocusLost,
			isVisibilityHidden: !!t.isVisibilityHidden,
			isFullscreenExit: !!t.isFullscreenExit,
			isLongFrame: !!t.isLongFrame,
			isValidTrial: t.isValidTrial !== false,
			difficultyLevel: t.difficultyLevel ?? '',
		}))
	);
	return uploadTrainingSession({
		sessionId: session.sessionId,
		participantId: session.participantId,
		taskId: session.taskId,
		startTime: session.startTime,
		endTime: new Date().toISOString(),
		...summary,
		qualityTelemetryJson: JSON.stringify(qualityTelemetry),
		integritySignature,
		trials,
	});
};
