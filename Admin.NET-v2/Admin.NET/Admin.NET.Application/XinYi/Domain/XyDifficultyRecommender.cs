namespace Admin.NET.Application;

/// <summary>
/// 训练难度推荐编排器（Functional Core，BLUE.MD 27A-G3 / V1.1）。
/// 设计意图：组合调用各底层自适应算法（N-back、Stroop、空间导航、数字倒背）和情绪安全阀，
/// 统一为 session/start 端点产出前端可直接消费的难度推荐。
///
/// ⚠ 编排器模式（Orchestrator Pattern）：本类不实现具体阶梯逻辑，而是组合各 XyXxxAdaptive 和
/// XyEmotionSafetyValve 的纯函数，属于"函数组合"（Function Composition）的典型应用。
///
/// ✅ 纯函数：不查库，输入历史表现/压力/风险，输出推荐与理由。
/// </summary>
public static class XyDifficultyRecommender
{
    /// <summary>
    /// 难度推荐结果（不可变值对象）。
    /// sealed record：C# 9.0 记录类型，值相等性、不可变、自动生成 ToString/Equals/GetHashCode。
    /// 由 session/start 端点序列化为 JSON 下发给前端训练引擎消费。
    /// </summary>
    public sealed record Recommendation(
        int Level,              // 推荐难度等级（N-back n 值 / 路径长度 / 数字长度等）
        string LevelLabel,      // 可读标签（如 "2-back" / "path-5" / "neutral"）
        bool CareDegraded,      // 是否触发了关怀降级
        bool UseNeutralStroop,  // 是否使用中性词 Stroop 版本
        bool InsertBreak,       // 是否建议插入呼吸休息
        string Reason,          // 理由说明（用于前端展示）
        string Source = "backend-adaptive-v1");  // 来源标识（便于多版本兼容和调试）

    /// <summary>
    /// N-back 任务难度推荐：基础自适应阶梯 + 情绪安全阀关怀降级。
    /// 组合流程：先调用 XyNBackAdaptive.AdjustDifficulty 获得基础难度，
    /// 再调用 XyEmotionSafetyValve 判定是否需要关怀降级。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="currentN">当前 N-back 难度等级</param>
    /// <param name="recentAccuracyRates">最近若干轮的正确率列表</param>
    /// <param name="todayStress">今日压力评分（0~10）</param>
    /// <param name="recent7DayStresses">近 7 日压力评分列表</param>
    /// <param name="consecutiveFailures">连续失败次数</param>
    /// <param name="riskLevel">当前风险等级</param>
    /// <returns>N-back 任务难度推荐</returns>
    public static Recommendation ForNBack(
        int currentN,
        IReadOnlyList<double> recentAccuracyRates,
        double todayStress,
        IReadOnlyList<double> recent7DayStresses,
        int consecutiveFailures,
        XyRiskLevelEnum riskLevel)
    {
        // Step 1: 基础自适应阶梯
        var baseN = XyNBackAdaptive.AdjustDifficulty(currentN, recentAccuracyRates);
        // Step 2: 情绪安全阀判定
        var valve = XyEmotionSafetyValve.ShouldTriggerCareDegradation(todayStress, recent7DayStresses);
        // Step 3: 高风险时强制触发关怀降级（并联逻辑：两个条件任一个满足即触发）
        if (riskLevel >= XyRiskLevelEnum.Orange) valve = true;
        // Step 4: 应用降级
        var finalN = XyEmotionSafetyValve.ApplyCareDegradation(baseN, valve);
        // Step 5: 构建理由（含调试信息的用户友好说明）
        var reason = valve
            ? $"基础难度 {XyNBackAdaptive.FormatLevel(baseN)}，因近期压力偏高关怀降级至 {XyNBackAdaptive.FormatLevel(finalN)}"
            : $"按最近表现推荐 {XyNBackAdaptive.FormatLevel(finalN)}";
        return new Recommendation(
            finalN,
            XyNBackAdaptive.FormatLevel(finalN),
            valve,
            false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures),
            reason);
    }

    /// <summary>
    /// 情绪 Stroop 任务难度推荐。
    /// Stroop 任务本身无 N-back 式的阶梯难度（Level 恒为 1），
    /// 推荐主要决定两件事：(1) 使用中性词版本还是情绪词版本 (2) 是否插入呼吸休息。
    /// 心理学依据：情绪 Stroop 任务中，高焦虑者对情绪词（如"焦虑""紧张"）的反应时显著长于
    /// 中性词（如"桌子""书本"），使用中性词可降低情绪干扰，保护被试体验。
    /// ✅ 纯函数。
    /// </summary>
    public static Recommendation ForStroop(
        double todayStress,
        IReadOnlyList<double> recent7DayStresses,
        int consecutiveFailures,
        XyRiskLevelEnum riskLevel)
    {
        var valve = XyEmotionSafetyValve.ShouldTriggerCareDegradation(todayStress, recent7DayStresses);
        var neutral = XyEmotionSafetyValve.ShouldUseNeutralStroop(riskLevel, valve);
        return new Recommendation(
            1,  // Stroop 固定为 1 级
            neutral ? "neutral" : "standard",
            valve,
            neutral,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures),
            neutral ? "为降低情绪负荷，本次使用中性词版本" : "使用标准情绪词版本");
    }

    /// <summary>
    /// 空间导航（Spatial Span）任务难度推荐：路径长度阶梯。
    /// 直接委托 XySpatialSpanAdaptive.AdjustPathLength 计算路径长度。
    /// ✅ 纯函数。
    /// </summary>
    public static Recommendation ForSpatialSpan(
        int currentLength,
        IReadOnlyList<bool> recentResults,
        int consecutiveFailures)
    {
        var len = XySpatialSpanAdaptive.AdjustPathLength(currentLength, recentResults);
        return new Recommendation(
            len,
            $"path-{len}",
            false,
            false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures),
            $"路径长度推荐 {len}");
    }

    /// <summary>
    /// 数字倒背（Digit Backward）任务难度推荐：数字序列长度阶梯。
    /// 直接委托 XyDigitBackwardAdaptive.AdjustLength 计算数字序列长度。
    /// ✅ 纯函数。
    /// </summary>
    public static Recommendation ForDigitBackward(
        int currentLength,
        bool lastCorrect,
        int consecutiveCorrect,
        int consecutiveFailures)
    {
        var len = XyDigitBackwardAdaptive.AdjustLength(currentLength, lastCorrect, consecutiveCorrect);
        return new Recommendation(
            len,
            $"digits-{len}",
            false,
            false,
            XyEmotionSafetyValve.ShouldInsertBreak(consecutiveFailures),
            $"数字序列长度推荐 {len}");
    }

    /// <summary>
    /// 无自适应难度任务（情绪日志/主动对照阅读/ABM点探测等）的兜底推荐。
    /// 这些任务不涉及阶梯式难度调节，直接返回基础值。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="level">固定等级（默认 0），调用方可按需传入</param>
    /// <returns>无自适应难度的推荐结果</returns>
    public static Recommendation None(int level = 0)
        => new(level, "n/a", false, false, false, "该任务类型无自适应难度");
}
