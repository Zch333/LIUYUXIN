/**
 * 被试的单次按键响应数据结构。
 *
 * 🎯 与 XyTrial 不同，XyResponse 仅描述按键事件的原始信息，不包含刺激侧数据。
 * 在运行时响应收集阶段（如键盘监听）先创建 XyResponse，再与刺激信息合并为 XyTrial。
 * 这种分离使得键盘监听模块可以独立复用（例如不同的范式只需传不同的 validCodes）。
 *
 * 📘 TypeScript 语法：
 * - `?:` 标记可选属性。keyPressed 在超时时为空，故定义为可选
 * - `number` 类型在 JS 中统一为 IEEE 754 双精度浮点，可精确表示毫秒级时间戳
 */
export interface XyResponse {
	/** 按下的键码（KeyboardEvent.code），如 'KeyA'、'Space'、'Digit1'。
	 *  超时或未按键时此字段为 undefined。 */
	keyPressed?: string;

	/** 按键发生时的系统时间（performance.now 域，毫秒） */
	responseTime: number;

	/**
	 * 反应时 = responseTime - 刺激实际呈现时刻（毫秒）。
	 * 注意：这里计算时需要传入刺激呈现时刻作为 startTime。
	 * 实验质控要求反应时 >= 120ms 防止预期性按键。 */
	reactionTimeMs: number;

	/** 是否超时（响应窗口内未检测到合法按键）。true 表示被试未在规定时间内反应。 */
	isTimeout: boolean;
}
