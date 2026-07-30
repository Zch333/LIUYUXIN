/**
 * 空间跨度任务（视空间工作记忆范式）
 * ===================================
 * 🧠 心理学原理：
 *   空间跨度是 Corsi 块 tapping 测试的数字变体，测量视空间草图本（visuospatial
 *   sketchpad）的工作记忆容量。被试需记忆并重现方格依次高亮的空间路径。
 *   这是 Baddeley 工作记忆模型中视空间子系统的经典评估任务。
 *
 *   📊 核心指标：
 *   - 路径长度（span，自适应 3~8 格）
 *   - 正确重现率（完全按顺序记对）
 *
 * 📋 任务流程：
 *   1. 3×3 或 4×3 方格矩阵显示在屏幕上
 *   2. 方格逐个高亮闪烁（编码阶段）
 *   3. 被试按相同顺序/倒序点击方格（再现阶段）
 *   4. 路径长度自适应调整
 *
 * 🎯 与数字倒背的区别：
 *   空间跨度使用空间位置编码（"where"），而数字倒背使用语音循环编码（"what"）。
 */

import { createSeededRandom, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

/**
 * 生成一条随机空间路径。
 *
 * @param length - 路径长度（3~8 格）
 * @param random - 可选随机种子/生成器，保证可复现
 * @returns number[] - 路径经过的格子编号数组（0~8 共 9 格）
 *
 * 📘 TypeScript 语法：`number[]` 等价于 `Array<number>`，表示元素类型为 number 的数组。
 *   这是 TS 声明数组类型的两种等价方式。项目风格使用 `T[]` 简写形式。
 *
 * 🧮 算法：逐格生成路径，约束相邻格不能相同，避免视觉混淆。
 *   使用 Fisher-Yates 风格的随机选取（从 0~8 编号中随机取样）。
 */
export const buildSpatialPath = (length = 4, random?: RandomGenerator | RandomSeed) => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `spatial-span:${length}`);
	// 9 格矩阵（3×3），编号 0~8，左上角为 0，右下角为 8
	const cells = Array.from({ length: 9 }, (_, index) => index);
	const path: number[] = [];
	while (path.length < length) {
		const next = cells[Math.floor(rng() * cells.length)];
		// 相邻格不能相同，确保路径有明确的方向感
		if (path[path.length - 1] !== next) path.push(next);
	}
	return path;
};
