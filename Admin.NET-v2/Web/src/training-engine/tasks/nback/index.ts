/**
 * N-back 任务（工作记忆刷新范式）
 * =============================
 * 🧠 心理学原理：
 *   N-back 是测量和训练工作记忆更新的经典范式。被试需持续跟踪前 N 个刺激，
 *   并判断当前刺激是否与第 N 个之前出现的刺激相同。N 值越大，工作记忆负荷越高。
 *   本任务使用自适应 N 值（1~3），根据被试表现动态调整难度。
 *   参考：Kirchner (1958), Jaeggi et al. (2008) 工作记忆训练研究。
 *
 * 📋 任务流程：
 *   1. 字母刺激逐个呈现在屏幕中央（如 A, B, C, B...）
 *   2. 被试按 "J" 键（匹配）或 "K" 键（不匹配）响应
 *   3. 每 10 个 Trial 评估一次：连续 5 次正确率 ≥80% → N 值+1；连续 3 次 ≤50% → N 值-1
 */

import { createSeededRandom, pick, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

/**
 * N-back 刺激单元结构。
 * - content: 当前呈现的字母（A~H 之一）
 * - isMatch: 当前字母是否与 N 个之前的字母相同
 * - correctCode: 正确按键码（match→KeyJ, non-match→KeyK）
 */
export interface NBackStimulus {
	content: string;
	isMatch: boolean;
	correctCode: 'KeyJ' | 'KeyK';
}

/**
 * 生成 N-back Trial 序列。
 *
 * @param nValue - N 值（当前工作记忆负荷，1~3）
 * @param total - 生成的 Trial 总数
 * @param random - 可选随机种子/生成器，保证可复现性（用于测试和离线分析）
 * @returns NBackStimulus[] - 刺激序列数组
 *
 * 📘 TypeScript 语法：函数签名使用了联合类型 `RandomGenerator | RandomSeed`，
 *   这是 TS 的"联合类型"，表示参数可以是 RandomGenerator 或 RandomSeed 之一。
 *   配合 `typeof random === 'function'` 类型守卫（type guard），TS 能自动推导
 *   在条件分支中具体是哪种类型，从而安全调用对应方法。
 *
 * 🧮 算法说明：
 *   - 前 N 个 Trial 必定为不匹配（因为没有 N 个之前的参照）
 *   - 从第 N 个之后，约 45% 概率为匹配试次（rng() > 0.55），其余为不匹配
 *   - 匹配时复用 N 个之前的字母；不匹配时从剩余字母池中随机选取
 */
export const buildNBackTrials = (nValue = 2, total = 20, random?: RandomGenerator | RandomSeed): NBackStimulus[] => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `nback:${nValue}:${total}`);
	const pool = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H'];
	const trials: NBackStimulus[] = [];
	for (let i = 0; i < total; i++) {
		const shouldMatch = i >= nValue && rng() > 0.55;
		const content = shouldMatch
			? trials[i - nValue].content
			: pick(
					pool.filter((item) => item !== trials[i - nValue]?.content),
					rng
				);
		trials.push({ content, isMatch: shouldMatch, correctCode: shouldMatch ? 'KeyJ' : 'KeyK' });
	}
	return trials;
};
