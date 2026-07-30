/**
 * Trial 对象池（BLUE.MD 10.7.4）。
 *
 * 🧠 为什么需要对象池？
 * 在一次训练 Session（通常 20~60 个 Trial）中，如果每个 Trial 都 `new XyTrial()`，
 * 会产生大量对象分配 → GC 频率升高 → 触发长帧（>50ms）→ Trial 无效 → 数据浪费。
 *
 * ✅ 对象池模式：在 Session 开始时一次性分配 N 个 XyTrial 对象，
 * 在 Trial 循环中复用这些对象（只修改属性，不创建新对象），Session 结束时
 * 统一生成快照用于上报。
 *
 * 🎯 内存 vs 性能权衡：
 * - 预分配容量 = Math.max(1, capacity)，通常设为 Session 的最大 Trial 数
 * - 游标 cursor 允许超过容量（取最后一个 slot），避免极端情况崩溃（Failsafe）
 * - snapshot() 返回实际使用部分（已分配过的 slots），不含未初始化的尾部
 *
 * 📘 TypeScript 语法：
 * - `class` 是 ES6 的类语法，TypeScript 添加了访问修饰符（如 `private`、`readonly`）
 * - `private readonly` 组合：private 表示外部不可访问，readonly 表示初始化后不可修改
 * - `new Array<XyTrial>(n)` 预分配长度为 n 的数组，所有元素为 undefined
 * - `slot[i]!` 非空断言：我们已知初始化时已填充所有元素，但 TypeScript 不知道
 *   (Array 填充后类型仍是 `T | undefined`)，用 `!` 告诉编译器"相信我，它不是 undefined"
 */

import type { XyTrial } from '../types/trial';

/**
 * 创建一个空白的 XyTrial 对象（所有字段初始化为默认值）。
 *
 * 作为对象池的"模板"：pool 初始化时调用此函数批量生成对象。
 * 运行时只修改属性不创建新对象，对象池外的场合也可用此函数快速创建默认 Trial。
 *
 * @returns 一个 XyTrial 对象，所有字段为默认 / 零值
 */
const blankTrial = (): XyTrial => ({
	taskId: undefined,
	trialIndex: 0,
	trialType: undefined,
	stimulusId: undefined,
	difficultyLevel: '',
	stimulusType: '',
	stimulusContent: '',
	stimulusPayloadJson: undefined,
	scheduledShowTime: 0,
	actualShowTime: 0,
	timingErrorMs: 0,
	responseTime: 0,
	reactionTimeMs: 0,
	keyPressed: undefined,
	isCorrect: false,
	isTimeout: false,
	isFocusLost: false,
	isVisibilityHidden: false,
	isFullscreenExit: false,
	isLongFrame: false,
	isValidTrial: true,
	invalidReason: undefined,
});

/**
 * XyTrial 对象池 —— 预分配 + 循环复用 + 快照导出。
 *
 * 🎯 使用模式：
 * ```
 * const pool = new TrialPool(60);          // 预分配 60 个 Trial 对象
 * for (let i = 0; i < trialsCount; i++) {
 *   const trial = pool.next();             // 取出现成的空对象
 *   trial.trialIndex = i;                  // 直接赋值
 *   // ... 其他属性赋值
 * }
 * const result = pool.snapshot();          // 导出 Trial[] 用于上报
 * ```
 *
 * 📘 `Math.min(cursor, length - 1)` 是 Failsafe 设计：即使 Trial 数超过
 * 池容量，也不会越界（拿到最后一个对象并覆盖它，但会丢失之前的 Trial 数据）。
 */
export class TrialPool {
	/** 预分配的 Trial 槽位数组（不变数组，只修改元素属性） */
	private readonly slots: XyTrial[];

	/** 当前游标（下一个 Trial 将使用的槽位索引），Trial 循环中递增 */
	private cursor = 0;

	/**
	 * @param capacity - 池容量。通常设为一次 Session 的最大 Trial 数。
	 *   数学上：实际分配 n = Math.max(1, capacity)
	 */
	constructor(capacity: number) {
		const n = Math.max(1, capacity);
		this.slots = new Array<XyTrial>(n);
		for (let i = 0; i < n; i++) this.slots[i] = blankTrial();
	}

	/**
	 * 取出池中的下一个空白 Trial 对象。
	 * ⚠️ 返回的对象**不是新创建的**，而是之前预分配的——请直接覆盖其属性，
	 * 不要保留引用到下一轮迭代（因为下一轮 next() 可能覆盖同一对象）。
	 *
	 * @returns 预分配的 XyTrial 对象
	 */
	next(): XyTrial {
		const t = this.slots[Math.min(this.cursor, this.slots.length - 1)]!;
		this.cursor++;
		return t;
	}

	/** 已使用的 Trial 数量（游标位置，lim = capacity） */
	get used(): number {
		return Math.min(this.cursor, this.slots.length);
	}

	/**
	 * 导出当前已使用的 Trial 快照用于上报。
	 * ⚠️ 返回的数组是**对象的引用**，不是深拷贝。
	 * 如果需要持久化存储，调用方应自行深拷贝。
	 *
	 * @returns 已使用 Trial 的数组
	 */
	snapshot(): XyTrial[] {
		return this.slots.slice(0, this.used);
	}

	/** 重置游标到 0（不清除已有数据，后续 next() 会覆盖） */
	reset(): void {
		this.cursor = 0;
	}
}
