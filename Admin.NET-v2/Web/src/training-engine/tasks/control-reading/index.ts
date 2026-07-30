/**
 * 主动对照阅读任务（RCT 对照组活动 + CEQ 期望等效）
 * =================================================
 * 🧠 心理学原理（RCT 设计）：
 *   在随机对照试验（RCT）中，对照组接受"主动对照"而非空白对照，
 *   可以控制"期望效应"（CEQ = Credibility/Expectancy Questionnaire）。
 *   主动对照阅读让对照组被试相信自己在做有意义的训练活动，
 *   从而与控制组的训练期望相匹配，减少组间偏差。
 *   参考：Boot et al. (2013) 认知训练 RCT 的方法学建议。
 *
 * 📋 任务流程：
 *   1. 阅读一篇心理学科普文章（如"小行星与太阳系漫游"等中性科普）
 *   2. 设置最低阅读时长（默认 120 秒）
 *   3. 无需记忆、无需答题，按自己节奏自然阅读
 *   4. 系统记录阅读时长、滚动深度和完成标记
 *
 * 🔄 与真实训练任务的区别：
 *   本任务没有 Trial 级别的认知实验逻辑，不产生"正确/错误"反馈，
 *   仅作为 RCT 对照条件，确保对照组也有平台参与感。
 */
import {
	requireLosslessXinyiId,
	type LosslessXinyiId,
} from '/@/utils/xinyi-id';

/**
 * 对照组的遥测数据结构。
 * 用于向服务端上报阅读行为的原始数据。
 *
 * - readingDurationMs: 实际阅读时长（毫秒）
 * - scrollDepth: 滚动深度（0~1，基于 scrollTop / maxScroll）
 * - completed: 是否手动标记为"已读完"
 * - contentId: 阅读内容的 ID（映射后端 XyControlContent）
 * - minReadSeconds: 要求的最短阅读时长
 */
export interface ControlReadingTelemetry {
	readingDurationMs: number;
	scrollDepth: number;
	completed: boolean;
	contentId?: LosslessXinyiId;
	minReadSeconds: number;
}

/**
 * 阅读内容的参数结构。
 * 由后端从 XyTrainingTask 的 paramsJson（JSON 字段）解析后下发。
 * title/content 可替换（不同 RCT 阶段使用不同阅读材料）。
 */
export interface ControlReadingParams {
	title?: string;
	content?: string;
	contentId?: LosslessXinyiId;
	minReadSeconds?: number;
}

/**
 * 默认对照阅读内容。
 * 选择天文学科普（与焦虑无关、中性的知识性文章），
 * 避免涉及心理健康主题干扰 RCT 对照组的效果评估。
 *
 * 📘 TypeScript 语法：
 *   函数的返回类型标注写在函数体前的 `(): ControlReadingParams` 位置。
 *   返回 `ControlReadingParams`，但 TS 允许返回包含"部分属性"的对象，
 *   只要声明的返回类型兼容即可。
 */
export const defaultControlReadingContent = (): ControlReadingParams => ({
	title: '小行星与太阳系漫游',
	content:
		'在太阳系的行星轨道之间，漂浮着大量形状不规则的小天体，它们被统称为小行星。' +
		'大多数小行星分布在火星与木星之间的主带。它们的尺寸从数百米到数百公里不等。' +
		'天文学家通过望远镜与探测器研究小行星的组成与轨道，帮助理解太阳系早期形成过程。' +
		'阅读时请保持舒适姿势，按自己的节奏完成即可，无需记忆或答题。',
	minReadSeconds: 120,
});

/**
 * 合并后端下发 paramsJson 中的配置与默认文案。
 * 支持部分覆盖——后端只需提供想替换的字段。
 *
 * @param raw - 后端从 paramsJson 解析出的原始配置（可能为 null/undefined）
 * @returns 合并后的完整阅读参数
 *
 * 📘 TypeScript 语法：
 *   `Record<string, unknown>` 是 TS 的工具类型，表示一个"键为 string、值为 unknown"的对象。
 *   `unknown` 是类型安全的 `any`——使用前必须类型收窄（type narrowing），
 *   不能直接访问属性或操作值，否则 TS 会报错。
 *   `as` 是类型断言（type assertion），告诉 TS"我比你更清楚这个值的类型"。
 */
export const resolveControlReadingParams = (raw?: Record<string, unknown>): ControlReadingParams => {
	const fallback = defaultControlReadingContent();
	if (!raw) return fallback;
	const title = typeof raw.title === 'string' && raw.title.trim() ? raw.title.trim() : fallback.title;
	const content = typeof raw.content === 'string' && raw.content.trim() ? raw.content.trim() : fallback.content;
	const contentId =
		raw.contentId === undefined || raw.contentId === null || raw.contentId === '' || raw.contentId === 0 || raw.contentId === '0'
			? undefined
			: requireLosslessXinyiId(raw.contentId, 'contentId');
	const minReadSeconds = Number(raw.minReadSeconds);
	return {
		title,
		content,
		contentId,
		minReadSeconds: Number.isFinite(minReadSeconds) && minReadSeconds > 0 ? minReadSeconds : fallback.minReadSeconds!,
	};
};

/**
 * 计算滚动深度（0~1 之间的比例值）。
 * 纯函数：根据 DOM 元素的滚动位置计算已读比例。
 *
 * @param el - HTMLElement 或 null（传入 null 安全返回 0）
 * @returns 0（未滚动）~ 1（滚到底部）
 *
 * 📘 TypeScript 语法：
 *   `HTMLElement | null` 是联合类型。参数可能是元素也可能是 null。
 *   函数体第一行 `if (!el) return 0;` 是类型守卫（type guard），
 *   之后的代码块 TS 会自动"收窄"类型为 HTMLElement。
 *   `el?.scrollHeight` 可选链操作符（optional chaining），el 为 null 时返回 undefined 而不报错。
 */
export const computeScrollDepth = (el: HTMLElement | null): number => {
	if (!el) return 0;
	const max = el.scrollHeight - el.clientHeight;
	if (max <= 0) return 1;
	return Math.min(1, Math.max(0, el.scrollTop / max));
};
