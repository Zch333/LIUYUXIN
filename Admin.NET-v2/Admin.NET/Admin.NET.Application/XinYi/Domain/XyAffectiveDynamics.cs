using System;
using System.Collections.Generic;
using System.Linq;

namespace Admin.NET.Application;

// ============================================================================
// 函数式核心层（Functional Core）
// 情绪时序动力学（EMA/JITAI，计算精神病学）。BLUE.MD 10B.6 补丁 F。
// 所有方法均为纯函数（Pure Function），无副作用，可单元测试。
// 副作用（查历史情绪日志、写预警）由 RiskManagement AppService 负责。
// ============================================================================

/// <summary>
/// 情绪时序动力学（EMA/JITAI，计算精神病学）的函数式核心。
/// 心理学原理：情绪动力学源于临床心理学中的"情绪惯性"（Emotional Inertia）和"情绪不稳定性"（Emotional Instability）概念。
/// EMA（Ecological Momentary Assessment，生态瞬时评估）通过每日采集情绪日志获得个体内时间序列，
/// JITAI（Just-In-Time Adaptive Intervention，即时自适应干预）据此动态调整训练方案。
///
/// 输入个体情绪日志压力时间序列（按时间正序，末位为当日），输出四个关键指标：
///  - 情绪惯性 ρ（Emotional Inertia）：一阶自相关（AR(1)：Y_t = μ + ρ·Y_{t-1} + ε_t），
///    ρ 趋近 1 表示负性情绪拖尾（Prolonged Negative Affect），即情绪从一次压力事件中恢复缓慢；
///  - 情绪变异性（Emotional Variability）：样本标准差（rolling SD），反映情绪波动的总体幅度；
///  - 情绪不稳定性（Emotional Instability）：RMSSD（相邻差方均根），反映情绪波动的频率和幅度综合指标；
///  - 个体内基线偏移（Within-Person Baseline Offset）：当日相对个体历史均值的 z 分，
///    反映当日压力是否显著高于"该个体的常态"。
///
/// 应用场景：当情绪惯性高且当日基线偏移大时，说明被试可能处于"负性情绪螺旋"（Negative Affect Spiral），
/// 应主动降低训练强度、增加关怀。这是从"单一阈值判定"向"个体内时序分析"的升级。
///
/// ✅ 纯函数：无副作用、确定性、可单测；不查库、不诊断、不生成面向用户结论。
/// </summary>
public static class XyAffectiveDynamics
{
    /// <summary>
    /// 产出动态指标所需的最少样本数（5 天）。
    /// 不足 5 天时无法计算有统计意义的 AR(1) 自相关，回退到静态规则（XyRiskAssessment 的阈值判定）。
    /// </summary>
    public const int MinSampleCount = 5;

    /// <summary>
    /// 高情绪惯性阈值（ρ ≥ 0.6 视为负性情绪拖尾）。
    /// 心理学参考：一般人群中情绪惯性 ρ 在 0.3~0.5 范围，≥0.6 提示情绪恢复能力减弱。
    /// 这是临床心理学文献（Kuppens et al., 2010）中常用的划分线。
    /// </summary>
    public const double HighInertiaThreshold = 0.6;

    /// <summary>
    /// 个体内基线显著偏移阈值（z 分 >= 1.5）。
    /// 在个体内时间序列中，z = 1.5 相当于当日压力超过历史均值约 1.5 个标准差，提示显著异常。
    /// 相对于以群体常模为参照，个体内基线更能捕捉到微妙的情绪变化。
    /// </summary>
    public const double BaselineShiftZThreshold = 1.5;

    /// <summary>
    /// 情绪动力学分析结果（不可变值对象）。
    /// sealed record 是 C# 9.0 引入的记录类型，具有值相等性（Value Equality）和不可变性（Immutability）。
    /// - sealed 防止继承，保证类型封闭性
    /// - record 自带 ToString()、Equals()、GetHashCode() 实现
    /// - 主构造函数（Primary Constructor）语法：参数直接在类型名后声明，编译器自动生成同名属性
    /// </summary>
    public sealed record Dynamics(
        double Inertia,          // 一阶自相关 ρ ∈ [-1,1]，越接近 1 表示情绪惯性越大
        double Variability,      // 样本标准差（Sample SD），反映情绪波动幅度
        double Instability,      // RMSSD（Root Mean Square of Successive Differences，相邻差方均根）
        double BaselineOffsetZ,  // 当日相对个体历史均值的 z 分（standardized within-person offset）
        int SampleCount,         // 参与计算的样本量
        bool HasEnoughData);     // 是否达到最小样本量要求

    /// <summary>
    /// 样本不足时的空结果静态实例。
    /// 使用 `static readonly` 确保只创建一次，避免重复分配。
    /// 调用方通过 `HasEnoughData == false` 即可判是否数据充分。
    /// </summary>
    public static readonly Dynamics Insufficient = new(0, 0, 0, 0, 0, false);

    /// <summary>
    /// 计算情绪时序动力学指标。
    /// 计算流程：
    ///   1. 检查样本量是否足够
    ///   2. 计算均值和方差
    ///   3. 计算一阶自相关（AR(1) 情绪惯性 ρ）
    ///   4. 计算 RMSSD（情绪不稳定性）
    ///   5. 计算个体内基线偏移 z 分
    /// stressSeries 按时间正序，末位为当日。
    /// ✅ 纯函数：输入相同则输出相同。
    /// </summary>
    /// <param name="stressSeries">情绪日志压力评分时间序列（0~10，按时间正序排列，末位为当日）</param>
    /// <returns>动力学分析结果；样本不足时返回 <see cref="Insufficient"/></returns>
    public static Dynamics Analyze(IReadOnlyList<double> stressSeries)
    {
        // null 检查使用 C# 9.0 的模式匹配 `is null`，比 `== null` 更安全（不可重载运算符）
        if (stressSeries is null || stressSeries.Count < MinSampleCount)
            return Insufficient;

        var n = stressSeries.Count;
        var mean = stressSeries.Average();
        // 计算总体方差（除以 n 而非 n-1），因为我们将整个历史视为总体而非样本
        var variance = stressSeries.Sum(x => (x - mean) * (x - mean)) / n;
        var sd = Math.Sqrt(variance);

        // === 一阶自相关 ρ（AR(1) 情绪惯性）===
        // 公式：ρ = Cov(Y_t, Y_{t-1}) / Var(Y)
        // 当方差为 0（所有值相同）时惯性无定义，记 0
        var inertia = 0.0;
        if (variance > 1e-9) // 1e-9 作为浮点数零的判定阈值
        {
            var cov = 0.0;
            for (var i = 1; i < n; i++)
                cov += (stressSeries[i] - mean) * (stressSeries[i - 1] - mean);
            cov /= n; // 与总体方差使用同除 n 的口径，保证 ρ 落在 [-1,1] 范围
            inertia = cov / variance;
        }

        // === RMSSD：相邻差方均根（情绪不稳定性）===
        // 公式：RMSSD = sqrt(mean((Y_t - Y_{t-1})^2))
        // 这是 EMA 研究中衡量情绪不稳定的标准指标（Jahng et al., 2008）
        var sumSqDiff = 0.0;
        for (var i = 1; i < n; i++)
        {
            var d = stressSeries[i] - stressSeries[i - 1];
            sumSqDiff += d * d;
        }
        var instability = n > 1 ? Math.Sqrt(sumSqDiff / (n - 1)) : 0;

        // === 个体内基线偏移 z 分 ===
        // 使用 stressSeries[^1]（C# 8.0 末尾索引语法）获取最后一个元素（当日值）
        // 历史数据 = 除当日外的所有数据
        var today = stressSeries[^1];
        var history = stressSeries.Take(n - 1).ToList();
        var histMean = history.Average();
        var histSd = Math.Sqrt(history.Sum(x => (x - histMean) * (x - histMean)) / history.Count);
        // 防止历史标准差为 0（即历史值全部相同）时除零异常
        var z = histSd > 1e-9
            ? (today - histMean) / histSd
            : (today > histMean ? BaselineShiftZThreshold : 0);

        // 创建 Dynamics 值对象，所有指标保留 4 位小数以保证一致性
        return new Dynamics(
            Math.Round(inertia, 4), Math.Round(sd, 4), Math.Round(instability, 4),
            Math.Round(z, 4), n, true);
    }

    /// <summary>
    /// 依据动力学指标产出"动态并联预警等级"。
    /// 设计模式：与静态 XyRiskAssessment 并联（Parallel），调用方在两个结果中取更高等级。
    /// 组合规则：
    ///   - 高惯性 + 基线偏移 → 橙色预警（最严重）
    ///   - 仅基线偏移 或 高惯性 + 训练中断 → 黄色预警
    ///   - 其他情况 → 绿色（正常）
    ///
    /// 非诊断化红线：仅产出内部分层等级与理由字符串（risk formulation），
    /// 强调"看组合指标而非单一分数"，不生成任何面向学生的诊断性结论。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="d">动力学分析结果（由 <see cref="Analyze"/> 产出）</param>
    /// <param name="trainingInterrupted">近期训练是否中断（漏训），漏训本身可能加重情绪负担</param>
    /// <returns>元组：(风险等级, 解释理由)，C# 7.0 的元组语法（Tuple Literals）</returns>
    public static (XyRiskLevelEnum Level, string Reason) DeriveAlert(Dynamics d, bool trainingInterrupted)
    {
        // 样本不足时返回绿色，理由告知调用方回退到静态规则
        if (!d.HasEnoughData)
            return (XyRiskLevelEnum.Green, "情绪日志样本不足，回退静态规则");

        // 使用模式匹配简化布尔逻辑判断
        var highInertia = d.Inertia >= HighInertiaThreshold;
        var baselineShift = d.BaselineOffsetZ >= BaselineShiftZThreshold;

        // 组合条件："双高"是最严重的情形——情绪惯性大且当日异常高
        if (highInertia && baselineShift)
            return (XyRiskLevelEnum.Orange, $"情绪惯性偏高(ρ={d.Inertia})且当日显著高于个体基线(z={d.BaselineOffsetZ})");
        // 单个条件或高惯性+训练中断（中断可能加重情绪螺旋）
        if (baselineShift || (highInertia && trainingInterrupted))
            return (XyRiskLevelEnum.Yellow, highInertia
                ? $"情绪惯性偏高(ρ={d.Inertia})且训练中断"
                : $"当日显著高于个体基线(z={d.BaselineOffsetZ})");
        // 默认：情绪波动在个体常态范围内
        return (XyRiskLevelEnum.Green, "情绪波动在个体常态范围内");
    }
}
