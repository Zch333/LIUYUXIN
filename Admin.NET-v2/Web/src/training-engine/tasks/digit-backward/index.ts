/**
 * 数字倒背任务（语音环路范式——工作记忆广度）
 * ============================================
 * 🧠 心理学原理：
 *   数字倒背（Digit Span Backward）是工作记忆评估的核心范式之一。
 *   被试需在编码数字序列后，以逆向顺序口头/按键再现。
 *   相比顺背（单纯短期记忆），倒背额外要求在工作记忆中操作和重排信息，
 *   因此对中央执行系统（Central Executive）的负荷更高。
 *   这是 WAIS（韦氏智力测验）和 WISC（儿童韦氏智力测验）的标准子测验。
 *
 *   📊 核心指标：
 *   - 倒背广度（最大正确序列长度，自适应 2~7）
 *   - 每个序列的正确性
 *
 * 📋 任务流程：
 *   1. 数字逐个呈现在屏幕中央（如 "5 → 9 → 2"）
 *   2. 数字序列消失后，被试在输入框中逆向输入（"2 9 5"）
 *   3. 序列长度自适应调整：连续正确→加长；连续错误→缩短
 */

import { createSeededRandom, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

/**
 * 生成一条随机数字序列。
 *
 * @param length - 序列长度（2~7 位）
 * @param random - 可选随机种子/生成器
 * @returns number[] - 0~9 的数字数组
 *
 * 📘 TypeScript 语法：`Array.from({ length }, () => ...)` 是创建定长数组的常用模式。
 *   第一个参数 { length } 是对象简写（等价于 { length: length }），
 *   第二个参数是 map 回调，每次调用返回一个随机数字。
 *   这种写法比 `new Array(length).fill(0).map(...)` 更简洁。
 */
export const buildDigitSequence = (length = 4, random?: RandomGenerator | RandomSeed) => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `digit-backward:${length}`);
	return Array.from({ length }, () => Math.floor(rng() * 10));
};

/**
 * 判断被试的倒背回答是否正确。
 * 纯函数：无副作用，输入序列和回答字符串，返回布尔值。
 *
 * @param sequence - 原始数字序列（正向顺序）
 * @param answer - 被试输入的回答字符串（可能含空格）
 * @returns boolean - 回答是否等于序列的逆向拼接
 *
 * 📘 TypeScript 语法：
 *   `sequence.slice().reverse()` 使用浅拷贝（slice()）+ 原地反转（reverse()），
 *   避免直接修改入参 sequence。这是函数式编程的"不变性"原则：不修改输入数据。
 *
 * 🧮 比较逻辑：
 *   原始序列 [5, 9, 2] → 逆向 [2, 9, 5] → 拼接 "295"
 *   被试输入 "2 9 5" → 去空格 "295" → 相等即为正确
 */
export const isBackwardCorrect = (sequence: number[], answer: string) => sequence.slice().reverse().join('') === answer.replace(/\s/g, '');
