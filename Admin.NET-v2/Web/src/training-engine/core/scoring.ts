import type { XyTrial } from '../types/trial';

/**
 * 汇总统计一组 Trial 的简要结果。
 *
 * 🧠 在一次训练 Session 结束后（或一个 Block 完成后），需要计算汇总指标：
 * - 总 Trial 数、正确数、平均反应时、正确率
 *
 * 🎯 原则：只统计有效 Trial（isValidTrial === true）中的正确 Trial，
 * 无效 Trial（质控事件触发）的正确/错误不计入成绩，因为它们不代表真实的
 * 认知表现。
 *
 * 📘 TypeScript 语法：
 * - `array.filter(callback)` 返回满足条件的新数组（不修改原数组，符合不可变原则）
 * - `array.map(callback)` 遍历数组每个元素，将返回值组成新数组
 * - `array.reduce((sum, v) => sum + v, 0)` 累加器模式，0 为初始值
 * - `Array.length ? result : fallback` 三元运算符：常用于数组非空判断
 *
 * @param trials - 一组 Trial 对象（可能包含无效 Trial）
 * @returns 汇总统计对象
 */
export const summarizeTrials = (trials: XyTrial[]) => {
	// 只筛选有效 Trial 进行统计
	const valid = trials.filter((trial) => trial.isValidTrial);
	const correct = valid.filter((trial) => trial.isCorrect);
	// 反应时只统计正确 Trial（错误 Trial 的反应时可能受犹豫/猜测影响，不符合标准）
	const rt = correct.map((trial) => trial.reactionTimeMs).filter((value) => value > 0);
	return {
		totalTrialsCount: trials.length,
		correctTrialsCount: correct.length,
		averageReactionTime: rt.length ? Math.round(rt.reduce((sum, value) => sum + value, 0) / rt.length) : 0,
		accuracy: valid.length ? correct.length / valid.length : 0,
	};
};
