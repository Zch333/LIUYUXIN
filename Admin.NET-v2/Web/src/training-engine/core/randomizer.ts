/**
 * 确定性随机工具（种子随机数 + 洗牌 + 随机选取）。
 *
 * 🧠 为什么需要确定性随机（Seeded Random）？
 * 在认知训练实验中，刺激呈现顺序的随机化是实验设计的基本要求。但纯随机（如
 * Math.random()）每次运行序列不同，导致：
 * - 实验不可复现：同一个被试的两次训练序列不同，难以归因
 * - 调试困难：重现 bug 需要记录完整的随机序列
 * - 科研可重复性差：其他研究者无法精确复现实验条件
 *
 * ✅ 本模块使用 FNV-1a 哈希（种子） + LCG 混合算法生成确定性伪随机序列。
 * 相同种子 → 完全相同序列，实现确定性复现。
 *
 * 🎯 两种使用模式：
 * 1. 传入 seed（字符串或数字）→ 可复现的随机序列（适合需要精确控制刺激顺序的场景）
 * 2. 不传种子（undefined）→ 使用运行时随机种子（基于时间戳 + UserAgent）
 *
 * 📘 TypeScript 语法：
 * - `type RandomGenerator = () => number`：定义函数类型，"一个不接受参数、返回
 *   number 的函数"。这是 TypeScript 中将函数签名定义为类型的方式。
 * - `type RandomSeed = string | number`：联合类型，参数可以是字符串或数字。
 * - 泛型 `<T>`：使 shuffle 和 pick 可以处理任何类型的数组，编译器自动推断具体类型。
 * - `[...items]`：扩展运算符（Spread Operator）浅拷贝数组，不修改原数组。
 */

/** 伪随机数生成器类型：无参数，返回 0~1 之间的浮点数 */
export type RandomGenerator = () => number;

/** 随机种子类型：可以是字符串或数字 */
export type RandomSeed = string | number;

/**
 * FNV-1a 哈希算法（32 位），将任意字符串映射为无符号 32 位整数。
 *
 * 🧠 FNV-1a 是广泛使用的非加密哈希：
 * - 速度快（仅位运算和乘法）
 * - 分布均匀（适合哈希表，也适合种子的初始化）
 * - 确定性的（相同输入 → 相同输出）
 *
 * @param seed - 输入的种子字符串
 * @returns 32 位无符号整数
 */
const hashSeed = (seed: RandomSeed) => {
	let state = 2166136261; // FNV-1a 32 位偏移基数
	for (const char of String(seed)) {
		state ^= char.charCodeAt(0); // XOR 字符的 ASCII/Unicode 码点
		state = Math.imul(state, 16777619); // FNV 质数乘法（32 位整数乘法优化）
	}
	return state >>> 0; // 确保无符号 32 位（>>> 0 是 JavaScript 将数字取模 2^32 的惯用写法）
};

/**
 * 根据种子创建确定性伪随机数生成器。
 *
 * 🧠 算法设计：
 * - 混合 LCG（线性同余） + 位扰动，通过 Math.imul（32 位整数乘法模拟）实现
 * - 输出范围：0（含）~ 1（不含），与 Math.random() 一致
 * - 周期 >= 2^32，对认知训练实验序列（通常几十到几百个随机数）完全足够
 *
 * 📘 `>>> 0` 无符号右移 0 位：JS 中没有真正的无符号整数，>>> 0 将操作数转换为
 * 32 位无符号整数的技巧。`Math.imul(a, b)` 提供 32 位整数乘法（比 `a * b | 0` 更精确）。
 *
 * @param seed - 种子，相同种子生成相同随机序列
 * @returns 随机数生成器函数（每次调用返回 0~1 的浮点数）
 */
export const createSeededRandom = (seed: RandomSeed): RandomGenerator => {
	let state = hashSeed(seed) || 0x6d2b79f5; // 避免 state 为 0（0 会导致序列退化）
	return () => {
		state = (state + 0x6d2b79f5) >>> 0; // 加性递进
		let t = state;
		t = Math.imul(t ^ (t >>> 15), t | 1); // XOR + 乘法扰动
		t ^= t + Math.imul(t ^ (t >>> 7), t | 61); // 二次扰动
		return ((t ^ (t >>> 14)) >>> 0) / 4294967296; // 归一化到 0~1
	};
};

/** 运行时默认随机数生成器（基于当前时间戳和 UserAgent，每次页面加载不同） */
const runtimeRandom = createSeededRandom(`runtime:${Math.floor(performance.timeOrigin + performance.now())}:${navigator.userAgent}`);

/**
 * 解析随机源：将函数/种子/undefined 统一转换为 RandomGenerator。
 *
 * @param random - 可选的随机生成器、种子，或空
 * @returns RandomGenerator 函数
 */
const resolveRandom = (random?: RandomGenerator | RandomSeed) => {
	if (typeof random === 'function') return random;
	return random === undefined ? runtimeRandom : createSeededRandom(random);
};

/**
 * Fisher-Yates 洗牌算法（原地 + 拷贝返回）。
 *
 * 🧠 Fisher-Yates 是唯一能产生均匀分布的洗牌算法（每个排列等概率）。
 * 其他算法（如"随机排序 + sort"）会产生不均匀分布，不适合实验刺激随机化。
 *
 * ⚠️ 本函数**不修改原数组**（符合不可变原则），而是返回新数组。
 * 大数组（>10000 元素）时注意浅拷贝开销。
 *
 * 📘 解构赋值：`[arr[i], arr[j]] = [arr[j], arr[i]]` 是 ES6 交换两个数组元素的
 * 语法糖，不需要引入 temp 临时变量。
 *
 * @param items - 要打乱的数组
 * @param random - 可选随机源（函数、种子或不传）
 * @returns 打乱后的新数组（浅拷贝）
 */
export const shuffle = <T>(items: T[], random?: RandomGenerator | RandomSeed) => {
	const rng = resolveRandom(random);
	const arr = [...items]; // 浅拷贝，不修改原数组
	for (let i = arr.length - 1; i > 0; i--) {
		const j = Math.floor(rng() * (i + 1)); // 随机选取 0~i（含）的下标
		[arr[i], arr[j]] = [arr[j], arr[i]]; // 交换
	}
	return arr;
};

/**
 * 从数组中随机选取一个元素。
 *
 * ⚠️ 空数组时抛出错误（Fail Fast），避免 silent failure 返回 undefined 导致下游 NPE。
 *
 * @param items - 源数组
 * @param random - 可选随机源
 * @returns 随机选取的一个元素
 * @throws 数组为空时抛出 Error
 */
export const pick = <T>(items: T[], random?: RandomGenerator | RandomSeed) => {
	if (items.length === 0) throw new Error('Cannot pick from an empty collection');
	const rng = resolveRandom(random);
	return items[Math.floor(rng() * items.length)];
};
