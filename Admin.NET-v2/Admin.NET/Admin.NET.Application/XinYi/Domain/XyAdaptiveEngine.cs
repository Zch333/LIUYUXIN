namespace Admin.NET.Application;

// ============================================================================
// 函数式核心层（Functional Core）
// 自适应难度引擎：N-back 难度阶梯、情绪安全阀、Stroop 风险降级。
// 所有方法均为纯函数（Pure Function），无副作用（Side Effect），可单元测试。
// 依据：BLUE.MD 第 10.1 节自适应规则 + profession.md 第 4.2 节情绪安全阀。
// 心理学依据："错误监测学习"理论——自适应难度可维持最佳挑战水平（Optimal Challenge），
// 避免过难导致挫败放弃或过易导致无聊，使训练始终处于"最近发展区"（Zone of Proximal Development）。
// ============================================================================

/// <summary>
/// N-back 自适应难度阶梯算法。
/// 心理学原理（Baddeley 工作记忆模型）：N-back 任务要求被试持续刷新工作记忆中的 N 个项目，
/// 是测量中央执行系统（Central Executive）更新功能（Updating Function）的经典范式。
/// 难度规则：连续 5 次正确率 >= 80% 则 n+1 升阶，连续 3 次正确率 &lt;= 50% 则 n-1 降阶。
/// ✅ 纯函数：所有输入参数决定输出结果，不依赖任何外部状态，可单元测试、可审计。
/// </summary>
public static class XyNBackAdaptive
{
    /// <summary>
    /// 最低 N-back 难度等级，固定为 1-back。
    /// 1-back 是最低认知负荷水平——被试只需记住前 1 个刺激，对青少年初学者友好。
    /// </summary>
    public const int MinN = 1;

    /// <summary>
    /// MVP 阶段最高难度（3-back）。
    /// 蓝图约定：MVP 可先做到 3-back，后续版本按需扩展到 4-back 或更高。
    /// 3-back 需要在工作记忆中同时维护 3 个刺激的位置，对中央执行系统有较高要求。
    /// </summary>
    public const int MaxN = 3;

    /// <summary>
    /// 升级阈值：连续正确率达标次数。
    /// 连续 5 轮达到 >=80% 正确率，说明被试在当前难度已充分适应，可以升阶挑战。
    /// </summary>
    public const int UpStreakThreshold = 5;

    /// <summary>
    /// 升级阈值：正确率下限（80%）。
    /// 设置 80% 而非 100%，是因为工作记忆任务存在基线错误率，留有容错空间可避免过度频繁升降。
    /// </summary>
    public const double UpAccuracyThreshold = 0.80;

    /// <summary>
    /// 降级阈值：连续正确率不达标次数。
    /// 连续 3 轮正确率 &lt;= 50%（即接近随机水平），说明当前难度超出被试能力范围，需降阶。
    /// ⚠ 降低阈值比升级阈值更小（3 vs 5），体现"降级更敏感、保护被试体验"的设计原则。
    /// </summary>
    public const int DownStreakThreshold = 3;

    /// <summary>
    /// 降级阈值：正确率上限（50%）。
    /// 50% 对应 2-back 的二选一随机猜测正确率，若低于此则说明被试处于纯猜测状态。
    /// </summary>
    public const double DownAccuracyThreshold = 0.50;

    /// <summary>
    /// 根据最近 Trial 的正确率序列，计算下一轮应使用的 N-back 难度等级。
    /// ⚠ 纯函数：相同的 currentN 和 recentAccuracyRates 输入必然返回相同的输出，
    /// 不依赖数据库、缓存、随机数等外部状态，适合单元测试和审计复现。
    /// </summary>
    /// <param name="currentN">当前 N-back 难度等级（如 2 表示 2-back）</param>
    /// <param name="recentAccuracyRates">最近若干轮的正确率列表（0~1），按时间正序排列</param>
    /// <returns>调整后的 N-back 难度等级</returns>
    public static int AdjustDifficulty(int currentN, IReadOnlyList<double> recentAccuracyRates)
    {
        // 输入检查：无历史数据时维持当前难度
        if (recentAccuracyRates.Count == 0) return currentN;

        // 检查升级条件：从尾部向前统计连续 UpStreakThreshold 轮正确率 >= 80%
        var upStreak = CountTrailingStreak(recentAccuracyRates, r => r >= UpAccuracyThreshold);
        if (upStreak >= UpStreakThreshold && currentN < MaxN)
            return currentN + 1;

        // 检查降级条件：从尾部向前统计连续 DownStreakThreshold 轮正确率 <= 50%
        var downStreak = CountTrailingStreak(recentAccuracyRates, r => r <= DownAccuracyThreshold);
        if (downStreak >= DownStreakThreshold && currentN > MinN)
            return currentN - 1;

        // 既未达到升级也未达到降级条件，保持当前难度
        return currentN;
    }

    /// <summary>
    /// 从列表末端开始逆向统计连续满足条件的元素数量。
    /// 使用"从后往前"遍历而非"从前往后"，是因为最近的表现最能反映当前能力水平。
    /// 这是一个私有的纯辅助函数，属于函数式编程中的"辅助组合子"（Helper Combinator）。
    /// </summary>
    /// <param name="values">待检查的数值列表</param>
    /// <param name="predicate">判定条件的委托函数（C# 中的 Func&lt;T, bool&gt; 类型，即"输入 T 返回 bool"的函数）</param>
    /// <returns>从尾部开始连续满足条件的元素计数</returns>
    private static int CountTrailingStreak(IReadOnlyList<double> values, Func<double, bool> predicate)
    {
        var count = 0;
        // 从末尾向前遍历：values[^1] 是 C# 8.0 的末尾索引语法（index from end），等价于 values[values.Count - 1]
        for (var i = values.Count - 1; i >= 0; i--)
        {
            if (predicate(values[i]))
                count++;
            else
                break; // 一旦遇到不满足条件的元素立即中断，保证"连续"语义
        }
        return count;
    }

    /// <summary>
    /// 将 N-back 难度等级转换为可读标签。
    /// 使用 C# 的表达式体方法（Expression-bodied Method）语法：
    /// `=>` 是箭头表达式，单个表达式的方法可直接用此语法，省略花括号和 return 关键字。
    /// </summary>
    /// <param name="n">N-back 等级</param>
    /// <returns>如 "2-back"</returns>
    public static string FormatLevel(int n) => $"{n}-back";
}

/// <summary>
/// 情绪安全阀（Emotion Safety Valve）领域函数。
/// 这是本项目的核心心理保护机制之一。
/// 心理学原理：亚临床焦虑青少年的情绪系统比健康同龄人更脆弱，高负荷训练可能诱发情绪恶化。
/// 规则：当日情绪日志压力值显著高于个人近 7 日基线 1 个标准差时，
/// 自动触发"关怀降级"（降低难度或减少情绪性刺激比例），在保证训练参与度的同时降低情绪负荷。
/// 依据 profession.md 第 4.2 节。
/// ✅ 纯函数：无副作用，输入相同则输出相同。
/// </summary>
public static class XyEmotionSafetyValve
{
    /// <summary>
    /// 判断当日压力值是否显著高于近 7 日基线（超过 1 个标准差）。
    /// 统计方法：计算近 7 日压力值的均值和标准差，当日值 > 均值 + 1 标准差即判为显著。
    /// 这是一个简化的单样本 z 检验的变体，适用于个体内的基线比较。
    /// ✅ 纯函数：不查库、不写日志、不调用外部服务。
    /// </summary>
    /// <param name="todayStress">今日压力评分（0~10，越高压力越大）</param>
    /// <param name="recent7DayStresses">近 7 日压力评分列表（元素数量不足 3 时不触发降级）</param>
    /// <returns>true 表示压力显著偏高，需要触发降级保护</returns>
    public static bool ShouldTriggerCareDegradation(double todayStress, IReadOnlyList<double> recent7DayStresses)
    {
        // 需要至少 3 个历史数据点才能计算有意义的均值和标准差
        if (recent7DayStresses.Count < 3) return false;

        // 计算样本均值和总体方差（除以 N 而非 N-1，因为此处关注的是整个历史序列的离散程度）
        // C# 的 Enumerable.Average() 是 LINQ 扩展方法，对 double 类型序列计算算术平均
        var mean = recent7DayStresses.Average();
        var variance = recent7DayStresses.Select(s => Math.Pow(s - mean, 2)).Average();
        var stdDev = Math.Sqrt(variance);

        // 防误判：当标准差接近 0（即用户每天填相同分数）时，退化为固定偏移检查
        // 否则方差过小会导致 stdDev 接近 0，微小波动也被判为显著
        if (stdDev < 0.01) return todayStress > mean + 1.0;

        // 完整统计检验：todayStress > 均值 + 1 标准差
        return todayStress > mean + stdDev;
    }

    /// <summary>
    /// 根据情绪安全阀状态，计算调整后的 N-back 难度等级。
    /// 触发关怀降级时，难度降低 1 阶（保证不低于最小难度 1-back）。
    /// 这是"降级不归零"策略：降低认知负荷但不完全取消训练，既保护情绪又维持训练连续性。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="baseN">基础难度等级（经过自适应阶梯调整后的值）</param>
    /// <param name="triggered">是否触发了情绪安全阀</param>
    /// <returns>调整后的难度等级，不低于 XyNBackAdaptive.MinN</returns>
    public static int ApplyCareDegradation(int baseN, bool triggered)
    {
        // 未触发安全阀则直接返回原难度
        if (!triggered) return baseN;
        // 降 1 阶，但不低于下限
        var adjusted = baseN - 1;
        // Math.Max 确保降级后不低于最低难度 1-back，防止出现 0-back 或负数
        return Math.Max(adjusted, XyNBackAdaptive.MinN);
    }

    /// <summary>
    /// 根据情绪安全阀状态和风险等级，判断 Stroop 任务是否应降级为中性词版本。
    /// 心理学原理：情绪 Stroop 任务使用正性和负性情绪词刺激，对高焦虑者可能产生
    /// "情绪干扰效应"（Emotional Interference Effect），即情绪性刺激占用注意资源。
    /// 高风险用户或情绪安全阀触发时，自动切换到中性词版本以降低情绪唤醒水平。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="riskLevel">当前风险等级（基于 XyRiskLevelEnum 枚举，Orange 及以上触发强制降级）</param>
    /// <param name="emotionValveTriggered">情绪安全阀是否触发</param>
    /// <returns>true 表示应使用中性词版本，false 表示可使用标准情绪词版本</returns>
    public static bool ShouldUseNeutralStroop(XyRiskLevelEnum riskLevel, bool emotionValveTriggered)
    {
        // 风险等级 >= Orange（橙色）时强制使用中性版，无需考虑安全阀状态
        if (riskLevel >= XyRiskLevelEnum.Orange) return true;
        // 非高风险用户但情绪安全阀触发时也切换中性版
        return emotionValveTriggered;
    }

    /// <summary>
    /// 根据连续挫败次数（即作答错误次数），判断是否应在训练中插入呼吸休息。
    /// 心理学依据：连续失败会导致挫败感累积和认知资源耗竭（Ego Depletion），
    /// 短暂的正念呼吸可以帮助恢复注意力和情绪平衡。
    /// 默认阈值 5 次：一般训练一个 Block 约 10~20 Trial，5 次连续错误已过半，需要干预。
    /// 依据蓝图第 10.1 节。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="consecutiveFailures">连续错误的次数</param>
    /// <param name="threshold">触发呼吸休息的阈值，默认 5 次（C# 可选参数语法）</param>
    /// <returns>true 表示应插入呼吸休息</returns>
    public static bool ShouldInsertBreak(int consecutiveFailures, int threshold = 5)
    {
        return consecutiveFailures >= threshold;
    }

    /// <summary>
    /// 训练负荷动态安全阀建议（申报书 3.4.2）。
    /// 触发条件（满足任一即可）：
    /// 1) 最近连续 3 次训练正确率均低于 50%；
    /// 2) 连续 2 周 SAI-C 量表得分持续上升且累计增幅超过 5 分。
    /// ✅ 纯函数，文案严格遵循非诊断化红线。
    /// </summary>
    public sealed record RestDayRecommendation(bool ShouldRest, string Reason, string Message);

    public static RestDayRecommendation EvaluateRestDayRecommendation(
        IReadOnlyList<double> recentSessionAccuracies,
        IReadOnlyList<decimal> recentWeeklySaicScores)
    {
        var lowAccuracyStreak = recentSessionAccuracies.Count >= 3
            && recentSessionAccuracies[^1] < 0.50
            && recentSessionAccuracies[^2] < 0.50
            && recentSessionAccuracies[^3] < 0.50;

        var saicRisingTwoWeeks = recentWeeklySaicScores.Count >= 3
            && recentWeeklySaicScores[^1] > recentWeeklySaicScores[^2]
            && recentWeeklySaicScores[^2] > recentWeeklySaicScores[^3]
            && (recentWeeklySaicScores[^1] - recentWeeklySaicScores[^3]) > 5m;

        if (lowAccuracyStreak || saicRisingTwoWeeks)
        {
            var reason = lowAccuracyStreak && saicRisingTwoWeeks
                ? "连续3次训练正确率偏低且近2周量表波动上升"
                : lowAccuracyStreak
                    ? "连续3次训练正确率低于50%"
                    : "近2周量表得分持续上升超过5分";
            return new RestDayRecommendation(
                true,
                reason,
                "你的星球需要充能，建议休息1天，可先尝试5秒正念呼吸放松后再继续。");
        }

        return new RestDayRecommendation(false, "负荷处于适宜区间", "当前训练节奏平稳，继续按自己的步伐练习即可。");
    }
}

/// <summary>
/// 空间导航（Spatial Span）自适应难度领域函数。
/// 心理学原理：空间广度任务测量视空间画板（Visuospatial Sketchpad）的工作记忆容量。
/// 被试需要记住已点亮方块的路径顺序并复现，路径越长对视空间工作记忆容量要求越高。
/// 难度适应规则：连续 3 次正确则路径 +1，连续 2 次错误则路径 -1。
/// 依据蓝图第 10.3 节。
/// ✅ 纯函数：无副作用，输入相同则输出相同。
/// </summary>
public static class XySpatialSpanAdaptive
{
    /// <summary>
    /// 最短路径长度（3 个节点）。
    /// 3 节点路径是最基础的视空间记忆负荷，相当于记住简单的 L 形路径。
    /// </summary>
    public const int MinPathLength = 3;

    /// <summary>
    /// 最长路径长度（8 个节点）。
    /// 8 节点接近正常成年人视空间广度的上限（Corsi 块测验常模大约 5~9）。
    /// </summary>
    public const int MaxPathLength = 8;

    /// <summary>
    /// 升级所需连续正确次数（3 次）。
    /// 3 次连续正确说明被试在当前路径长度已稳定掌握。
    /// </summary>
    public const int UpStreak = 3;

    /// <summary>
    /// 降级所需连续错误次数（2 次）。
    /// 与 N-back 策略一致：降级门槛低于升级门槛，优先保护被试体验。
    /// </summary>
    public const int DownStreak = 2;

    /// <summary>
    /// 根据连续正确/错误记录，调整空间导航路径长度。
    /// ⚠ 使用 IReadOnlyList&lt;bool&gt; 作为参数：一是保证输入不被修改（不可变性），
    /// 二是该接口广泛兼容 List&lt;bool&gt;、数组、只读集合等类型。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="currentLength">当前路径长度</param>
    /// <param name="recentResults">最近 Trial 正确性列表（true=正确），按时间正序排列</param>
    /// <returns>调整后的路径长度</returns>
    public static int AdjustPathLength(int currentLength, IReadOnlyList<bool> recentResults)
    {
        // 无历史数据时维持当前长度
        if (recentResults.Count == 0) return currentLength;

        // 从尾部开始统计连续正确次数
        var correctStreak = 0;
        for (var i = recentResults.Count - 1; i >= 0; i--)
        {
            if (recentResults[i]) correctStreak++;
            else break;
        }

        // 连续正确达标且未达上限时升级
        if (correctStreak >= UpStreak && currentLength < MaxPathLength)
            return currentLength + 1;

        // 从尾部开始统计连续错误次数
        var errorStreak = 0;
        for (var i = recentResults.Count - 1; i >= 0; i--)
        {
            if (!recentResults[i]) errorStreak++;
            else break;
        }

        // 连续错误达标且未达下限时降级
        if (errorStreak >= DownStreak && currentLength > MinPathLength)
            return currentLength - 1;

        // 不满足调整条件时维持当前长度
        return currentLength;
    }
}

/// <summary>
/// 数字倒背（Digit Backward）自适应难度领域函数。
/// 心理学原理：数字倒背是经典的 WAIS（韦氏智力测验）工作记忆分测验，
/// 要求被试听到一串数字后逆向复述，测量中央执行系统的操纵能力（Manipulation）和注意控制。
/// 难度随数字序列长度递增：2 位（极简）到 7 位（接近一般人倒背容量上限）。
/// 适应规则：连续 2 次正确则 +1，单次错误则 -1。
/// 依据蓝图第 10.4 节。
/// ✅ 纯函数。
/// </summary>
public static class XyDigitBackwardAdaptive
{
    /// <summary>
    /// 最短数字序列长度（2 位）。
    /// 2 位数倒背几乎无难度，用于确保所有被试都能成功起步，建立初始成就感。
    /// </summary>
    public const int MinLength = 2;

    /// <summary>
    /// 最长数字序列长度（MVP 阶段定为 7 位）。
    /// 正常成年人顺背数字广度约为 7±2（Miller 定律），倒背通常比顺背少 1~2 位。
    /// 7 位对青少年群体已有足够挑战性，MVP 阶段不再扩展。
    /// </summary>
    public const int MaxLength = 7;

    /// <summary>
    /// 根据最近一次回答是否正确以及连续正确次数，调整数字序列长度。
    /// 升级条件更宽松（连续 2 次正确即升 1 位），降级则较保守（单次错误即降 1 位）。
    /// 这与 N-back/Spatial 的策略略有不同，因为数字倒背（听觉呈现）对注意力波动更敏感。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="currentLength">当前数字序列长度</param>
    /// <param name="lastCorrect">最近一次 Trial 是否正确</param>
    /// <param name="consecutiveCorrect">截至目前连续正确的次数（由调用方传入，因为本函数不维护状态）</param>
    /// <returns>调整后的数字序列长度</returns>
    public static int AdjustLength(int currentLength, bool lastCorrect, int consecutiveCorrect)
    {
        // 升级条件：最近回答正确 且 连续正确 >= 2 次 且 未达上限
        if (lastCorrect && consecutiveCorrect >= 2 && currentLength < MaxLength)
            return currentLength + 1;

        // 降级条件：最近回答错误 且 未达下限
        if (!lastCorrect && currentLength > MinLength)
            return currentLength - 1;

        // 不满足调整条件时维持当前长度
        return currentLength;
    }
}
