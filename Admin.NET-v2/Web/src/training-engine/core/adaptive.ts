/**
 * 前端自适应难度调整（兜底策略，与后端 Domain/XyNBackAdaptive.cs 对齐）。
 *
 * 🧠 自适应训练（Adaptive Training）是认知训练的核心机制：
 * - 若被试在当前难度下表现好（正确率 >= 80%），系统自动提升难度（N+1）
 * - 若表现差（正确率 <= 50%），降低难度（N-1）
 * - 保持难度在被试的"挑战边缘"（边缘区），最大化训练效果
 *
 * 🎯 主路径应消费后端返回的 RecommendedDifficultyJson（由后端规则引擎计算）。
 * 本模块的纯函数仅在无后端推荐时作为前端兜底使用（如离线训练或练习模式）。
 *
 * 📘 TypeScript 语法：
 * - `Array<T>` 泛型数组类型，`T[]` 是等价的简写语法
 * - `values[i]!` 中的 `!` 是非空断言（Non-null Assertion），告诉编译器此处不会为
 *   undefined。仅在开发者 100% 确定的情况下使用，过度使用会削弱类型安全性。
 * - `??` 空值合并运算符：`a ?? b` 当 a 为 null/undefined 时返回 b，否则返回 a
 * - `||` 逻辑或：`a || b` 当 a 为 falsy（含 ''、0、false）时返回 b
 */

/** N-back 最小 N 值（1-back） */
export const NBACK_MIN_N = 1;
/** N-back 最大 N 值（3-back），研究显示超过 3-back 对青少年训练效果不显著 */
export const NBACK_MAX_N = 3;
/** 难度提升所需的连续达标次数（5 次连续的 >=80% 正确率） */
export const NBACK_UP_STREAK = 5;
/** 难度提升的正确率阈值 */
export const NBACK_UP_ACCURACY = 0.8;
/** 难度降低所需的连续不达标次数 */
export const NBACK_DOWN_STREAK = 3;
/** 难度降低的正确率阈值 */
export const NBACK_DOWN_ACCURACY = 0.5;

/**
 * 统计数组末尾连续满足条件的元素个数。
 *
 * 🧠 从数组末尾向前遍历，计数连续满足 predicate 的元素数量。
 * 遇到第一个不满足条件的元素立即停止。
 *
 * 📘 TypeScript 语法：`(v: number) => boolean` 是箭头函数类型签名，
 * 表示"接收 number 参数、返回 boolean 的函数"。用作数组遍历的回调类型。
 *
 * @param values - 数值数组（时间正序，最近的在末尾）
 * @param predicate - 判定函数，返回 true 表示"满足条件"
 * @returns 末尾连续满足条件的元素个数
 */
const countTrailingStreak = (values: number[], predicate: (v: number) => boolean): number => {
	let count = 0;
	for (let i = values.length - 1; i >= 0; i--) {
		if (predicate(values[i]!)) count++;
		else break;
	}
	return count;
};

/**
 * 根据单轮正确率快速调整 N-back 难度（兼容旧调用路径）。
 *
 * @param current - 当前 N 值
 * @param accuracy - 本轮正确率（0~1）
 * @returns 调整后的 N 值（范围 1~3）
 */
export const nextNBackLevel = (current: number, accuracy: number): number => {
	if (accuracy >= NBACK_UP_ACCURACY) return Math.min(current + 1, NBACK_MAX_N);
	if (accuracy <= NBACK_DOWN_ACCURACY) return Math.max(current - 1, NBACK_MIN_N);
	return current;
};

/**
 * 根据最近多轮正确率序列调整 N-back 难度。
 *
 * 🧠 与后端 XyNBackAdaptive.AdjustDifficulty 同构：
 * 使用多轮滑动窗口判定，比单轮判定更稳健（抗单轮波动）。
 *
 * @param currentN - 当前 N 值
 * @param recentAccuracyRates - 最近几轮（或多个 block）的正确率数组，**时间正序**
 *   （最新的在末尾）
 * @returns 调整后的 N 值
 */
export const adjustNBackFromRates = (currentN: number, recentAccuracyRates: number[]): number => {
	if (!recentAccuracyRates.length) return currentN;
	const upStreak = countTrailingStreak(recentAccuracyRates, (r) => r >= NBACK_UP_ACCURACY);
	if (upStreak >= NBACK_UP_STREAK && currentN < NBACK_MAX_N) return currentN + 1;
	const downStreak = countTrailingStreak(recentAccuracyRates, (r) => r <= NBACK_DOWN_ACCURACY);
	if (downStreak >= NBACK_DOWN_STREAK && currentN > NBACK_MIN_N) return currentN - 1;
	return currentN;
};

/**
 * 后端难度推荐接口（由 RecommendedDifficultyJson 解析而来）。
 *
 * 🧠 后端规则引擎（基于难度规则表 xy_difficulty_rule）计算更难度的综合推荐，
 * 包括 N 值调整、是否启用中性 Stroop、是否需要插入休息等。
 * 前端解析后据此配置后续 Trial Block。
 *
 * 📘 TypeScript 语法：`|` 在类型中表示联合类型（Union Type），
 * `number | undefined` 表示"要么是 number，要么是 undefined"。
 * `??` 空值合并：`a ?? b` 在 a 为 null/undefined 时取 b。
 *
 * @property careDegraded - 是否降级关怀模式（检测到情绪波动严重时启用）
 * @property useNeutralStroop - 是否使用中性词（非情绪词）Stroop 刺激
 * @property insertBreak - 是否插入休息
 */
export interface BackendDifficultyRecommendation {
	level: number;
	levelLabel?: string;
	careDegraded?: boolean;
	useNeutralStroop?: boolean;
	insertBreak?: boolean;
	reason?: string;
	source?: string;
	/** 兼容后端 PascalCase 序列化（C# 默认 JSON 属性为大写开头） */
	Level?: number;
	LevelLabel?: string;
	CareDegraded?: boolean;
	UseNeutralStroop?: boolean;
	InsertBreak?: boolean;
	Reason?: string;
	Source?: string;
}

/**
 * 解析后端 RecommendedDifficultyJson。
 *
 * 🎯 兼容两种 JSON 命名风格：
 * - camelCase（前端推荐，JSON.stringify 默认）
 * - PascalCase（C# 后端默认输出，如 `Newtonsoft.Json` 或 `System.Text.Json` 未配置
 *   camelCase 策略时）
 *
 * @param json - 后端返回的 JSON 字符串
 * @returns 规范化的推荐对象，无法解析时返回 null
 */
export const parseRecommendedDifficulty = (json?: string | null): BackendDifficultyRecommendation | null => {
	if (!json) return null;
	try {
		const raw = JSON.parse(json) as BackendDifficultyRecommendation;
		return {
			level: Number(raw.level ?? raw.Level ?? 0),
			levelLabel: raw.levelLabel ?? raw.LevelLabel,
			careDegraded: raw.careDegraded ?? raw.CareDegraded,
			useNeutralStroop: raw.useNeutralStroop ?? raw.UseNeutralStroop,
			insertBreak: raw.insertBreak ?? raw.InsertBreak,
			reason: raw.reason ?? raw.Reason,
			source: raw.source ?? raw.Source,
		};
	} catch {
		return null;
	}
};
