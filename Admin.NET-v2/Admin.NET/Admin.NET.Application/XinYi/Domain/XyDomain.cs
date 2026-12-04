using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Admin.NET.Application;

// ============================================================================
// 函数式核心层（Functional Core）
// 本文件中的所有方法均为纯函数（Pure Function）：无副作用、确定性、可单元测试、可审计。
// 不依赖任何数据库、网络、文件系统或框架运行时状态。
// 副作用（数据库读写、审计写入、通知发送）由应用层（Imperative Shell）负责。
// ============================================================================

/// <summary>
/// 被试（Participant）生命周期状态流转领域函数。
///
/// 背景：被试的生命周期管理是"心忆轻训"的核心控制流程——从账号开通、知情同意签署、
/// 基线测评完成、日常训练推进、到最终完成或退出，每一步都有严格的状态约束。
/// 本类采用有限状态机（Finite State Machine, FSM）模板，定义合法状态转换路径，
/// 非法转换直接拒绝，保证被试数据在不同阶段的一致性和完整性。
///
/// 状态流转总览：
///   PendingLogin → PendingConsent → PendingBaseline → Training → Completed
///                                                                    → Withdrawn
///                                               Training → Paused ↗
///                                               Training → Lost
///   任何状态 → Frozen（管理员冻结）
///   Frozen → PendingLogin（解冻后重新激活）
///
/// ✅ 纯函数：无副作用，不依赖数据库或 HTTP 上下文。
/// </summary>
public static class XyParticipantStateMachine
{
    /// <summary>
    /// 合法状态转换映射表。
    /// 数据结构：Dictionary（键为当前状态）→ HashSet（值为允许的目标状态集合）。
    /// 使用集合初始化器（Collection Initializer）和索引器语法（C# 6.0+ 的 `[key] = value`）。
    /// 使用 HashSet 确保每个目标状态只出现一次，避免重复。
    /// </summary>
    private static readonly Dictionary<XyParticipantStatusEnum, HashSet<XyParticipantStatusEnum>> Transitions = new()
    {
        [XyParticipantStatusEnum.PendingLogin] = new() { XyParticipantStatusEnum.PendingConsent, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.PendingConsent] = new() { XyParticipantStatusEnum.PendingBaseline, XyParticipantStatusEnum.Withdrawn, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.PendingBaseline] = new() { XyParticipantStatusEnum.Training, XyParticipantStatusEnum.Withdrawn, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Training] = new() { XyParticipantStatusEnum.Paused, XyParticipantStatusEnum.Completed, XyParticipantStatusEnum.Withdrawn, XyParticipantStatusEnum.Lost, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Paused] = new() { XyParticipantStatusEnum.Training, XyParticipantStatusEnum.Withdrawn, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Withdrawn] = new() { XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Lost] = new() { XyParticipantStatusEnum.Training, XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Completed] = new() { XyParticipantStatusEnum.Frozen },
        [XyParticipantStatusEnum.Frozen] = new() { XyParticipantStatusEnum.PendingLogin, XyParticipantStatusEnum.PendingConsent, XyParticipantStatusEnum.PendingBaseline, XyParticipantStatusEnum.Training },
    };

    /// <summary>
    /// 判断从当前状态到目标状态的转换是否合法。
    /// 使用 TryGetValue（O(1) 字典查找）避免 KeyNotFoundException。
    /// out var allowed：内联变量声明（C# 7.0 特性），在调用处直接声明变量。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="current">当前被试状态</param>
    /// <param name="target">期望流转到的目标状态</param>
    /// <returns>true 表示合法可流转，false 表示非法转换</returns>
    public static bool CanTransition(XyParticipantStatusEnum current, XyParticipantStatusEnum target)
    {
        return Transitions.TryGetValue(current, out var allowed) && allowed.Contains(target);
    }

    /// <summary>
    /// 执行状态转换：合法则返回新状态，非法则抛出异常（Fail Fast）。
    /// 这是命令式外壳（Imperative Shell）调用的入口，非法转换通过异常及时暴露，
    /// 不在静默失败（Silent Failure）的逻辑中继续执行。
    /// ✅ 纯函数（但抛出异常在严格定义下属于副作用，这里作为"保护性断言"使用）。
    /// </summary>
    /// <param name="current">当前被试状态</param>
    /// <param name="target">期望流转到的目标状态</param>
    /// <returns>转换后的新状态（即 target）</returns>
    /// <exception cref="InvalidOperationException">当转换非法时抛出</exception>
    public static XyParticipantStatusEnum Transition(XyParticipantStatusEnum current, XyParticipantStatusEnum target)
    {
        if (!CanTransition(current, target))
            // 使用字符串插值格式化错误信息，包含当前状态和目标状态便于调试
            throw new InvalidOperationException($"被试状态非法转换：{current} -> {target}");
        return target;
    }

    /// <summary>
    /// 知情同意签署后的便捷状态推进。
    /// 仅当当前状态为 PendingConsent（待知情同意）时推进到 PendingBaseline（待基线测评），
    /// 其他状态下保持不动（因为状态机不允许从其他状态直接跳转到 PendingBaseline）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="current">当前被试状态</param>
    /// <returns>签署后应流转到的状态</returns>
    public static XyParticipantStatusEnum OnConsentSigned(XyParticipantStatusEnum current)
    {
        // 使用三元表达式（Ternary Operator）?: 替代 if-else，更简洁
        return current == XyParticipantStatusEnum.PendingConsent
            ? XyParticipantStatusEnum.PendingBaseline
            : current;
    }

    /// <summary>
    /// 基线测评完成后的便捷状态推进。
    /// 仅当当前状态为 PendingBaseline（待基线测评）时推进到 Training（训练中）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="current">当前被试状态</param>
    /// <returns>基线完成后应流转到的状态</returns>
    public static XyParticipantStatusEnum OnBaselineCompleted(XyParticipantStatusEnum current)
    {
        return current == XyParticipantStatusEnum.PendingBaseline
            ? XyParticipantStatusEnum.Training
            : current;
    }
}

/// <summary>
/// 知情同意（Informed Consent）门控领域函数。
///
/// 伦理/合规背景：
/// 根据《涉及人的生物医学研究伦理审查办法》和《个人信息保护法》，
/// 青少年（&lt;18 岁）参与心理学研究需要满足双重同意（Dual Consent）：
///   1. 被试本人签署知情同意书（了解研究目的、流程、风险和权益）
///   2. 未成年人的父母或监护人同意授权
/// 此外，对于线下签署纸质版的情况，允许管理员代为确认（OfflineGuardianConfirmed）。
///
/// 本类封装了完整的门控判断逻辑，前端只消费返回的 gatingStep 字符串，
/// 不在前端页面散落任何业务规则（保持前端纯净）。
///
/// ✅ 纯函数：所有判断基于输入参数，不查数据库。
/// </summary>
public static class XyConsentGating
{
    /// <summary>
    /// 判断被试是否已通过知情同意门控（含未成年人监护人授权校验）。
    /// 使用 C# 9.0 的模式匹配（Pattern Matching）语法：
    /// `consentStatus is XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed`
    /// 比传统的 `==` 或 `switch` 更简洁、可读性更好。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="consentStatus">被试个人知情同意状态</param>
    /// <param name="guardianConsentStatus">监护人授权状态</param>
    /// <param name="isMinor">是否未成年人（&lt; 18 岁）</param>
    /// <returns>true 表示已通过门控，可进入后续流程</returns>
    public static bool IsConsentPassed(XyConsentStatusEnum consentStatus, XyConsentStatusEnum guardianConsentStatus, bool isMinor)
    {
        // 检查被试本人是否已同意（签署或线下确认）
        var selfPassed = consentStatus is XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed;
        if (!selfPassed) return false;

        // 成年人只需本人同意即可
        if (!isMinor) return true;

        // 未成年人还需要监护人授权
        return guardianConsentStatus is XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed;
    }

    /// <summary>
    /// 解析今日任务页面的门控步骤（Gating Step）。
    ///
    /// 门控优先级（从上到下逐一检查，第一个命中即返回）：
    ///   1. finished → 已完成/退出/失访/冻结（终态）
    ///   2. consent → 知情同意未通过
    ///   3. guardian → 未成年人监护人授权未通过
    ///   4. risk_rest → 高风险（>=橙色）时暂停训练
    ///   5. device_check → 设备检测未完成
    ///   6. baseline → T0 基线测评未完成
    ///   7. completed/training → 今日训练已完成/待训练
    ///
    /// 前端根据 gatingStep 展示不同页面和提示文案。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="status">被试生命周期状态</param>
    /// <param name="consentStatus">知情同意状态</param>
    /// <param name="guardianConsentStatus">监护人授权状态</param>
    /// <param name="isMinor">是否未成年人</param>
    /// <param name="riskLevel">当前风险等级</param>
    /// <param name="deviceChecked">今日是否已完成设备检测</param>
    /// <param name="hasT0ScaleTodo">是否仍有未完成的 T0 基线测评</param>
    /// <param name="todayTrainingFinished">今日训练是否已完成</param>
    /// <returns>门控步骤标识字符串：consent/guardian/risk_rest/device_check/baseline/training/completed/finished</returns>
    public static string ResolveGatingStep(
        XyParticipantStatusEnum status,
        XyConsentStatusEnum consentStatus,
        XyConsentStatusEnum guardianConsentStatus,
        bool isMinor,
        XyRiskLevelEnum riskLevel,
        bool deviceChecked,
        bool hasT0ScaleTodo,
        bool todayTrainingFinished)
    {
        // Step 1: 终态检查（已完成/退出/失访/冻结），使用模式匹配 `is` + `or` 组合
        if (status is XyParticipantStatusEnum.Completed or XyParticipantStatusEnum.Withdrawn
            or XyParticipantStatusEnum.Lost or XyParticipantStatusEnum.Frozen)
            return "finished";

        // Step 2: 知情同意门控
        // 使用 `is not` 模式匹配（C# 9.0）取反判断，比 `!(...)` 更可读
        if (consentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            return "consent";

        // Step 3: 未成年人监护人授权门控
        if (isMinor && guardianConsentStatus is not (XyConsentStatusEnum.Signed or XyConsentStatusEnum.OfflineGuardianConfirmed))
            return "guardian";

        // Step 4: 高风险时暂停高负荷训练（保护机制）
        if (riskLevel >= XyRiskLevelEnum.Orange)
            return "risk_rest";

        // Step 5: 设备检测未完成
        if (!deviceChecked)
            return "device_check";

        // Step 6: T0 基线测评未完成
        if (hasT0ScaleTodo || status == XyParticipantStatusEnum.PendingBaseline)
            return "baseline";

        // Step 7: 今日训练状态判断
        return todayTrainingFinished ? "completed" : "training";
    }
}

/// <summary>
/// Trial 有效性判定领域函数。
///
/// 心理学/实验背景：
/// 在认知心理学实验中，Trial 数据存在多种污染源（Noise Sources）：
///   - 预期性反应（Anticipatory Response）：未等到刺激出现就按键，反应时极短（&lt; 100ms）
///   - 分神（Inattention / Mind Wandering）：注意力漂离任务，反应时极长（> 3000ms）
///   - 环境干扰：切屏离开页面、退出全屏、浏览器失焦等
///   - 硬件伪迹：长帧（卡顿）破坏刺激呈现的精确时序
/// 这些污染数据如果不剔除，将显著影响实验统计功效，做 RCT 分析时可能导致假阴性。
///
/// 根据蓝图第 9.5 节和 profession.md 的质控规则，本类负责判定单个 Trial 是否纳入有效分析。
/// ✅ 纯函数：输入相同则输出相同，不依赖任何外部状态。
/// </summary>
public static class XyTrialValidity
{
    /// <summary>
    /// 反应时下限阈值（100ms），低于此值视为预期性过早反应。
    /// 心理学依据：人类的简单反应时（Simple Reaction Time）下限约为 100~150ms，
    /// 低于 100ms 的"反应"不可能是有意识的认知处理结果，极大概率是按键精灵/连点器或预期性按压。
    /// </summary>
    public const double MinValidReactionTimeMs = 100.0;

    /// <summary>
    /// 反应时上限阈值（3000ms = 3 秒），高于此值视为严重分神。
    /// 认知实验的单个 Trial 通常在 1~2 秒内完成，超过 3 秒说明被试注意力已脱离任务。
    /// </summary>
    public const double MaxValidReactionTimeMs = 3000.0;

    /// <summary>
    /// 判定单个 Trial 是否为有效分析数据，并给出无效原因。
    /// 判定优先级：超时 > 反应时过短 > 反应时过长 > 切屏 > 退出全屏 > 失焦 > 长帧。
    /// 每个条件相互独立（独立 if），返回第一个命中的无效原因。
    ///
    /// 返回值使用 C# 7.0 的元组语法（Tuple）：(bool IsValid, string InvalidReason)
    /// 元组允许方法返回多个值而无需定义专门的输出类。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="reactionTimeMs">反应时（毫秒），前端通过 performance.now() 精确采集</param>
    /// <param name="isTimeout">是否超时未作答</param>
    /// <param name="isFocusLost">是否发生浏览器失焦（如切换到其他标签页）</param>
    /// <param name="isVisibilityHidden">是否发生切屏/页面隐藏（Document.hidden 事件）</param>
    /// <param name="isFullscreenExit">是否退出全屏（全屏 API 必须全程保持）</param>
    /// <param name="isLongFrame">是否出现长帧/卡顿（requestAnimationFrame 间隔异常）</param>
    /// <returns>元组：(是否有效, 无效原因字符串)</returns>
    public static (bool IsValid, string InvalidReason) Evaluate(
        double reactionTimeMs,
        bool isTimeout,
        bool isFocusLost,
        bool isVisibilityHidden,
        bool isFullscreenExit,
        bool isLongFrame)
    {
        // Step 1: 超时未作答（优先级最高）
        if (isTimeout)
            return (false, "TimeoutNoResponse");

        // Step 2: 反应时过短（< 100ms），疑似按键精灵或预期性反应
        if (reactionTimeMs > 0 && reactionTimeMs < MinValidReactionTimeMs)
            return (false, "ReactionTimeTooFast");

        // Step 3: 反应时过长（> 3000ms），严重分神
        if (reactionTimeMs > MaxValidReactionTimeMs)
            return (false, "ReactionTimeTooSlow");

        // Step 4: 切屏/页面隐藏（Document.hidden）= 实验环境被破坏
        if (isVisibilityHidden)
            return (false, "VisibilityHidden");

        // Step 5: 退出全屏 = 强制全屏模式被打破
        if (isFullscreenExit)
            return (false, "FullscreenExit");

        // Step 6: 浏览器失焦 = 注意力脱离实验窗口
        if (isFocusLost)
            return (false, "FocusLost");

        // Step 7: 长帧 = 刺激呈现时间误差过大（可能破坏阈下刺激控制精度）
        if (isLongFrame)
            return (false, "LongFrame");

        // 所有检查通过，Trial 有效，无效原因为空字符串
        return (true, string.Empty);
    }

    /// <summary>
    /// 批量检测 Session 级别的异常反应时模式（反作弊 / Cheat Detection）。
    /// 如果检测到以下模式，标记整个 Session 为可疑：
    ///   1. 连续 3+ 个 Trial 反应时完全一致（精确到毫秒）— 疑似机器生成
    ///   2. 过快 Trial（&lt; 100ms）占比超过 10% — 疑似按键精灵
    /// 这些判定结果不会直接拒绝数据，而是标记为可疑，由后续人工审核。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="reactionTimes">Session 内所有有效 Trial 的反应时列表（毫秒）</param>
    /// <returns>元组：(是否可疑, 可疑原因)，可疑原因为空字符串时表示无可疑</returns>
    public static (bool IsSuspicious, string Reason) DetectSuspiciousPattern(IReadOnlyList<double> reactionTimes)
    {
        // 样本太少（< 5 个）无法得出统计结论，直接返回不怀疑
        if (reactionTimes.Count < 5) return (false, string.Empty);

        // === 检测 1: 连续相同反应时 ===
        var consecutiveSameCount = 1;
        var maxConsecutiveSame = 1;
        for (var i = 1; i < reactionTimes.Count; i++)
        {
            // 使用 Math.Abs(差值) < 0.001 做浮点数等值比较（避免直接 == 的精度问题）
            if (Math.Abs(reactionTimes[i] - reactionTimes[i - 1]) < 0.001)
            {
                consecutiveSameCount++;
                maxConsecutiveSame = Math.Max(maxConsecutiveSame, consecutiveSameCount);
            }
            else
            {
                consecutiveSameCount = 1; // 重置连续计数
            }
        }

        // 连续 3+ 个完全相同的反应时，极有可能是机器伪造
        if (maxConsecutiveSame >= 3)
            return (true, "ConsecutiveIdenticalReactionTime");

        // === 检测 2: 过快 Trial 占比 ===
        // 使用 LINQ Count 方法统计过快的 Trial 数量
        var tooFastCount = reactionTimes.Count(rt => rt > 0 && rt < MinValidReactionTimeMs);
        var tooFastRate = (double)tooFastCount / reactionTimes.Count;
        if (tooFastRate > 0.1) // 超过 10% 视为可疑
            return (true, "TooManyFastTrials");

        // 两个检测都通过，Session 行为正常
        return (false, string.Empty);
    }
}

/// <summary>
/// 风险等级评估领域函数。
///
/// 多源输入融合设计：本类接收来自不同数据源的风险信号，融合后输出最终风险等级。
/// 风险输入源包括：
///   - 量表总分（如 RCADS、SCARED 等标准化焦虑量表）— 定量指标
///   - 连续上升趋势（多轮测评得分持续增长）— 动态指标
///   - 情绪日志风险词命中 — 文本指标
/// 最终风险等级取各输入源的最高结果（保守策略：不遗漏高风险个体）。
///
/// ⚠ 非诊断化红线：本类只产出内部风险等级和教师端行动建议，
/// 不生成任何面向学生的结论文案（那些在 XyFeedbackGenerator 中处理）。
///
/// ✅ 纯函数：不查数据库，阈值由调用方传入（配置表驱动）。
/// </summary>
public static class XyRiskAssessment
{
    /// <summary>
    /// 根据量表总分和配置阈值（Yellow/Orange/Red 三级），判定风险等级。
    /// 阈值由数据库配置表驱动，不在代码中硬编码，支持不同量表的不同划分线。
    /// 比较使用 decimal（高精度 128 位数值型），适合分数计算，避免 double 浮点误差。
    /// 逻辑为顺序比较：从最高阈值（Red）向下检查，命中即返回。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="totalScore">量表总分</param>
    /// <param name="yellowThreshold">黄色预警阈值（>= 此值触发黄色）</param>
    /// <param name="orangeThreshold">橙色预警阈值（>= 此值触发橙色）</param>
    /// <param name="redThreshold">红色预警阈值（>= 此值触发红色）</param>
    /// <returns>应触发的风险等级</returns>
    public static XyRiskLevelEnum AssessByScore(decimal totalScore, decimal yellowThreshold, decimal orangeThreshold, decimal redThreshold)
    {
        // 从高到低检查，命中即返回（注意：顺序不能乱，否则低阈值会覆盖高阈值）
        if (totalScore >= redThreshold) return XyRiskLevelEnum.Red;
        if (totalScore >= orangeThreshold) return XyRiskLevelEnum.Orange;
        if (totalScore >= yellowThreshold) return XyRiskLevelEnum.Yellow;
        return XyRiskLevelEnum.Green;
    }

    /// <summary>
    /// 根据连续上升趋势（Upward Trend）判定是否升级风险等级。
    /// 心理学依据：单次高得分可能是偶发因素（如前一天没睡好），
    /// 但连续多轮得分持续上升提示可能存在进行性恶化的趋势。
    /// 规则：若最近 >= 3 次测评得分严格递增（后一次 > 前一次），自动提升一级风险。
    /// 最多升到红色（不会从绿色直接跳到红色，只升一级）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="recentScores">最近 N 次测评得分（按时间正序，末位为最近一次）</param>
    /// <param name="currentLevel">当前风险等级</param>
    /// <returns>调整后的风险等级</returns>
    public static XyRiskLevelEnum AdjustForUpwardTrend(IReadOnlyList<decimal> recentScores, XyRiskLevelEnum currentLevel)
    {
        // 至少需要 3 次才能判断趋势
        if (recentScores.Count < 3) return currentLevel;

        // 检查是否严格递增（后一次严格大于前一次）
        var isUpward = true;
        for (var i = 1; i < recentScores.Count; i++)
        {
            if (recentScores[i] <= recentScores[i - 1])
            {
                isUpward = false;
                break;
            }
        }

        // 不是严格递增趋势，保持当前等级
        if (!isUpward) return currentLevel;

        // 连续上升，提升一级（最多升到红色）
        // enum 支持算术运算：currentLevel + 1 等价于下一个枚举值
        return currentLevel < XyRiskLevelEnum.Red ? currentLevel + 1 : currentLevel;
    }

    /// <summary>
    /// 根据情绪日志风险词触发情况，判定是否需要升级风险等级。
    /// 情绪日志中的风险词（经 XyEmotionRiskPolicy.Evaluate 判定）是独立于量表得分的风险信号。
    /// 规则：命中风险词至少升级到黄色，不超过黄色（更高级别由其他触发条件决定）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="hasRiskKeyword">情绪日志是否触发了风险词规则</param>
    /// <param name="currentLevel">当前风险等级</param>
    /// <returns>调整后的风险等级（至少到黄色，不降级）</returns>
    public static XyRiskLevelEnum AdjustForEmotionLog(bool hasRiskKeyword, XyRiskLevelEnum currentLevel)
    {
        if (!hasRiskKeyword) return currentLevel;
        // 三目运算符：当前等级低于 Yellow 时设为 Yellow，否则保持
        return currentLevel < XyRiskLevelEnum.Yellow ? XyRiskLevelEnum.Yellow : currentLevel;
    }

    /// <summary>
    /// 根据风险等级生成非诊断化建议行动文案（供教师端/运营端使用）。
    /// ⚠ 这些是面向教师/管理员的内部行动建议，不是面向学生的结论文案。
    /// 采用 switch 表达式优雅处理枚举的所有分支，`_` 弃元模式作为兜底。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="level">风险等级</param>
    /// <returns>面向教师的建议行动文案</returns>
    public static string SuggestedAction(XyRiskLevelEnum level)
    {
        return level switch
        {
            XyRiskLevelEnum.Green => "正常关注，保持规律训练。",
            XyRiskLevelEnum.Yellow => "建议普通关怀，提醒其完成训练。",
            XyRiskLevelEnum.Orange => "建议教师查看，观察一周，必要时联系校心理中心进一步评估。",
            XyRiskLevelEnum.Red => "建议启动学校既有危机流程，快速响应。",
            _ => "未知风险等级。"
        };
    }
}

/// <summary>
/// 通用哈希计算领域函数。
/// 用于签署指纹（Signature Hash）、数据锁库摘要、随机种子生成等场景。
///
/// 设计理由：不使用 string.GetHashCode() 是因为它的实现是运行时特定的（Runtime-specific），
/// 同一字符串在 .NET Framework / .NET Core / Mono 上可能产生不同的哈希值，
/// 且跨进程/跨架构不稳定。本类使用标准的 SHA256 哈希保证跨平台一致性。
/// ✅ 纯函数：无副作用，输入相同则输出相同。
/// </summary>
public static class XyHash
{
    /// <summary>
    /// 计算输入文本的 SHA256 哈希值，输出小写十六进制字符串。
    /// SHA256（Secure Hash Algorithm 256-bit）是密码学安全的哈希函数，具备：
    ///   - 抗原像性（Preimage Resistance）：无法从哈希值反推原始输入
    ///   - 抗碰撞性（Collision Resistance）：极难找到两个不同输入产生相同哈希
    /// 使用 .NET 的 SHA256.HashData 静态方法（.NET 6+ 引入，比创建 SHA256 实例更高效）。
    /// </summary>
    /// <param name="value">需要计算哈希的原始字符串</param>
    /// <returns>小写十六进制字符串（64 字符）</returns>
    public static string Sha256(string value)
    {
        // Encoding.UTF8.GetBytes：将字符串编码为 UTF-8 字节序列
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        // Convert.ToHexString + ToLowerInvariant：字节数组 → 小写十六进制字符串
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// 由文本格式的随机种子转化为确定性整型种子。
    /// 用途：在 RCT 分层随机分配、Trial 伪随机刺激序列生成等场景中，
    /// 需要"相同文本种子 → 相同伪随机序列"的可复现性（Reproducibility）。
    /// 取 SHA256 哈希的前 4 个字节转为 Int32。
    /// </summary>
    /// <param name="randomSeed">文本随机种子（如 "participant_12345_session_20240101"）</param>
    /// <returns>整型种子值（可能为负数，对 Random 类来说仍有效）</returns>
    public static int DeterministicSeed(string randomSeed)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(randomSeed));
        // BitConverter.ToInt32 取前 4 字节转为 Int32（小端序）
        return BitConverter.ToInt32(bytes, 0);
    }

    /// <summary>
    /// 将多个稳定字段组合成确定性整型种子（重载方法 / Overload）。
    /// 自动用 `|` 分隔符拼接各字段后调用主方法。
    /// params 关键字：允许传入任意数量的字符串参数（可变参数 / Variadic Arguments）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="parts">参与拼接的字段列表（如 participantId, sessionId, date）</param>
    /// <returns>组合后的整型种子值</returns>
    public static int DeterministicSeed(params string[] parts)
    {
        // 使用 LINQ Select 处理 null 值（替换为空字符串），用 "|" 连接
        return DeterministicSeed(string.Join("|", parts.Select(u => u ?? string.Empty)));
    }
}

// ============================================================================
// 数据锁库领域守卫（Data Lock Guard, Functional Core）
// 科研数据完整性保护机制——在 RCT 或准实验研究中，数据锁定（Data Lock）是确保
// 分析前数据不被篡改的关键步骤。锁定后原始训练/测评数据不可修改，
// 解锁需要审批流程并记录原因。
// ============================================================================

/// <summary>
/// 数据锁库领域守卫。
///
/// 科研合规背景：
/// 在临床/教育 RCT 中，数据分析前需要执行"数据库锁定"（Database Lock），
/// 防止在分析过程中数据被修改导致结果偏差。锁定后：
///   - 原始训练和量表测评数据不可修改
///   - 所有导出必须关联锁库版本号
///   - 解锁需要审批流程，记录解锁原因
///
/// ✅ 纯函数：仅根据"是否存在生效锁"（hasActiveLock）判定写入是否被禁止。
/// 副作用（查锁库记录、写审计日志）由应用层 EnsureProjectWritable 负责。
/// </summary>
public static class XyDataLockGuard
{
    /// <summary>锁库写入被拦截时的审计动作码，用于审计日志的事件类型标识。</summary>
    public const string WriteBlockedAuditAction = "DataLockWriteBlocked";

    /// <summary>
    /// 锁库写入决策（不可变值对象）。
    /// sealed record 类型，包含决策结果、审计信息和对外错误提示。
    /// </summary>
    public sealed record WriteDecision(
        bool IsWriteForbidden,   // 是否禁止写入
        string AuditAction,      // 审计动作码（未锁库时为空字符串）
        string AuditSummary,     // 审计摘要描述
        string ErrorMessage);    // 对外错误提示（不得泄露内部细节）

    /// <summary>
    /// 判断项目是否处于禁止写入原始数据的锁定态。
    /// 表达式体方法（Expression-bodied Method），一行完成。
    /// </summary>
    /// <param name="hasActiveLock">该项目是否存在 IsLocked=true 的锁库记录</param>
    /// <returns>true 表示禁止写入原始训练/测评数据</returns>
    public static bool IsWriteForbidden(bool hasActiveLock) => hasActiveLock;

    /// <summary>
    /// 生成锁库写入决策。
    /// 应用层只负责：查库获取 hasActiveLock、执行审计写入、抛出异常。
    /// 决策逻辑集中在这里保证一致性，不散落在各个 AppService 中。
    /// ⚠ 对外错误提示必须脱敏，不泄露内部锁库机制细节。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="hasActiveLock">项目是否存在生效锁</param>
    /// <param name="blockedDataDescription">被保护的数据范围描述（如"训练数据"）</param>
    /// <param name="errorMessage">对外错误提示，必须脱敏且不泄露内部实现</param>
    /// <returns>写入决策，未锁库时返回允许写入的决策（所有字段为空）</returns>
    public static WriteDecision DecideWriteAccess(bool hasActiveLock, string blockedDataDescription, string errorMessage)
    {
        // 未锁库：快速返回允许写入（所有字符串字段为空）
        if (!IsWriteForbidden(hasActiveLock))
            return new WriteDecision(false, string.Empty, string.Empty, string.Empty);

        // 锁库中：标准化数据范围描述和对外提示（防止空值或过长的原始输入）
        var normalizedDescription = string.IsNullOrWhiteSpace(blockedDataDescription)
            ? "原始科研数据不可修改"
            : blockedDataDescription.Trim();
        var normalizedError = string.IsNullOrWhiteSpace(errorMessage)
            ? "项目已锁库，原始科研数据不可修改"
            : errorMessage.Trim();

        return new WriteDecision(
            true,
            WriteBlockedAuditAction,
            $"锁库后写入被拦截：{normalizedDescription}",
            normalizedError);
    }
}

// ============================================================================
// 星尘积分策略（Stardust Policy, Functional Core）
// 游戏化设计（Gamification）：通过正向奖励（完成训练得星尘）和衰减机制
// （漏训后恢复训练时扣减星尘）激励青少年学员保持规律训练习惯。
// 纯函数：只根据训练日期、历史完成日期和规则参数生成结算决策，不读写数据库。
// ============================================================================

/// <summary>
/// 星尘（Stardust）积分与连续训练衰减策略。
///
/// 行为心理学设计：
///   - 正向强化（Positive Reinforcement）：每次完成训练获得星尘奖励，
///     让训练行为与即时正反馈关联，增强内在动机（Intrinsic Motivation）。
///   - 损失厌恶（Loss Aversion）：漏训后恢复训练时扣减星尘，
///     利用"避免损失"的心理倾向（损失的心理权重约是收益的 2 倍）促进训练连续性。
///   - 不变量规则：奖励与衰减在一次 DecideTrainingCompletionReward 中同时给出，
///     当日已发放过奖励不再重复衰减，衰减只在"恢复训练"（即中断后再次训练）时结算。
///
/// ✅ 纯函数：只根据输入参数生成决策，不读写数据库。
/// </summary>
public static class XyStardustPolicy
{
    /// <summary>每日训练奖励策略编码，用于关联配置表中的规则记录。</summary>
    public const string DailyTrainingRuleCode = "DailyTraining";
    /// <summary>星尘衰减策略编码。</summary>
    public const string StardustDecayRuleCode = "StardustDecay";
    /// <summary>训练 Session 积分来源类型标识。</summary>
    public const string TrainingSessionSourceType = "TrainingSession";
    /// <summary>星尘衰减来源类型标识。</summary>
    public const string StardustDecaySourceType = "StardustDecay";

    /// <summary>默认每次完成训练的基础奖励（10 星尘）。</summary>
    public const int DefaultDailyTrainingPoints = 10;
    /// <summary>默认每日训练奖励上限（10 星尘），防止一日多次训练刷分。</summary>
    public const int DefaultDailyTrainingLimit = 10;
    /// <summary>每漏训一天扣减的星尘（2 星尘/天）。</summary>
    public const int DefaultDecayPerMissedDay = 2;
    /// <summary>单次恢复训练最多扣减的星尘（10 星尘），防止长期中断后一次性扣光。</summary>
    public const int DefaultMaxDecayPoints = 10;

    /// <summary>
    /// 星尘奖励/衰减决策结果（不可变值对象）。
    /// 包含奖励分、衰减分、漏训天数和连续训练天数，以及给前端展示的摘要文案。
    /// NetPoints 是计算属性（Computed Property），使用表达式体语法计算净得分。
    /// </summary>
    public sealed record TrainingRewardDecision(
        int RewardPoints,   // 正向奖励星尘数（>= 0）
        int DecayPoints,    // 衰减星尘数（<= 0，负值表示扣减）
        int MissedDays,     // 漏训天数（从上次训练到本次之间的间隔天数 - 1）
        int StreakDays,     // 连续训练天数
        string Summary)     // 前端展示的摘要文案
    {
        /// <summary>净获得星尘（奖励 + 衰减，负值表示净扣减）。</summary>
        public int NetPoints => RewardPoints + DecayPoints;
    }

    /// <summary>
    /// 根据一次训练完成事件生成星尘奖励与漏训衰减决策。
    ///
    /// 结算逻辑：
    ///   1. 正向奖励：min(baseRewardPoints, dailyLimit - pointsAwardedToday)
    ///      即不超过当日限额的剩余可用额度。
    ///   2. 漏训衰减：如果当日尚未发放过奖励（pointsAwardedToday == 0），
    ///      且距离上次训练超过 1 天，按漏训天数 * decayPerMissedDay 扣减，
    ///      但不超过 maxDecayPoints。
    ///   3. 当日已发放过奖励不再扣衰减（防止同一日多次触发衰减）。
    ///   4. 连续训练天数基于 DateOnly 日期计算。
    ///
    /// ⚠ 不变量：RewardPoints 和 DecayPoints 不同时为负，RewardPoints >= 0 且 DecayPoints &lt;= 0。
    ///
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="completionDate">本次完成训练的日期（DateOnly 是 .NET 6 引入的仅日期类型，不含时间）</param>
    /// <param name="previousFinishedDates">本次之前已完成训练的日期集合</param>
    /// <param name="pointsAwardedToday">当天已按训练完成发放的正向星尘（防重复发放）</param>
    /// <param name="baseRewardPoints">完成一次训练的基础奖励（默认 10）</param>
    /// <param name="dailyLimit">每日训练奖励上限（默认 10）</param>
    /// <param name="decayPerMissedDay">每漏训一天扣减的星尘（默认 2）</param>
    /// <param name="maxDecayPoints">单次恢复训练最多扣减星尘（默认 10）</param>
    /// <returns>星尘奖励/衰减决策</returns>
    public static TrainingRewardDecision DecideTrainingCompletionReward(
        DateOnly completionDate,
        IReadOnlyCollection<DateOnly> previousFinishedDates,
        int pointsAwardedToday,
        int baseRewardPoints,
        int dailyLimit,
        int decayPerMissedDay,
        int maxDecayPoints)
    {
        // 前置条件参数验证（Fail Fast：无效配置直接抛异常，不静默容错）
        if (baseRewardPoints < 0) throw new ArgumentOutOfRangeException(nameof(baseRewardPoints), "基础奖励不能为负数");
        if (dailyLimit < 0) throw new ArgumentOutOfRangeException(nameof(dailyLimit), "每日上限不能为负数");
        if (decayPerMissedDay < 0) throw new ArgumentOutOfRangeException(nameof(decayPerMissedDay), "漏训扣减不能为负数");
        if (maxDecayPoints < 0) throw new ArgumentOutOfRangeException(nameof(maxDecayPoints), "最大扣减不能为负数");
        if (pointsAwardedToday < 0) throw new ArgumentOutOfRangeException(nameof(pointsAwardedToday), "当天已发放奖励不能为负数");

        // Step 1: 整理历史日期（去重、排序、过滤未来日期）
        var dates = NormalizePreviousDates(previousFinishedDates, completionDate);

        // Step 2: 计算可用的当日奖励额度
        var remainingDailyLimit = Math.Max(0, dailyLimit - pointsAwardedToday);
        var rewardPoints = Math.Min(baseRewardPoints, remainingDailyLimit);

        // 如果今日已达上限，直接返回（无奖励、无衰减）
        if (rewardPoints == 0)
            return new TrainingRewardDecision(0, 0, 0, CountCurrentStreak(dates, completionDate), "今日训练星尘已达上限");

        // Step 3: 计算漏训天数和衰减
        // lastFinishedDate 默认为 default(DateOnly)（即 0001-01-01），表示无历史记录
        var lastFinishedDate = dates.LastOrDefault();
        var missedDays = lastFinishedDate == default
            ? 0
            : Math.Max(0, completionDate.DayNumber - lastFinishedDate.DayNumber - 1);
        // 衰减仅在"恢复训练"时触发：missedDays > 0 且当日尚未发放过奖励
        var decayPoints = missedDays == 0 || pointsAwardedToday > 0
            ? 0
            : -Math.Min(maxDecayPoints, missedDays * decayPerMissedDay);

        // Step 4: 计算连续训练天数
        var streakDays = CountCompletionStreak(dates, completionDate);

        // Step 5: 构造摘要文案
        var summary = decayPoints < 0
            ? $"完成训练奖励 {rewardPoints}，连续中断 {missedDays} 天，星尘衰减 {Math.Abs(decayPoints)}。"
            : $"完成训练奖励 {rewardPoints}，连续训练 {streakDays} 天。";

        return new TrainingRewardDecision(rewardPoints, decayPoints, missedDays, streakDays, summary);
    }

    /// <summary>
    /// 计算截至参考日（referenceDate）的当前连续训练天数。
    /// 如果 today 在 finishedDates 中，从 today 往前数；
    /// 否则看 yesterday 是否训练过（保留一天宽限期）。
    /// 若既不是今天也不是昨天，则连续中断，返回 0。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="finishedDates">已完成训练的日期集合（去重后）</param>
    /// <param name="referenceDate">参考日期（通常为今天）</param>
    /// <returns>连续训练天数</returns>
    public static int CountCurrentStreak(IReadOnlyCollection<DateOnly> finishedDates, DateOnly referenceDate)
    {
        // ?? 运算符：如果 finishedDates 为 null，创建空列表
        var dates = finishedDates?.Distinct().OrderBy(u => u).ToList() ?? new List<DateOnly>();
        if (dates.Count == 0) return 0;

        // 确定追溯起点：包含 today 则从 today 开始，否则看 yesterday
        var cursor = dates.Contains(referenceDate)
            ? referenceDate
            : dates.Contains(referenceDate.AddDays(-1))
                ? referenceDate.AddDays(-1)
                : default;
        if (cursor == default) return 0; // 今天和昨天都没训练

        // 从起点向前逐日检查连续性（使用 DateOnly.AddDays(-1)）
        var streak = 0;
        while (dates.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }

    /// <summary>
    /// 计算包含本次完成日期的连续训练天数。
    /// 将 previousFinishedDates 和 completionDate 合并后调用 CountCurrentStreak。
    /// 私有辅助方法。
    /// </summary>
    private static int CountCompletionStreak(IReadOnlyCollection<DateOnly> previousFinishedDates, DateOnly completionDate)
    {
        // Concat 合并集合（延迟执行），Distinct 去重，OrderBy 排序，ToList 物化
        var allDates = previousFinishedDates.Concat(new[] { completionDate }).Distinct().OrderBy(u => u).ToList();
        return CountCurrentStreak(allDates, completionDate);
    }

    /// <summary>
    /// 标准化历史日期：去重、排序、过滤 >= completionDate 的日期。
    /// 使用 null 条件运算符 ?. 安全访问集合对象的成员。
    /// </summary>
    private static List<DateOnly> NormalizePreviousDates(IReadOnlyCollection<DateOnly> previousFinishedDates, DateOnly completionDate)
    {
        return previousFinishedDates?
            .Where(u => u < completionDate) // 过滤掉未来或今天的日期
            .Distinct()                     // 去除重复日期
            .OrderBy(u => u)                // 升序排列
            .ToList() ?? new List<DateOnly>();
    }
}

// ============================================================================
// RCT 分层随机领域函数（Stratified Randomization, Functional Core）
// 分层随机化（Stratified Randomization）是 RCT 中常用的分组方法：
// 先按性别、年龄段等分层变量将被试分组（Block），再在每层内独立随机分配，
// 确保各组的构成在关键变量上均衡。
// 纯函数：不查数据库，不产生副作用，分桶结果由调用方写入。
// ============================================================================

/// <summary>
/// RCT 分层随机分桶领域函数。
///
/// 背景：
/// 在"心忆轻训"的 RCT 设计中，需要将被试分配到训练组 / 主动对照组 / 等待名单组。
/// 简单随机（Simple Randomization）可能导致各组在性别比例、年龄段等变量上不平衡，
/// 分层随机化通过在各层内独立随机分配，保障分层变量的组间均衡。
///
/// 流程：
///   1. 按分层变量（如 gender、ageRange）对被试分桶
///   2. 每个桶内按 Ratio 加权随机分配（如 2:2:1）
///   3. 结果写入数据库
///
/// ✅ 纯函数：分桶结果可复现、可单测。
/// </summary>
public static class XyStratify
{
    /// <summary>
    /// 按分层变量对被试列表分桶。
    /// 泛型方法（Generic Method）：类型参数 T 由调用方指定，适用于不同的被试类型。
    /// 使用 IReadOnlyList 保证输入不被修改。
    /// </summary>
    /// <typeparam name="T">被试实体类型（由调用方指定）</typeparam>
    /// <param name="participants">待分配的被试列表</param>
    /// <param name="stratifyVariables">分层变量字段名列表（如 ["gender", "ageRange"]）</param>
    /// <param name="getStratumValue">从被试对象中提取分层变量值的委托函数（Func&lt;T, string, string&gt;）</param>
    /// <returns>按分层键分组的被试桶字典，key 为 JSON 格式的分层变量快照（如 {"gender":"男","ageRange":"14-16"}）</returns>
    public static Dictionary<string, List<T>> GroupByStrata<T>(
        IReadOnlyList<T> participants,
        IReadOnlyList<string> stratifyVariables,
        Func<T, string, string> getStratumValue)
    {
        // 无分层变量时：全部放入一个桶中，key 为 "{}"
        if (stratifyVariables == null || stratifyVariables.Count == 0)
            return new Dictionary<string, List<T>> { ["{}"] = participants.ToList() };

        // 按被试逐个分桶
        var buckets = new Dictionary<string, List<T>>();
        foreach (var p in participants)
        {
            // 构建分层键：JSON 格式的快照字符串（如 {"gender":"男","ageRange":"14-16"}）
            // 使用字符串插值和 LINQ Select 组合键值对
            var pairs = stratifyVariables.Select(v => $"\"{v}\":\"{getStratumValue(p, v) ?? ""}\"");
            var key = "{" + string.Join(",", pairs) + "}";

            // TryGetValue 检查桶是否存在，不存在则创建
            if (!buckets.TryGetValue(key, out var list))
            {
                list = new List<T>();
                buckets[key] = list;
            }
            list.Add(p);
        }
        return buckets;
    }

    /// <summary>
    /// 区组置换随机（permuted block）：按比例展开的槽位序列即一个区组，每个区组独立用 &lt;paramref name="random"/> 洗牌后依次发放。
    /// 保证每满一个区组各组人数严格符合比例，且不足一个区组的尾部（含单人分层桶）随机落组，
    /// 而非固定偏向槽位序列首位组别。相同种子下结果完全可复现。
    /// </summary>
    /// <param name="count">待分配人数</param>
    /// <param name="blockSlots">一个区组的槽位（按 Ratio 展开的组别序列）</param>
    /// <param name="random">确定性随机源</param>
    /// <returns>长度为 &lt;paramref name="count"/> 的组别分配序列</returns>
    public static List<TGroup> AllocatePermutedBlocks<TGroup>(int count, IReadOnlyList<TGroup> blockSlots, Random random)
    {
        ArgumentNullException.ThrowIfNull(blockSlots);
        ArgumentNullException.ThrowIfNull(random);
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if (count > 0 && blockSlots.Count == 0) throw new ArgumentException("区组槽位不能为空", nameof(blockSlots));

        var result = new List<TGroup>(count);
        var block = new TGroup[blockSlots.Count];
        while (result.Count < count)
        {
            for (var i = 0; i < block.Length; i++) block[i] = blockSlots[i];
            for (var i = block.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (block[i], block[j]) = (block[j], block[i]);
            }
            result.AddRange(block.Take(count - result.Count));
        }
        return result;
    }

    /// <summary>
    /// 按组比例（Ratio）展开生成加权槽列表。
    /// 例如 ratios = [2, 2, 1] => 生成 [0, 0, 1, 1, 2]（组 0 有 2 个槽，组 1 有 2 个，组 2 有 1 个）。
    /// 然后可以对槽列表洗牌（Shuffle），再按顺序依次分配被试。
    /// 这样既能保证每组比例准确，又在顺序上引入随机性。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="ratios">各组的比例值列表（如 [2, 2, 1] 表示三组的分配比例为 2:2:1）</param>
    /// <returns>展开后的组索引列表（每个组的索引重复 ratio 次）</returns>
    public static List<int> WeightedSlots(IReadOnlyList<int> ratios)
    {
        var slots = new List<int>();
        for (var i = 0; i < ratios.Count; i++)
            // Enumerable.Repeat(i, ratios[i]) 创建包含 ratios[i] 个 i 的序列
            slots.AddRange(Enumerable.Repeat(i, ratios[i]));
        return slots;
    }
}

// ============================================================================
// 风险规则策略引擎（Risk Rule Engine, Functional Core）
// 配置表驱动的风险判定规则引擎——风险阈值、规则条件不硬编码在代码中，
// 而是存储在数据库配置表中以 JSON 格式定义，支持动态调整，无需重新发布。
// ============================================================================

/// <summary>
/// 风险规则策略引擎。
///
/// 设计理念：不同量表（RCADS、SCARED、PHQ-9 等）有不同的划界分（Cutoff Scores），
/// 且这些划界分可能随研究阶段、群体特征而调整。
/// 我们不将规则硬编码在代码中，而是以 JSON 格式存储在数据库配置表中，
/// 支持两类格式：
///   旧格式：{"minScore": 30} — 仅指定最小值
///   新格式：[{"field":"TotalScore","op":">=","value":30}] — 支持多条件组合（AND 语义）
///
/// 这样调整风险阈值时只需修改数据库记录，无需重新部署。
/// ✅ 纯函数：解析规则 JSON 并判定是否命中，不依赖数据库。
/// </summary>
public static class XyRiskRuleEngine
{
    /// <summary>
    /// 不可变风险条件值对象。
    /// record 类型（非 sealed，允许派生扩展）。
    /// 包含三个属性：字段名、操作符、阈值。
    /// </summary>
    /// <param name="Field">字段名（"TotalScore" 或题目编码如 "Q1"）</param>
    /// <param name="Op">操作符（">=", ">", "&lt;=", "&lt;", "=="）</param>
    /// <param name="Value">比较阈值</param>
    public record RiskCondition(string Field, string Op, decimal Value);

    /// <summary>
    /// 判定一组条件是否全部命中（AND 语义：任一条件不满足即返回 false）。
    /// 支持字段级（按题目编码）和总分级别（"TotalScore"）的比较。
    /// 使用 switch 表达式将操作符字符串映射为实际比较操作。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="conditions">风险条件列表</param>
    /// <param name="totalScore">量表总分</param>
    /// <param name="questionScores">按题目编码的得分字典（可选，用于按题目条件的规则）</param>
    /// <returns>true 表示命中了规则（所有条件都满足）</returns>
    public static bool IsHit(IReadOnlyList<RiskCondition> conditions, decimal totalScore, IReadOnlyDictionary<string, decimal> questionScores)
    {
        if (conditions == null || conditions.Count == 0) return false;

        // 逐条件检查（短路逻辑：遇到一个 false 就返回 false）
        foreach (var c in conditions)
        {
            // 获取实际值：字段名为 "TotalScore"（不区分大小写）时取总分，否则从 questionScores 字典中取值
            var actual = c.Field == "TotalScore" || c.Field == "totalScore"
                ? totalScore
                : (questionScores != null && questionScores.TryGetValue(c.Field, out var v) ? v : 0m);

            // switch 表达式将字符串操作符映射为布尔比较（_ 表示不支持的操作符，返回 false）
            var ok = c.Op switch
            {
                ">=" => actual >= c.Value,
                ">" => actual > c.Value,
                "<=" => actual <= c.Value,
                "<" => actual < c.Value,
                "==" => actual == c.Value,
                _ => false  // 不支持的操作符视为不命中
            };
            if (!ok) return false;
        }
        return true;
    }

    /// <summary>
    /// 解析规则 JSON 为 RiskCondition 列表。
    /// 支持两种格式的向下兼容（Backward Compatibility）。
    /// 使用 System.Text.Json（.NET Core 3.0+ 引入的高性能 JSON 解析器）而非 Newtonsoft.Json。
    /// ✅ 纯函数：解析失败时返回空列表（调用方可决定是否跳过）。
    /// </summary>
    /// <param name="ruleJson">规则 JSON 字符串（旧格式 {"minScore":N} 或新格式 条件数组）</param>
    /// <returns>解析后的 RiskCondition 列表，解析失败返回空列表</returns>
    public static List<RiskCondition> ParseRuleJson(string ruleJson)
    {
        if (string.IsNullOrWhiteSpace(ruleJson)) return new();

        try
        {
            // using 声明：C# 8.0 的 using 语法，变量离开作用域时自动释放资源（Dispose）
            using var doc = JsonDocument.Parse(ruleJson);
            var root = doc.RootElement;

            // 新格式：条件数组（[{"field":"...","op":"...","value":N}, ...]）
            if (root.ValueKind == JsonValueKind.Array)
            {
                return root.EnumerateArray().Select(e => new RiskCondition(
                    e.GetProperty("field").GetString() ?? "TotalScore",
                    e.GetProperty("op").GetString() ?? ">=",
                    e.GetProperty("value").GetDecimal()
                )).ToList();
            }

            // 旧格式兼容：{"minScore": N} → 转为单条件
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("minScore", out var ms))
                return new() { new("TotalScore", ">=", ms.GetDecimal()) };
        }
        catch
        {
            // 解析失败时静默处理（Swallow Exception），返回空列表
            // 调用方根据空列表结果决定是否跳过该规则
        }
        return new();
    }
}
