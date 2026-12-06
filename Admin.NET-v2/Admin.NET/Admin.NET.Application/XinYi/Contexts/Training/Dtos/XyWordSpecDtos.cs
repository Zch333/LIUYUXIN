namespace Admin.NET.Application;

/// <summary>
/// 学生端星尘兑换入参。
/// </summary>
public class XyStardustRedeemInput
{
    /// <summary>兑换项编码（如 skin-nebula / merch-notebook）</summary>
    public string RewardCode { get; set; } = string.Empty;
}

/// <summary>
/// 学生端个人信息处理报告输出 DTO（对应申报书 3.4.4 数据权利与透明告知）。
/// </summary>
public class XyClientPrivacyReportOutput
{
    public string EthicsApprovalNo { get; set; } = "SDNU2025-011-PSY";
    public string SupportHotline { get; set; } = "0531-86180038";
    public string ParticipantNo { get; set; } = string.Empty;
    public string DataMinimizationSummary { get; set; } = string.Empty;
    public string EncryptionAndDesensitization { get; set; } = string.Empty;
    public string RetentionPolicy { get; set; } = string.Empty;
    public string ErasureRightsSummary { get; set; } = string.Empty;
    public int FinishedTrainingSessions { get; set; }
    public int SubmittedScaleResponses { get; set; }
    public int SignedConsentRecords { get; set; }
    public int SubmittedDataRequests { get; set; }
    public DateTime GeneratedAt { get; set; }
}

/// <summary>
/// 教师端班级整体焦虑水平热力图输出 DTO（对应申报书 1.3 &amp; 3.5.2）。
/// 仅包含班级聚合分布，不暴露学生真实姓名与个体明文得分。
/// </summary>
public class XyTeacherClassHeatmapOutput
{
    public long ClassId { get; set; }
    public int TotalParticipants { get; set; }
    public List<string> Weeks { get; set; } = new();
    public List<string> RiskTiers { get; set; } = new() { "平稳", "轻度波动", "需关注", "重点关怀" };
    /// <summary>ECharts heatmap 三元组：[weekIndex, tierIndex, count]</summary>
    public List<int[]> Matrix { get; set; } = new();
    public List<XyTeacherWeeklyAnxietyPoint> WeeklyAverages { get; set; } = new();
    public string Disclaimer { get; set; } = "班级热力图仅展示匿名聚合趋势，用于关怀参考，不构成医学诊断结论。";
}

public class XyTeacherWeeklyAnxietyPoint
{
    public string WeekLabel { get; set; } = string.Empty;
    public int ResponseCount { get; set; }
    public decimal AverageScore { get; set; }
}
