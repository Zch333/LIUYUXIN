/**
 * 视角一致性校准工具集（BLUE.MD 10.7.1）。
 *
 * 🧠 为什么需要视角校准？
 * 心理学实验中，刺激的物理大小（毫米）需要转换为屏幕像素大小（px），以确保
 * 在不同屏幕尺寸、分辨率和 DPI 下，被试看到的刺激具有相同的**视角**（Visual Angle）。
 * 视角一致性是实验可重复性的基本要求。
 *
 * 🎯 校准方法：让用户在屏幕上用矩形框对准一张标准银行卡（ISO/IEC 7810 ID-1 卡片，
 * 宽 85.6mm × 高 53.98mm），系统通过银行卡的实际物理宽度与用户在屏幕上绘制的矩形
 * 宽度（像素）计算 pixelsPerMm 转换系数。
 *
 * 📘 TypeScript 语法：
 * - `|` 联合类型：`CalibrationSnapshot['source']` 只能是 'card' 或 'none'
 * - `window.devicePixelRatio` 返回设备像素比（物理像素 / CSS 像素），如 Retina 屏为 2
 * - `typeof window !== 'undefined'` 是 SSR（服务端渲染）安全检查，防止在 Node.js
 *   环境中访问 window 对象报错
 */

/** ISO/IEC 7810 ID-1 标准卡片宽度（毫米）—— 银行卡、身份证标准尺寸 */
export const ID1_CARD_WIDTH_MM = 85.6;

/** ISO/IEC 7810 ID-1 标准卡片高度（毫米） */
export const ID1_CARD_HEIGHT_MM = 53.98;

/**
 * 校准快照 —— 记录一次校准的结果和上下文。
 *
 * @property rectWidthPx - 用户绘制的矩形宽度（CSS 像素）
 * @property pixelsPerMm - 像素与毫米的转换系数（px/mm）
 * @property devicePixelRatio - 校准时的设备像素比
 * @property screenWidth - 屏幕宽度（CSS 像素）
 * @property screenHeight - 屏幕高度（CSS 像素）
 * @property calibratedAt - 校准时间（ISO 8601 字符串）
 * @property source - 校准来源：'card'=银行卡校准，'none'=未校准/降级
 */
export interface CalibrationSnapshot {
	rectWidthPx: number;
	pixelsPerMm: number;
	devicePixelRatio: number;
	screenWidth: number;
	screenHeight: number;
	calibratedAt: string;
	source: 'card' | 'none';
}

/**
 * 根据矩形宽度（像素）和银行卡实际宽度（毫米）计算转换系数。
 *
 * 公式：pixelsPerMm = rectWidthPx / cardWidthMm
 * 即屏幕上每毫米对应多少个 CSS 像素。
 *
 * @param rectWidthPx - 用户在屏幕上绘制的矩形宽度（像素）
 * @param cardWidthMm - 银行卡物理宽度（默认 85.6mm）
 * @returns 转换系数（px/mm），无效输入返回 0
 */
export const computePixelsPerMm = (rectWidthPx: number, cardWidthMm = ID1_CARD_WIDTH_MM): number => {
	if (rectWidthPx <= 0 || cardWidthMm <= 0) return 0;
	return rectWidthPx / cardWidthMm;
};

/**
 * 将物理尺寸（毫米）转换为屏幕像素。
 *
 * @param mm - 物理尺寸（毫米）
 * @param pixelsPerMm - 转换系数
 * @returns 对应的 CSS 像素值
 */
export const mmToPx = (mm: number, pixelsPerMm: number): number => (pixelsPerMm <= 0 ? 0 : mm * pixelsPerMm);

/**
 * 创建"未校准"的校准快照（降级模式）。
 *
 * 🎯 当用户跳过或无法完成校准时，系统仍可降级运行，但 pixelsPerMm 为 0
 * 表示刺激大小为未经校准的默认值，数据记录中标记 source='none' 供后续分析。
 *
 * @returns 降级校准快照
 */
export const noneCalibration = (): CalibrationSnapshot => ({
	rectWidthPx: 0,
	pixelsPerMm: 0,
	devicePixelRatio: typeof window !== 'undefined' ? window.devicePixelRatio || 1 : 1,
	screenWidth: typeof window !== 'undefined' ? window.screen?.width ?? 0 : 0,
	screenHeight: typeof window !== 'undefined' ? window.screen?.height ?? 0 : 0,
	calibratedAt: new Date().toISOString(),
	source: 'none',
});

/**
 * 检查是否需要重新校准。
 *
 * 🧠 当用户切换显示器、改变显示缩放设置、或窗口移动到不同 DPI 的屏幕时，
 * 已保存的校准数据会失效。本函数检测这些环境变量的相对变化是否超过容差。
 *
 * 漂移计算：`|a - b| / b` 相对误差，b=0 时返回 1（100% 漂移，需要重校准）。
 *
 * @param cached - 已缓存的历史校准快照
 * @param current - 当前环境参数
 * @param tolerance - 相对误差容差（默认 5%）
 * @returns 是否需要重新校准
 */
export const needsRecalibration = (
	cached: CalibrationSnapshot | null | undefined,
	current: Pick<CalibrationSnapshot, 'devicePixelRatio' | 'screenWidth' | 'screenHeight'>,
	tolerance = 0.05
): boolean => {
	if (!cached || cached.source !== 'card' || cached.pixelsPerMm <= 0) return true;
	const drift = (a: number, b: number) => (b <= 0 ? 1 : Math.abs(a - b) / b);
	return (
		drift(current.devicePixelRatio, cached.devicePixelRatio) > tolerance ||
		drift(current.screenWidth, cached.screenWidth) > tolerance ||
		drift(current.screenHeight, cached.screenHeight) > tolerance
	);
};

/** localStorage 存储键名 */
const STORAGE_KEY = 'xy-calibration-snapshot';

/**
 * 从 localStorage 加载已缓存的校准快照。
 *
 * @returns 校准快照对象，不存在或解析失败时返回 null
 */
export const loadCalibration = (): CalibrationSnapshot | null => {
	try {
		const raw = localStorage.getItem(STORAGE_KEY);
		return raw ? (JSON.parse(raw) as CalibrationSnapshot) : null;
	} catch {
		return null;
	}
};

/**
 * 将校准快照保存到 localStorage。
 *
 * ⚠️ 异常被沉默（catch 无操作），因为 localStorage 可能在隐私模式下抛配额异常，
 * 但校准数据不是关键数据，保存失败不影响训练流程。
 *
 * @param snapshot - 要保存的校准快照
 */
export const saveCalibration = (snapshot: CalibrationSnapshot) => {
	try {
		localStorage.setItem(STORAGE_KEY, JSON.stringify(snapshot));
	} catch {
		/* ignore quota（隐私模式或无痕浏览可能限制 localStorage） */
	}
};
