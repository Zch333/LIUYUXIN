/**
 * 单次 Trial（试次）的完整数据结构。
 *
 * 🧠 在心理学实验中，Trial 是最小的实验单元 —— 一次"呈现刺激 + 收集响应"的完整周期。
 * 每次按键、每次计时、每次质控事件都记录在此结构中。
 *
 * 🎯 设计目标：一个 XyTrial 对象必须包含足够信息供离线分析完全重建该 Trial 的过程，
 * 包括计划时间、实际时间、计时偏差、响应信息、质控标记和有效性判定。
 *
 * 📘 TypeScript 语法说明：
 * - `?:` 表示可选属性（optional），即该字段可以 undefined
 * - `string | undefined` 等价于 `string?`，但在 interface 中 `?:` 更简洁
 * - 所有时间字段统一使用毫秒（ms）单位，由 DOMHighResTimeStamp 数值表示
 */
import type { LosslessXinyiId } from '/@/utils/xinyi-id';

export interface XyTrial {
	/** 后端 Task 记录主键（由 Session 关联得到） */
	taskId?: LosslessXinyiId | 0;

	/** 当前 Trial 在 Session 中的序号（从 1 或 0 开始） */
	trialIndex: number;

	/** Trial 子类型标记（如 nback 的 'target' 匹配试次 / 'non-target' 非匹配试次） */
	trialType?: string;

	/** 刺激资源编号（后端 stimuli 表的 ID，用于回溯具体使用了哪个刺激素材） */
	stimulusId?: LosslessXinyiId;

	/** 难度等级标识（如 'n1'、'n2'、'n3' 对应 1-back、2-back、3-back） */
	difficultyLevel: string;

	/** 刺激类型（如 'letter' 字母、'number' 数字、'word' 词语、'color' 颜色等） */
	stimulusType: string;

	/** 刺激文本内容（如字母 'A'、数字 '5'、情绪词 '焦虑' 等）。空串表示纯图形刺激 */
	stimulusContent: string;

	/** 刺激的扩展 JSON 载荷（如图片 URL、颜色值、位置坐标等序列化数据） */
	stimulusPayloadJson?: string;

	/**
	 * 计划呈现时刻（performance.now 域）。
	 * 由 scheduler 根据 isiMs 预先计算："当前时间 + 刺激间隔"。与实际呈现时刻对比
	 * 得到计时偏差 timingErrorMs。这是实验计时精度的核心监控指标。
	 */
	scheduledShowTime: number;

	/**
	 * 实际呈现时刻（performance.now 域）。
	 * 在 requestAnimationFrame 回调中记录，反映真实的屏幕刷新时刻。
	 */
	actualShowTime: number;

	/**
	 * 计时偏差 = actualShowTime - scheduledShowTime（毫秒）。
	 * 正值表示实际呈现晚于计划。实验质控要求此值 < 80ms，否则 Trial 无效。
	 */
	timingErrorMs: number;

	/** 响应发生的系统时刻（performance.now 域，只在按键时记录） */
	responseTime: number;

	/**
	 * 反应时 = responseTime - actualShowTime（毫秒）。
	 * 即从刺激实际呈现在屏幕上到被试按键所经过的时间。
	 * 实验质控要求反应时 >= 120ms（防预期性按键）且 <= 3000ms（防分神超时）。
	 */
	reactionTimeMs: number;

	/** 被试按下的键（KeyboardEvent.code 值，如 'KeyA'、'Digit1'、'ArrowLeft' 等） */
	keyPressed?: string;

	/** 是否回答正确（与 correctCode 比较结果） */
	isCorrect: boolean;

	/** 是否在响应窗口内未按键（超时） */
	isTimeout: boolean;

	/**
	 * 是否发生失焦（focus lost）。窗口 blur 事件触发，表示该 Trial 过程中
	 * 浏览器窗口/页面失去了焦点。失焦可能意味着被试注意力转移，数据不可靠。
	 */
	isFocusLost: boolean;

	/**
	 * 是否发生页面不可见（visibility hidden）。
	 * 通过 document.visibilityState === 'hidden' 检测，发生在切 Tab、
	 * 最小化窗口等场景。此时屏幕内容被试不可见，Trial 数据无效。
	 */
	isVisibilityHidden: boolean;

	/**
	 * 是否退出全屏（fullscreen exit）。
	 * 训练强制全屏以控制实验环境。退出全屏意味着被试可能接触到无关页面内容。
	 */
	isFullscreenExit: boolean;

	/**
	 * 是否检测到长帧（long frame，>50ms）。
	 * 通过 rAF 帧间隔检测。长帧可能由 GC 抖动、系统负载瞬时过高导致，
	 * 表现为一帧耗时 >50ms，对应 <20fps 的刷新率下限，超出此阈值的数据不可靠。
	 */
	isLongFrame: boolean;

	/**
	 * 最终有效性标记。由质量控制系统综合判定：
	 * - 若任一项质控事件被触发 → isValidTrial = false
	 * - 具体原因记录在 invalidReason 中
	 * 前端弃用无效 Trial 后仍保留数据上报，后端（科研端）可选择性分析无效原因。
	 */
	isValidTrial: boolean;

	/** 无效原因逗号拼接字符串（如 'focus_lost,long_frame'），仅 isValidTrial=false 时有值 */
	invalidReason?: string;
}
