namespace Admin.NET.Application;

// ============================================================================
// 函数式核心：心理测量学（BLUE.MD 10B.4 补丁 C / 计划 3.12.5 P0）
// Cronbach α、RCI（Jacobson & Truax）、MCID 判定；仅科研/教师内部报告使用。
// 禁止把 RCI/MCID 文案直接暴露给学生端（非诊断化红线）。
// ============================================================================

/// <summary>
/// 心理测量学纯函数：信度与个体变化可信度。
/// 用于科研导出/内部量表报告标注，不进入学生端话术。
/// </summary>
public static class XyPsychometrics
{
    /// <summary>默认临界 Z（双侧 95% ≈ 1.96）。</summary>
    public const double DefaultCriticalZ = 1.96;

    /// <summary>缺省重测/内部一致性信度（量表元数据未配置时的保守默认）。</summary>
    public const double DefaultReliability = 0.85;

    /// <summary>MCID 缺省为样本 SD 的比例（0.5 SD，科研常用近似，可被表配置覆盖）。</summary>
    public const double DefaultMcidSdFraction = 0.5;

    /// <summary>
    /// 单条答卷的心理测量标注（科研/导出；不含学生端文案）。
    /// </summary>
    public sealed record ResponsePsychometricsAnnotation(
        double? BaselineScore,
        double? ReliableChangeIndex,
        string ReliableChangeCategory,
        string ReliableChangeLabel,
        string ReliableChangeDirection,
        double? CronbachAlpha,
        double? ReliabilityUsed,
        double? SampleSd,
        double? McidThreshold,
        bool? MeetsMcid);

    /// <summary>
    /// 可靠变化判定结果（不可变值对象）。
    /// Category 使用中立编码，便于导出与 UI 映射，避免诊断性措辞。
    /// </summary>
    public sealed record ReliableChangeResult(
        double PreScore,
        double PostScore,
        double Delta,
        double Sem,
        double SeDiff,
        double Rci,
        double CriticalZ,
        // <summary>reliable_decrease | stable | reliable_increase</summary>
        string Category,
        // <summary>科研内部中文标签（无临床诊断词）</summary>
        string ResearchLabel,
        // <summary>是否达到 |RCI| ≥ criticalZ</summary>
        bool IsReliable,
        // <summary>按量表方向解释：改善 / 稳定 / 升高（非诊断）</summary>
        string DirectionLabel);

    /// <summary>
    /// 计算 Cronbach's α（基于被试×题目得分矩阵）。
    /// 行=被试，列=题目；列数须 ≥ 2，行数 ≥ 2。
    /// </summary>
    public static double CronbachAlpha(IReadOnlyList<IReadOnlyList<double>> itemScoresBySubject)
    {
        var alpha = TryCronbachAlpha(itemScoresBySubject);
        if (alpha is null)
            throw new ArgumentException("Cronbach α 需要至少 2 名被试、2 道题目且列数一致。", nameof(itemScoresBySubject));
        return alpha.Value;
    }

    /// <summary>
    /// 尝试计算 Cronbach's α；样本不足或列不一致时返回 null（命令式外壳用，避免 throw）。
    /// </summary>
    public static double? TryCronbachAlpha(IReadOnlyList<IReadOnlyList<double>> itemScoresBySubject)
    {
        if (itemScoresBySubject is null || itemScoresBySubject.Count < 2)
            return null;

        var k = itemScoresBySubject[0]?.Count ?? 0;
        if (k < 2)
            return null;

        if (itemScoresBySubject.Any(row => row is null || row.Count != k))
            return null;

        var n = itemScoresBySubject.Count;
        var itemVariances = new double[k];
        for (var j = 0; j < k; j++)
        {
            var col = new double[n];
            for (var i = 0; i < n; i++)
                col[i] = itemScoresBySubject[i][j];
            itemVariances[j] = Variance(col);
        }

        var totalScores = new double[n];
        for (var i = 0; i < n; i++)
        {
            double sum = 0;
            for (var j = 0; j < k; j++)
                sum += itemScoresBySubject[i][j];
            totalScores[i] = sum;
        }

        var totalVar = Variance(totalScores);
        if (totalVar <= 0)
            return 0;

        var sumItemVar = itemVariances.Sum();
        // α = (k / (k-1)) * (1 - Σσ²_i / σ²_total)
        return (k / (double)(k - 1)) * (1.0 - sumItemVar / totalVar);
    }

    /// <summary>
    /// 解析 RCI 用信度：有效 α（0&lt;α&lt;1）优先，否则默认 0.85。
    /// </summary>
    public static double ResolveReliability(double? cronbachAlpha) =>
        cronbachAlpha is > 0 and < 1 ? cronbachAlpha.Value : DefaultReliability;

    /// <summary>缺省 MCID 阈值 = max(0.5, SD × 0.5)。</summary>
    public static double DefaultMcidFromSd(double sampleSd)
    {
        if (sampleSd <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleSd), "样本标准差须 > 0。");
        return Math.Max(0.5, sampleSd * DefaultMcidSdFraction);
    }

    /// <summary>
    /// 对单条非 T0 答卷做完整心理测量标注（纯函数，分页无关：SD/α 须由外壳传入全量样本结果）。
    /// </summary>
    /// <param name="postScore">当前时点总分</param>
    /// <param name="baselineScore">同被试同量表 T0 分；null 则不算 RCI/MCID</param>
    /// <param name="sampleSd">该量表在项目范围内的全量样本 SD（禁止用当前页）</param>
    /// <param name="cronbachAlpha">该量表全量样本 α；null 时 RCI 用默认信度</param>
    /// <param name="lowerIsBetter">分数下降是否为改善</param>
    /// <param name="mcidThreshold">显式 MCID；null 时用 <see cref="DefaultMcidFromSd"/></param>
    public static ResponsePsychometricsAnnotation AnnotateResponse(
        double postScore,
        double? baselineScore,
        double sampleSd,
        double? cronbachAlpha,
        bool lowerIsBetter = true,
        double? mcidThreshold = null)
    {
        var reliability = ResolveReliability(cronbachAlpha);
        double? rci = null;
        string category = null;
        string label = null;
        string direction = null;
        bool? meetsMcid = null;
        double? mcid = null;

        if (baselineScore.HasValue && sampleSd > 0)
        {
            var rc = EvaluateReliableChange(
                baselineScore.Value, postScore, reliability, sampleSd, lowerIsBetter: lowerIsBetter);
            rci = rc.Rci;
            category = rc.Category;
            label = rc.ResearchLabel;
            direction = rc.DirectionLabel;

            mcid = mcidThreshold is > 0 ? mcidThreshold.Value : DefaultMcidFromSd(sampleSd);
            meetsMcid = MeetsMcid(baselineScore.Value, postScore, mcid.Value, lowerIsBetter);
        }

        return new ResponsePsychometricsAnnotation(
            baselineScore,
            rci,
            category,
            label,
            direction,
            cronbachAlpha,
            reliability,
            sampleSd > 0 ? sampleSd : null,
            mcid,
            meetsMcid);
    }

    /// <summary>
    /// Jacobson &amp; Truax 可靠变化指数（RCI）。
    /// SEM = SD * √(1−r)；SE_diff = SEM * √2；RCI = (post−pre) / SE_diff。
    /// </summary>
    /// <param name="preScore">基线分</param>
    /// <param name="postScore">后测/随访分</param>
    /// <param name="reliability">信度系数 α 或重测 r（0≤r&lt;1）</param>
    /// <param name="sampleSd">该量表样本标准差（&gt;0）</param>
    /// <param name="criticalZ">临界值，默认 1.96</param>
    /// <param name="lowerIsBetter">true 表示分数下降为改善（如焦虑量表）</param>
    public static ReliableChangeResult EvaluateReliableChange(
        double preScore,
        double postScore,
        double reliability,
        double sampleSd,
        double criticalZ = DefaultCriticalZ,
        bool lowerIsBetter = true)
    {
        if (reliability is < 0 or >= 1)
            throw new ArgumentOutOfRangeException(nameof(reliability), "信度须满足 0 ≤ r < 1。");
        if (sampleSd <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleSd), "样本标准差须 > 0。");
        if (criticalZ <= 0)
            throw new ArgumentOutOfRangeException(nameof(criticalZ), "临界 Z 须 > 0。");

        var sem = sampleSd * Math.Sqrt(1.0 - reliability);
        var seDiff = sem * Math.Sqrt(2.0);
        var delta = postScore - preScore;
        var rci = seDiff > 1e-12 ? delta / seDiff : 0.0;
        var absRci = Math.Abs(rci);
        var isReliable = absRci >= criticalZ;

        var category = !isReliable
            ? "stable"
            : rci < 0
                ? "reliable_decrease"
                : "reliable_increase";

        var researchLabel = category switch
        {
            "reliable_decrease" => "可靠下降",
            "reliable_increase" => "可靠升高",
            _ => "变化未达可靠阈值"
        };

        // 方向标签：按量表方向解释改善/升高，仍禁止临床诊断词
        string directionLabel;
        if (!isReliable)
            directionLabel = "稳定";
        else if (lowerIsBetter)
            directionLabel = rci < 0 ? "改善" : "升高";
        else
            directionLabel = rci > 0 ? "改善" : "降低";

        return new ReliableChangeResult(
            preScore, postScore, delta, sem, seDiff, rci, criticalZ,
            category, researchLabel, isReliable, directionLabel);
    }

    /// <summary>
    /// 最小临床重要差异（MCID）是否达到（仅科研标注，不面向学生）。
    /// </summary>
    public static bool MeetsMcid(double preScore, double postScore, double mcid, bool lowerIsBetter = true)
    {
        if (mcid <= 0)
            throw new ArgumentOutOfRangeException(nameof(mcid), "MCID 须 > 0。");
        var delta = postScore - preScore;
        return lowerIsBetter ? delta <= -mcid : delta >= mcid;
    }

    /// <summary>
    /// 样本标准差（总体 n−1）。点数 &lt; 2 时返回 0。
    /// </summary>
    public static double SampleStandardDeviation(IReadOnlyList<double> values)
    {
        if (values is null || values.Count < 2) return 0;
        return Math.Sqrt(Variance(values.ToArray()));
    }

    /// <summary>
    /// 为学生端生成的安全说明：仅说明“已记录对比”，不出现 RCI/临床词。
    /// 科研端应使用 <see cref="ReliableChangeResult.ResearchLabel"/>。
    /// </summary>
    public static string StudentSafeChangeNote() => "你的测评结果已记录，可用于后续成长对照。";

    private static double Variance(double[] values)
    {
        var n = values.Length;
        if (n < 2) return 0;
        var mean = values.Average();
        double sumSq = 0;
        foreach (var v in values)
        {
            var d = v - mean;
            sumSq += d * d;
        }
        return sumSq / (n - 1);
    }
}
