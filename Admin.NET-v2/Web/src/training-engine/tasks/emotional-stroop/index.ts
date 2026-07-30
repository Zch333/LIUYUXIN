/**
 * 情绪 Stroop 任务（情绪干扰抑制范式）
 * ====================================
 * 🧠 心理学原理：
 *   Stroop 效应最早由 Stroop (1935) 发现：词义与颜色不一致时，反应时显著延长。
 *   情绪 Stroop 是变体——使用情绪词（如"焦虑""紧张"）替代颜色词。
 *   焦虑个体对威胁相关词存在注意偏向，即使任务要求忽略词义、只判断颜色，
 *   威胁词仍会占用额外认知资源，导致反应时延迟（Stroop 干扰效应）。
 *
 *   📊 核心指标：
 *   - 情绪词 Trial 的反应时 vs 中性词 Trial 的反应时
 *   - 差值（情绪干扰分数）反映对威胁刺激的注意偏向程度
 *
 * 📋 任务流程：
 *   1. 情绪词/中性词以红/蓝/绿/黄四种颜色之一呈现
 *   2. 被试按对应颜色按键（D=红, F=蓝, J=绿, K=黄）
 *   3. 词义与任务无关，但威胁词会自动捕获注意
 */

import { createSeededRandom, pick, type RandomGenerator, type RandomSeed } from '../../core/randomizer';

/**
 * 四种颜色映射表。
 * name - 中文颜色名（用于指导语）
 * code - 对应键盘按键码（D=红, F=蓝, J=绿, K=黄）
 * css  - 颜色 CSS 色值（用于刺激呈现）
 */
export const colors = [
	{ name: '红', code: 'KeyD', css: '#d03050' },
	{ name: '蓝', code: 'KeyF', css: '#1f6feb' },
	{ name: '绿', code: 'KeyJ', css: '#2da44e' },
	{ name: '黄', code: 'KeyK', css: '#b78105' },
];

/**
 * 中性词池——日常物品，无情绪效价。
 * 与压力词等量，用于控制词长、词频等语言学变量。
 */
const neutralWords = ['天空', '纸张', '书桌', '窗户', '铅笔', '道路'];

/**
 * 压力词池——与考试焦虑相关的威胁刺激。
 * 根据青少年亚临床焦虑群体的日常压力源筛选而来。
 * 注意：使用"压力""紧张"而非临床诊断术语，符合非诊断化红线。
 */
const pressureWords = ['考试', '紧张', '担心', '失眠', '压力', '退步'];

/**
 * 生成情绪 Stroop Trial 序列。
 *
 * @param total - Trial 总数
 * @param neutralOnly - 是否仅使用中性词（用于对照组/基线测试）
 * @param random - 可选随机种子/生成器
 * @returns 每个 Trial 包含：呈现的词、颜色、正确按键、刺激类型
 *
 * 📘 TypeScript 语法：
 *   `Array.from({ length: total }, (_, index) => ...)` 是 ES6 的静态方法，
 *   第一个参数是类数组对象（指定 length），第二个参数是映射函数。
 *   这里 `_` 表示占位符参数（第一个参数 currentValue 未使用），
 *   TypeScript 惯例：未使用的参数命名为下划线开头以避免未使用变量警告。
 *
 * 🧮 Trial 构成：
 *   每 3 个 Trial 中插入 1 个压力词（index % 3 === 0），
 *   其余为中性词，确保足够的压力词试次可供统计分析。
 */
export const buildStroopTrials = (total = 24, neutralOnly = false, random?: RandomGenerator | RandomSeed) => {
	const rng = typeof random === 'function' ? random : createSeededRandom(random ?? `stroop:${total}:${neutralOnly}`);
	return Array.from({ length: total }, (_, index) => {
		const color = pick(colors, rng);
		const word = pick(neutralOnly ? neutralWords : index % 3 === 0 ? pressureWords : neutralWords, rng);
		return { word, color, correctCode: color.code, stimulusType: pressureWords.includes(word) ? 'pressure' : 'neutral' };
	});
};
