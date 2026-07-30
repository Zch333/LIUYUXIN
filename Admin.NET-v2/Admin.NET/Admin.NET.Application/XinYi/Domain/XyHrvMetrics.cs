namespace Admin.NET.Application;

/// <summary>
/// HRV 时域指标计算的函数式核心（BLUE.MD 10A.2 / V1.1 G2）。
/// 心理学/生理学背景：心率变异性（Heart Rate Variability, HRV）是指逐次心跳周期差异的变化情况，
/// 反映自主神经系统（Autonomic Nervous System, ANS）中交感神经（Sympathetic）与副交感神经（Parasympathetic/Vagal）
/// 的动态平衡。高 HRV 通常与良好的情绪调节能力相关，低 HRV 与焦虑、抑郁等内化问题相关。
///
/// 使用光电容积描记术（PPG）采集 RR 间期（R-R Interval，即心跳间隔，单位毫秒），
/// 计算经典时域指标：
///   - MeanHR（平均心率）
///   - SDNN（全部正常窦性心搏间期的标准差）
///   - RMSSD（相邻 RR 间期差值的均方根）
///   - pNN50（相邻 RR 间期差值 > 50ms 的百分比）
///
/// 先剔除伪迹（Artifact Rejection），再计算指标。
/// ✅ 纯函数：无副作用、确定性、可单测；与前端 training-engine/core/hrv-metrics.ts 同构保持一致性。
/// </summary>
public static class XyHrvMetrics
{
    /// <summary>
    /// 生理合理 RR 间期下限（300ms），约对应最大心率 200bpm。
    /// 低于此值的 RR 间期不可能是正常窦性心搏，视为传感器伪迹或运动伪迹。
    /// </summary>
    public const double MinValidRrMs = 300.0;

    /// <summary>
    /// 生理合理 RR 间期上限（2000ms），约对应最小心率 30bpm。
    /// 高于此值的 RR 间期通常为漏检或传感器脱落导致。
    /// </summary>
    public const double MaxValidRrMs = 2000.0;

    /// <summary>
    /// 相邻 RR 间期相对差阈值（20%）。
    /// 正常窦性心律下相邻 RR 间期的差异通常在 10% 以内，
    /// 超过 20% 很可能是异位搏动（Premature Beat）或伪迹。
    /// </summary>
    public const double MaxAdjacentDeltaRatio = 0.2;

    /// <summary>
    /// 可计算 HRV 指标所需的最少有效样本数（5 个）。
    /// HRV 指标在样本极少时统计方差极大，少于 5 个有效 RR 间期时计算结果不可靠。
    /// </summary>
    public const int MinSampleCount = 5;

    /// <summary>
    /// HRV 时域计算结果（不可变值对象）。
    /// sealed record：C# 9.0 记录类型，值相等性，不可变性。
    /// 记录所有输入样本数、接受数和伪迹剔除率，便于评估数据质量。
    /// </summary>
    public sealed record HrvResult(
        double MeanHr,           // 平均心率（bpm），由平均 RR 间期换算：60000 / meanRR
        double Sdnn,             // SDNN：全部 RR 间期的标准差（ms），反映总体 HRV
        double Rmssd,            // RMSSD：相邻 RR 间期差值的均方根（ms），反映副交感神经活性
        double Pnn50,            // pNN50：相邻 RR 间期差值 > 50ms 的百分比（%），副交感神经指标
        int SampleCount,         // 原始 RR 样本总数
        int AcceptedCount,       // 伪迹剔除后的有效样本数
        double ArtifactRatio);   // 伪迹剔除率（0~1），过高提示信号质量差

    /// <summary>
    /// 空结果单例（无有效样本时返回）。
    /// 使用 `with` 表达式创建副本的语法：`Empty with { SampleCount = N }` 可以基于空结果创建新实例。
    /// </summary>
    public static HrvResult Empty { get; } = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    /// 解析文本格式的 RR 间期序列。
    /// 前端以 CSV/TSV 等文本格式上报 RR 数据，需要灵活的分隔符支持。
    /// 支持的字符：逗号、空格、分号、换行、制表符、中文逗号、中文顿号、中文分号。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="text">RR 间期文本（如 "800 820 790 810 830"）</param>
    /// <returns>解析后的 RR 间期列表（单位：毫秒）</returns>
    public static IReadOnlyList<double> ParseRrText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        // 集合表达式 [] 是 C# 12 的新语法，等价于 Array.Empty&lt;double&gt;()，更简洁
        var separators = new[] { ',', ' ', ';', '\n', '\r', '\t', '，', '、', '；' };
        var list = new List<double>();
        // String.Split + RemoveEmptyEntries 跳过空段
        foreach (var token in text.Split(separators, StringSplitOptions.RemoveEmptyEntries))
            // double.TryParse：安全的解析方法，不会抛出异常，失败时返回 false
            if (double.TryParse(token.Trim(), out var v) && v > 0) list.Add(v);
        return list;
    }

    /// <summary>
    /// 伪迹（Artifact）剔除算法。
    /// 剔除依据：
    ///   1. 超出生理合理范围（300~2000ms）
    ///   2. 与前一个已接受 RR 的相对差超过 20%（可能为异位搏动）
    /// 注意：逐个判断时以前一个"已接受"的 RR 为基准，而非前一个"原始"RR，
    /// 避免伪迹传播效应（一个伪迹导致后续所有值被误判）。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="rr">原始 RR 间期序列（毫秒）</param>
    /// <returns>伪迹剔除后的 RR 序列</returns>
    public static IReadOnlyList<double> RejectArtifacts(IReadOnlyList<double> rr)
    {
        var accepted = new List<double>(rr.Count); // 预设容量减少扩容
        double? prev = null; // nullable double 跟踪前一个已接受值
        foreach (var v in rr)
        {
            // 条件 1：生理范围检查
            if (v < MinValidRrMs || v > MaxValidRrMs) continue;
            // 条件 2：相对差检查（prev is > 0 是 C# 9.0 的模式匹配语法）
            if (prev is > 0 && Math.Abs(v - prev.Value) / prev.Value > MaxAdjacentDeltaRatio) continue;
            accepted.Add(v);
            prev = v;
        }
        return accepted;
    }

    /// <summary>
    /// 由原始 RR 间期序列计算时域 HRV 指标。
    /// 流程：伪迹剔除 → 计算 MeanHR → 计算 SDNN → 计算 RMSSD → 计算 pNN50。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="rawRr">原始 RR 间期序列（毫秒）</param>
    /// <returns>HRV 计算结果；无有效样本时返回 <see cref="Empty"/></returns>
    public static HrvResult Compute(IReadOnlyList<double> rawRr)
    {
        if (rawRr is null || rawRr.Count == 0) return Empty;

        // Step 1: 伪迹剔除
        var accepted = RejectArtifacts(rawRr);
        var n = accepted.Count;
        var artifactRatio = (double)(rawRr.Count - n) / rawRr.Count;

        // 无有效样本时返回含伪迹率的空结果
        // 注意 `with` 表达式的用法：基于 Empty 创建副本，只修改指定属性
        if (n == 0)
            return Empty with { SampleCount = rawRr.Count, ArtifactRatio = Math.Round(artifactRatio, 4) };

        // Step 2: 平均 RR → 平均心率
        var mean = accepted.Average();
        var meanHr = mean > 0 ? 60000.0 / mean : 0;

        // Step 3: SDNN（总体标准差，反映总 HRV）
        var variance = accepted.Sum(x => (x - mean) * (x - mean)) / n;
        var sdnn = Math.Sqrt(variance);

        // Step 4: RMSSD（相邻差方均根）和 pNN50（相邻差 > 50ms 比例）
        // 这两个指标主要反映副交感神经（迷走神经）活性
        double sumSqDiff = 0;
        var nn50 = 0;
        for (var i = 1; i < n; i++)
        {
            var diff = accepted[i] - accepted[i - 1];
            sumSqDiff += diff * diff;
            if (Math.Abs(diff) > 50) nn50++;
        }
        var rmssd = n > 1 ? Math.Sqrt(sumSqDiff / (n - 1)) : 0;
        var pnn50 = n > 1 ? (double)nn50 / (n - 1) * 100.0 : 0;

        return new HrvResult(
            Math.Round(meanHr, 2),
            Math.Round(sdnn, 2),
            Math.Round(rmssd, 2),
            Math.Round(pnn50, 2),
            rawRr.Count,
            n,
            Math.Round(artifactRatio, 4));
    }

    /// <summary>
    /// 便捷方法：从文本解析 RR 序列后直接计算 HRV 指标。
    /// 组合了 <see cref="ParseRrText"/> 和 <see cref="Compute"/> 两个纯函数。
    /// 表达式体方法（Expression-bodied Method）：`=>` 箭头语法，单行方法无需花括号。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="rrText">RR 间期文本（支持多分隔符混合）</param>
    /// <returns>HRV 计算结果</returns>
    public static HrvResult ComputeFromText(string rrText) => Compute(ParseRrText(rrText));
}
