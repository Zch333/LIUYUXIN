/**
 * HRV（心率变异性）时域指标计算工具。
 *
 * 🧠 心率变异性（Heart Rate Variability）反映自主神经系统（ANS）的功能状态，
 * 即心跳间隔（RR 间期）的逐拍波动。高 HRV 表示 ANS 调节能力强（健康），
 * 低 HRV 与压力、焦虑、疲劳相关。
 *
 * 本模块计算的时域指标（BLUE.MD 10A.2）：
 * - Mean HR（平均心率）：60000 / meanRR，单位 bpm
 * - SDNN（全部 NN 间期的标准差）：反映总体 HRV
 * - RMSSD（连续差值的均方根）：反映副交感神经（迷走神经）活性
 * - pNN50（相邻 RR 间期差值 > 50ms 的比例）：也反映副交感活性
 *
 * 🎯 前端用途：训练前/后即时预览（快速反馈），不替代后端权威计算。
 * 如心率设备直接连接浏览器（如 Web Bluetooth），前端可即时计算 HRV 预览；
 * 若数据来自后端上传（如 Polar 胸带 → 手机 App → 服务器），则以后端为准。
 *
 * 📘 TypeScript 语法：
 * - `Number.isFinite(v)`：检查 v 是否为有限数值（非 Infinity、非 NaN、非 ±Infinity）
 * - `filter(Boolean)` 的等价写法：`filter(v => Boolean(v))`，去除假值元素
 * - `Math.round(v * p) / p` 是实现保留 d 位小数的常用技巧
 * - 数组解构 `[first, second, ...rest]` 可以方便地取数组前几个元素
 *
 * @see 后端同构：Domain/XyHrvMetrics.cs（以后端为权威计算结果）
 */

/** 最小有效 RR 间期（300ms = 200bpm，心率上限） */
export const MIN_VALID_RR_MS = 300;

/** 最大有效 RR 间期（2000ms = 30bpm，心率下限） */
export const MAX_VALID_RR_MS = 2000;

/** 相邻 RR 间期最大允许相对变化比例（20%），超出则视为伪迹（artifact） */
export const MAX_ADJACENT_DELTA_RATIO = 0.2;

/** 最小样本数：不足则计算结果参考价值有限 */
export const MIN_SAMPLE_COUNT = 5;

/**
 * HRV 时域指标计算结果。
 *
 * @property meanHr - 平均心率（bpm，beats per minute）
 * @property sdnn - SDNN：全部 NN 间期的标准差（ms）
 * @property rmssd - RMSSD：相邻 NN 间期差值的均方根（ms）
 * @property pnn50 - pNN50：相邻差值 >50ms 的占比（%）
 * @property sampleCount - 原始输入样本数
 * @property acceptedCount - 经伪迹剔除后的有效样本数
 * @property artifactRatio - 伪迹占比（原始 - 有效）/ 原始
 */
export interface HrvResult {
	meanHr: number;
	sdnn: number;
	rmssd: number;
	pnn50: number;
	sampleCount: number;
	acceptedCount: number;
	artifactRatio: number;
}

/**
 * 解析文本格式的 RR 间期序列。
 *
 * 🧠 支持多种分隔符（空格、逗号、中文逗号、分号、顿号、换行），
 * 兼容从不同设备/文本源复制粘贴的数据格式。
 *
 * 📘 `text.split(/[\s,;，、；]+/)` 是正则表达式分割：
 * - `\s` 匹配所有空白字符（空格、Tab、换行）
 * - `[,;，、；]` 中括号内的任意字符都是分隔符
 * - `+` 表示一个或多个连续分隔符合并处理
 *
 * @param text - 原始文本（如 "800 805 790 810 795"）
 * @returns 数字数组（只含有限正数）
 */
export const parseRrText = (text: string): number[] =>
	!text
		? []
		: text
				.split(/[\s,;，、；]+/)
				.map((t) => Number(t.trim()))
				.filter((v) => Number.isFinite(v) && v > 0);

/**
 * 伪迹剔除（Artifact Rejection）。
 *
 * 🧠 心率监测设备常见伪迹来源：
 * - 运动干扰（电极片移动）
 * - 接触不良（信号丢失或加倍）
 * - 异位搏动（期前收缩）
 *
 * 剔除规则（逐拍检查）：
 * 1. 超出有效范围 [300ms, 2000ms] → 丢弃
 * 2. 与前一个有效值相比变化 >20%（相对值）→ 丢弃
 *
 * @param rr - 原始 RR 间期序列（毫秒）
 * @returns 经过伪迹剔除后的有效 RR 间期序列
 */
export const rejectArtifacts = (rr: number[]): number[] => {
	const accepted: number[] = [];
	let prev: number | null = null;
	for (const v of rr) {
		if (v < MIN_VALID_RR_MS || v > MAX_VALID_RR_MS) continue;
		if (prev !== null && prev > 0 && Math.abs(v - prev) / prev > MAX_ADJACENT_DELTA_RATIO) continue;
		accepted.push(v);
		prev = v;
	}
	return accepted;
};

/**
 * 四舍五入到指定小数位。
 *
 * @param v - 原始数值
 * @param d - 小数位数（默认 2）
 * @returns 舍入后的数值
 */
const round = (v: number, d = 2) => {
	const p = 10 ** d;
	return Math.round(v * p) / p;
};

/**
 * 计算 HRV 时域指标。
 *
 * 🧠 算法（Task Force of the European Society of Cardiology, 1996 标准）：
 * 1. Mean RR → Mean HR：HR = 60000 / meanRR
 * 2. SDNN = √[ Σ(RRᵢ - μ)² / N ]
 * 3. RMSSD = √[ Σ(RRᵢ₊₁ - RRᵢ)² / (N-1) ]
 * 4. pNN50 = (count(|diff| > 50ms) / (N-1)) × 100%
 *
 * @param rawRr - 原始 RR 间期数组（可含伪迹）
 * @returns HRV 计算结果（含伪迹统计）
 */
export const computeHrv = (rawRr: number[]): HrvResult => {
	if (!rawRr.length) return { meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, sampleCount: 0, acceptedCount: 0, artifactRatio: 0 };
	const accepted = rejectArtifacts(rawRr);
	const n = accepted.length;
	const artifactRatio = (rawRr.length - n) / rawRr.length;
	if (!n) {
		return {
			meanHr: 0,
			sdnn: 0,
			rmssd: 0,
			pnn50: 0,
			sampleCount: rawRr.length,
			acceptedCount: 0,
			artifactRatio: round(artifactRatio, 4),
		};
	}
	const mean = accepted.reduce((a, b) => a + b, 0) / n;
	const meanHr = mean > 0 ? 60000 / mean : 0;
	const variance = accepted.reduce((a, b) => a + (b - mean) ** 2, 0) / n;
	const sdnn = Math.sqrt(variance);
	let sumSqDiff = 0;
	let nn50 = 0;
	for (let i = 1; i < n; i++) {
		const diff = accepted[i]! - accepted[i - 1]!;
		sumSqDiff += diff * diff;
		if (Math.abs(diff) > 50) nn50++;
	}
	const rmssd = n > 1 ? Math.sqrt(sumSqDiff / (n - 1)) : 0;
	const pnn50 = n > 1 ? (nn50 / (n - 1)) * 100 : 0;
	return {
		meanHr: round(meanHr),
		sdnn: round(sdnn),
		rmssd: round(rmssd),
		pnn50: round(pnn50),
		sampleCount: rawRr.length,
		acceptedCount: n,
		artifactRatio: round(artifactRatio, 4),
	};
};

/**
 * 解析文本 → 计算 HRV 的一步快捷函数。
 *
 * @param text - RR 间期文本（支持多种分隔符）
 * @returns HRV 计算结果
 */
export const computeHrvFromText = (text: string): HrvResult => computeHrv(parseRrText(text));
