/**
 * 点探测任务（注意偏向修正 ABM 范式）
 * ====================================
 * 🧠 心理学原理（BLUE.MD 10B.6 补丁 E）：
 *   点探测（Dot-Probe）由 MacLeod et al. (1986) 提出，是测量选择性注意的经典范式。
 *   同时呈现情绪词和中性词，随后探针出现在其中一侧，被试判断探针位置。
 *   🔹 评估版（50/50）：探针出现在两侧概率相等，测量注意偏向程度
 *   🔹 训练版（80/20）：探针更多出现在中性词一侧，训练注意脱离威胁刺激
 *
 *   📊 核心指标：
 *   - 反应时（RT，毫秒精度）
 *   - 注意偏向指数（ABI）= 不一致试次 RT均值 − 一致试次 RT均值
 *   - ABI > 0 表示注意脱离困难（对威胁存在注意偏向）
 *
 * 📋 任务流程：
 *   1. 情绪词 + 中性词在屏幕左右两侧同时呈现（500ms）
 *   2. 词对消失后，探针（"●"）出现在左或右侧
 *   3. 被试按 F（左）或 J（右）判断探针位置
 *
 * ⚠️ 临床注意：
 *   训练版（congruentRatio=0.2）应仅用于 RCT 干预组，不能广泛下发。
 *   ABI（注意偏向指数）仅用于科研分析，不下发给学生端。
 */

import { createSeededRandom, pick, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

/** 威胁词池——与青少年考试焦虑相关的威胁刺激词语 */
export const dotProbeThreatWords = ['考试', '失败', '否定', '孤立', '落后', '批评'];

/** 中性词池——日常物品、无情绪效价的对照词语，与威胁词等量 */
export const dotProbeNeutralWords = ['桌子', '窗帘', '钥匙', '树木', '街道', '水杯'];

/** 探针出现侧：left（按 F 键）| right（按 J 键） */
export type ProbeSide = 'left' | 'right';

/**
 * 单一 Trial 的数据结构。
 * - threatWord / neutralWord: 成对呈现的情绪词和中性词
 * - threatSide: 威胁词在左侧还是右侧
 * - probeSide: 探针出现侧
 * - congruent: 探针是否与威胁词同侧（一致试次）
 *   - 一致试次探测的是"对威胁刺激的注意固定"
 *   - 不一致试次探测的是"注意脱离并重新定位到中性刺激"——这是训练希望强化的能力
 * - correctCode: 期望按键（左→KeyF, 右→KeyJ）
 */
export interface DotProbeTrial {
	threatWord: string;
	neutralWord: string;
	threatSide: ProbeSide;
	probeSide: ProbeSide;
	congruent: boolean;
	correctCode: string;
}

/**
 * 生成点探测 Trial 序列。
 *
 * @param total - Trial 总数
 * @param congruentRatio - 一致试次占比（训练版 0.2，评估版 0.5）
 *   - 0.2 = 80% 探针与威胁词异侧，训练注意脱离
 *   - 0.5 = 各 50%，仅评估注意偏向无训练效应
 * @param random - 可选随机种子/生成器
 * @returns DotProbeTrial[]
 *
 * 📘 TypeScript 语法：
 *   函数返回值类型标注 `: DotProbeTrial[]` 在函数参数列表的 `)` 之后。
 *   这是 TypeScript 的"返回类型注解"，TS 会检查函数体是否返回匹配类型的值。
 *   箭头函数和普通函数都支持。
 */
export const buildDotProbeTrials = (
	total = 32,
	congruentRatio = 0.2,
	random?: RandomGenerator | RandomSeed,
): DotProbeTrial[] => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `dot-probe:${total}:${congruentRatio}`);
	return Array.from({ length: total }, () => {
		const threatWord = pick(dotProbeThreatWords, rng);
		const neutralWord = pick(dotProbeNeutralWords, rng);
		const threatSide: ProbeSide = rng() < 0.5 ? 'left' : 'right';
		const congruent = rng() < congruentRatio;
		const probeSide: ProbeSide = congruent ? threatSide : threatSide === 'left' ? 'right' : 'left';
		return {
			threatWord,
			neutralWord,
			threatSide,
			probeSide,
			congruent,
			correctCode: probeSide === 'left' ? 'KeyF' : 'KeyJ',
		};
	});
};

/**
 * 计算注意偏向指数（Attention Bias Index, ABI）。
 * 纯函数：仅用于科研分析，不下发学生端。
 *
 * 🧮 公式：ABI = RT_incongruent_mean − RT_congruent_mean
 *   ABI > 0 → 不一致试次反应时更长 → 对威胁刺激存在注意偏向
 *   ABI ≈ 0 → 无明显偏向
 *   ABI < 0 → 注意回避（少见，需结合临床判断）
 *
 * @param trials - 已完成 Trial 的数据（含正确性标记和反应时）
 * @returns ABI 数值（毫秒差值，保留两位小数），若无有效数据则返回 0
 */
export const attentionBiasIndex = (
	trials: { congruent: boolean; reactionTimeMs: number; correct: boolean }[],
): number => {
	// 只使用正确且反应时有效（>0）的 Trial
	const valid = trials.filter((t) => t.correct && t.reactionTimeMs > 0);
	const incongruent = valid.filter((t) => !t.congruent).map((t) => t.reactionTimeMs);
	const congruent = valid.filter((t) => t.congruent).map((t) => t.reactionTimeMs);
	if (!incongruent.length || !congruent.length) return 0;
	const mean = (xs: number[]) => xs.reduce((a, b) => a + b, 0) / xs.length;
	return Math.round((mean(incongruent) - mean(congruent)) * 100) / 100;
};
