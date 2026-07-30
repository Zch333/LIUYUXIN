/**
 * 情绪时序动力学分析（科研端趋势图用）。
 *
 * 🧠 情绪动力学（Affective Dynamics）研究情绪的时序特性，包括：
 * - 情绪惯性（Inertia/AR(1) 自回归系数）：当前情绪与上一时间点情绪的关联程度，
 *   高惯性意味着情绪变化缓慢、"粘滞"
 * - 情绪变异性（Variability/SD）：情绪波动的总体幅度
 * - 情绪不稳定性（Instability/MSSD）：相邻时间点之间的逐次波动幅度
 * - 基线偏移 Z（Baseline Shift Z）：最新情绪值相对于历史均值的偏离程度
 *
 * 📊 这些指标来自情绪研究领域（Kuppens et al., 2010），用于预测情绪障碍风险。
 * 情绪惯性高 + 变异性高是情绪问题的早期预警信号。
 *
 * 🚨 红线：BLUE.MD 10B.6 明确规定——本模块结果仅用于科研端/教师端内部可视化，
 * **绝不向学生端展示** ρ、变异性数值或任何带有"诊断"性质的结论。
 * 前端显示的字符串必须是建议性/鼓励性的，例如"近期压力感存在波动，建议保持规律训练"。
 *
 * 📘 TypeScript 语法：
 * - `Math.pow(base, exponent) == base ** exponent`（ES2016 引入的指数运算符）
 * - `reduce((a, b) => a + b, 0)` 累加器模式，适合累积求和
 * - `v.map((x) => x ** 2)` 对每个元素求平方，生成新数组
 * - 这里用直接循环而非 map/reduce 以提高性能（大数组时的即时编译优化更好）
 *
 * @see 后端同构：Domain/XyAffectiveDynamics.cs（以后端为权威计算结果）
 */

/** 最小样本数：不足则无法计算有意义的动力学指标 */
export const MIN_SAMPLE_COUNT = 5;

/** 高惯性阈值：ρ >= 0.6 表示情绪惯性偏高 */
export const HIGH_INERTIA_THRESHOLD = 0.6;

/** 基线偏移 Z 阈值：|z| >= 1.5 表示当前情绪显著偏离历史均值 */
export const BASELINE_SHIFT_Z_THRESHOLD = 1.5;

/**
 * 情绪动力学分析结果。
 *
 * @property inertia - 情绪惯性（AR(1) 自回归系数，范围 -1~1）。
 *   正值表示正向自回归（情绪状态持续），接近 1 表示极高惯性（情绪"卡住"）
 * @property variability - 变异性（标准偏差 SD），反映情绪波动幅度
 * @property instability - 不稳定性（均方根连续差 RMSSD），反映相邻点的逐次波动
 * @property baselineOffsetZ - 最新情绪值的 Z 分数（相对历史均值的偏移量）
 * @property sampleCount - 输入样本数
 * @property hasEnoughData - 样本数是否 >= MIN_SAMPLE_COUNT
 */
export interface AffectiveDynamics {
	inertia: number;
	variability: number;
	instability: number;
	baselineOffsetZ: number;
	sampleCount: number;
	hasEnoughData: boolean;
}

/**
 * 四舍五入到指定小数位。
 *
 * @param v - 原始数值
 * @param d - 小数位数（默认 4）
 * @returns 舍入后的数值
 */
const round = (v: number, d = 4) => {
	const p = 10 ** d;
	return Math.round(v * p) / p;
};

/**
 * 分析情绪压力序列的动力学特征。
 *
 * 🧠 算法细节：
 * 1. **惯性（Inertia）** = AR(1) 系数，即一阶自回归模型 yₜ = ρ·yₜ₋₁ + ε 中的 ρ：
 *    ρ = Cov(yₜ, yₜ₋₁) / Var(y)，用样本协方差除以样本方差
 *    若方差 ≈ 0（所有数值相同），惯性视为 0（无可建模的波动）
 *
 * 2. **不稳定性（Instability）** = RMSSD（均方根连续差）：
 *    √[ Σ(yₜ - yₜ₋₁)² / (n-1) ]
 *    反映情绪从一天到下一天的跳跃幅度
 *
 * 3. **基线偏移 Z** = (yₙ - μ_history) / σ_history
 *    最新值与历史均值的标准化距离。正值表示当前压力高于历史平均水平
 *
 * ⚠️ 若整个序列无波动（方差接近 0），惯性 = 0，Z = 基于阈值的判定
 *
 * @param stressSeries - 压力值序列（**时间正序**，最新值在末尾）
 * @returns 动力学分析结果
 */
export const analyzeAffectiveDynamics = (stressSeries: number[]): AffectiveDynamics => {
	const n = stressSeries.length;
	if (n < MIN_SAMPLE_COUNT) {
		return { inertia: 0, variability: 0, instability: 0, baselineOffsetZ: 0, sampleCount: n, hasEnoughData: false };
	}

	// step 1: 计算均值和方差
	const mean = stressSeries.reduce((a, b) => a + b, 0) / n;
	const variance = stressSeries.reduce((a, b) => a + (b - mean) ** 2, 0) / n;
	const sd = Math.sqrt(variance);

	// step 2: 计算 AR(1) 自回归系数（惯性）
	let inertia = 0;
	if (variance > 1e-9) {
		let cov = 0;
		for (let i = 1; i < n; i++) cov += (stressSeries[i] - mean) * (stressSeries[i - 1] - mean);
		inertia = cov / n / variance;
	}

	// step 3: 计算 RMSSD（不稳定性）
	let sumSqDiff = 0;
	for (let i = 1; i < n; i++) sumSqDiff += (stressSeries[i] - stressSeries[i - 1]) ** 2;
	const instability = n > 1 ? Math.sqrt(sumSqDiff / (n - 1)) : 0;

	// step 4: 计算最新值相对历史均值的 Z 分数（基线偏移）
	const today = stressSeries[n - 1]; // 最新值（今天的压力值）
	const history = stressSeries.slice(0, n - 1); // 历史值（不含今天的）
	const histMean = history.reduce((a, b) => a + b, 0) / history.length;
	const histSd = Math.sqrt(history.reduce((a, b) => a + (b - histMean) ** 2, 0) / history.length);
	// 若历史标准差接近 0，退化为阈值比较
	const z = histSd > 1e-9 ? (today - histMean) / histSd : today > histMean ? BASELINE_SHIFT_Z_THRESHOLD : 0;

	return {
		inertia: round(inertia),
		variability: round(sd),
		instability: round(instability),
		baselineOffsetZ: round(z),
		sampleCount: n,
		hasEnoughData: true,
	};
};
