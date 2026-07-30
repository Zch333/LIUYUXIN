/**
 * 心忆轻训支持的实验范式类型枚举。
 *
 * 🧠 认知心理学背景：
 * - nback（N-back）：经典工作记忆刷新（Updating）范式，要求被试判断当前刺激
 *   是否与 N 个之前出现的刺激相同，持续刷新工作记忆内容。
 * - emotional-stroop（情绪 Stroop）：情绪干扰抑制范式，情绪词颜色命名，
 *   评估情绪刺激对认知控制的干扰效应。
 * - spatial-span（空间跨度）：视空间模板训练，记忆方块位置顺序并复述。
 * - digit-backward（数字倒背）：语音环路训练，听数字序列后倒序复述。
 * - emotion-log（情绪日志）：每日压力自评，追踪情绪波动轨迹（非严格实验范式）。
 * - control-reading（主动对照阅读）：RCT 主动对照组活动，阅读科普文章。
 * - dot-probe（点探测）：注意偏向修正范式，训练注意脱离威胁刺激。
 *
 * 📘 TypeScript 语法：`type XyTaskKind = 'a' | 'b' | ...` 称字符串字面量联合类型。
 * 每个候选值必须是精确字符串，不能是 `string` 类型。编译期约束允许的值集合，
 * 超出则报类型错误，比运行时校验更早发现问题。适合做有限枚举值。
 */
import type { LosslessXinyiId } from '/@/utils/xinyi-id';

export type XyTaskKind =
	| 'nback'
	| 'emotional-stroop'
	| 'spatial-span'
	| 'digit-backward'
	| 'emotion-log'
	| 'control-reading'
	| 'dot-probe';

/**
 * 单次训练任务的配置参数。
 *
 * 🎯 每条训练 Session（会话）对应一个 XyTaskConfig，定义该 Session 的范式类型、
 * 试次数、各阶段时间参数等。运行时由后端 Task 表的 paramsJson 解析填充。
 *
 * @property id - 后端 Task 记录主键（可选，前端暂存时可能为空）
 * @property name - 任务名称（如"2-back 训练"、"情绪 Stroop"）
 * @property kind - 范式类型，见 {@link XyTaskKind}
 * @property totalTrials - 本次 Session 计划总 Trial 数
 * @property stimulusDurationMs - 刺激呈现时长（毫秒）。例如 N-back 中数字/字母的
 *   展示时间，情绪 Stroop 中情绪词的展示时间
 * @property responseWindowMs - 从刺激呈现开始允许按键的响应窗口时长（毫秒）
 * @property isiMs - 刺激间间隔（Inter-Stimulus Interval），上一刺激清除到下一刺激
 *   呈现的间隔时长（毫秒）
 * @property nValue - N-back 特有：N 值（如 1-back、2-back），其他范式可选
 */
export interface XyTaskConfig {
	id?: LosslessXinyiId;
	name: string;
	kind: XyTaskKind;
	totalTrials: number;
	stimulusDurationMs: number;
	responseWindowMs: number;
	isiMs: number;
	nValue?: number;
}
