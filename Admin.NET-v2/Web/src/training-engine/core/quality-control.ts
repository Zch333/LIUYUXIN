/**
 * 训练质控状态管理与有效性判定。
 *
 * 🧠 心理学实验对环境完整性要求极高。本模块管理四类质控事件：
 * 1. Focus Lost（失焦）—— 窗口/页面失去焦点
 * 2. Visibility Hidden（页面不可见）—— 切 Tab、最小化窗口
 * 3. Fullscreen Exit（退出全屏）—— 训练环境被破坏
 * 4. Long Frame（长帧）—— 浏览器/系统负载导致帧率过低
 *
 * 🎯 设计模式：采用"计数器快照"机制而非每 Trial 展开 Reactive 对象。
 * 原因：响应式对象的展开/重新包装在高频 Trial 循环（每个 Trial ~3-5 秒）中
 * 会产生不必要的 GC 压力。快照是纯对象 { num, num, num, num }，无响应式代理，
 * 分配极轻量。
 *
 * 🚨 实验质控规则（BLUE.MD 9.5 节）：
 * - 失焦 → Trial 无效
 * - 切屏 → Trial 无效
 * - 退出全屏 → Trial 无效
 * - 长帧（>50ms）→ Trial 无效
 * - 计时误差 >80ms → Trial 无效
 * - 反应时 <100ms（预期性反应）→ Trial 无效
 * - 反应时 >3000ms（严重分神）→ Trial 无效
 *
 * 📘 TypeScript 语法：
 * - `interface` 定义对象形状（类似 C# 的 interface）
 * - `type` 也可定义对象形状，但与 interface 的关键区别是：interface 可合并声明，
 *   type 不能。此外 type 可以做联合类型、交叉类型等更灵活的组合。
 * - `export type { QualityState }` 是"重新导出"，在 index.ts 中很常见。
 */

/**
 * 质控运行时状态（可变，由各种事件监听器更新）。
 * 在 Trial 循环中，通过 snapshotQuality() 获取不可变快照。
 *
 * @property focusLostCount - 失焦事件累计次数
 * @property visibilityHiddenCount - 切屏事件累计次数
 * @property fullscreenExitCount - 退出全屏事件累计次数
 * @property longFrameCount - 长帧（>50ms）事件累计次数
 * @property lastEvent - 最近一次事件描述（调试用，避免无限增长日志数组）
 */
export interface QualityState {
	focusLostCount: number;
	visibilityHiddenCount: number;
	fullscreenExitCount: number;
	longFrameCount: number;
	lastEvent?: string;
}

/**
 * 质控计数器快照（不可变，纯数据，无响应式）。
 *
 * 与 QualityState 的区别：不含 lastEvent 字段，更轻量，适合在 Trial 循环中
 * 作为"Trial 开始前的状态快照"，供 Trial 结束时做增量比较。
 *
 * 📘 TypeScript 语法：定义一个新的 interface 而不是复用的原因是避免引入
 * lastEvent 这样的非必需字段，让快照体积更小。
 */
export interface QualityCounters {
	focusLostCount: number;
	visibilityHiddenCount: number;
	fullscreenExitCount: number;
	longFrameCount: number;
}

/**
 * 创建一个新的质控状态对象，所有计数器从零开始。
 *
 * 🎯 通常在开始训练 Session 时创建，与 attachTrainingGuards() 配合使用。
 *
 * @returns 初始化的 QualityState
 */
export const createQualityState = (): QualityState => ({
	focusLostCount: 0,
	visibilityHiddenCount: 0,
	fullscreenExitCount: 0,
	longFrameCount: 0,
});

/**
 * 获取当前质控状态的计数器快照。
 *
 * 🎯 在 Trial 开始前调用一次，Trial 结束后再次调用，通过对比前后计数差值
 * 判定本次 Trial 是否发生了质控事件。比每帧 Real DOM 查询更高效。
 *
 * @param state - 当前质控状态
 * @returns 包含四个计数器的纯对象快照
 */
export const snapshotQuality = (state: QualityState): QualityCounters => ({
	focusLostCount: state.focusLostCount,
	visibilityHiddenCount: state.visibilityHiddenCount,
	fullscreenExitCount: state.fullscreenExitCount,
	longFrameCount: state.longFrameCount,
});

/**
 * 判定计时是否有效。
 *
 * 🧠 两个条件：
 * 1. timingErrorMs < 80：实际呈现时刻与计划时刻偏差小于 80ms
 * 2. reactionTimeMs >= 120：反应时 >= 120ms（排除 <100ms 的预期性按键，留 20ms 余量）
 *
 * 注意：此处为等价判定——不在 Trial 层级校验 reactionTimeMs 上限（如 3000ms），
 * 上限由响应窗口 responseWindowMs 控制，超时已被 waitForKeyResponse 捕获。
 *
 * @param timingErrorMs - 计时偏差（毫秒）
 * @param reactionTimeMs - 反应时（毫秒）
 * @returns 计时是否有效
 */
export const isValidTiming = (timingErrorMs: number, reactionTimeMs: number) =>
	timingErrorMs < 80 && reactionTimeMs >= 120;

/**
 * 记录一次长帧事件。
 *
 * 🧠 长帧阈值 50ms 对应 20fps 的刷新率下限。典型长帧原因：
 * - GC（垃圾回收）暂停
 * - 主线程被宏任务阻塞（如大循环、JSON.parse 大量数据）
 * - 系统资源瞬时不足（如其他应用抢 CPU）
 *
 * @param state - 质控状态（副作用：state.longFrameCount++）
 * @param frameDurationMs - 帧实际时长（毫秒）
 */
export const recordLongFrame = (state: QualityState, frameDurationMs: number) => {
	state.longFrameCount++;
	// 仅保留最近一次事件简述，避免数组无限增长
	state.lastEvent = `long_frame:${Math.round(frameDurationMs)}ms`;
};

/**
 * 对比 Trial 前后计数器快照，收集累积的质控事件原因。
 *
 * 📘 TypeScript 语法：函数参数 `before` 和 `after` 分别是 QualityCounters 和
 * QualityState | QualityCounters 类型。`|` 联合类型表示"二者之一"，
 * 函数内部通过 `.focusLostCount` 属性访问——只要两个类型都有该属性就安全。
 *
 * @param before - Trial 开始前的计数器快照
 * @param after - Trial 结束后当前的质控状态（或另一快照）
 * @returns 字符串数组，每个元素是一种质控事件类型
 */
export const qualityEventReasons = (before: QualityCounters, after: QualityState | QualityCounters) => {
	const reasons: string[] = [];
	if (after.focusLostCount > before.focusLostCount) reasons.push('focus_lost');
	if (after.visibilityHiddenCount > before.visibilityHiddenCount) reasons.push('visibility_hidden');
	if (after.fullscreenExitCount > before.fullscreenExitCount) reasons.push('fullscreen_exit');
	if (after.longFrameCount > before.longFrameCount) reasons.push('long_frame');
	return reasons;
};
