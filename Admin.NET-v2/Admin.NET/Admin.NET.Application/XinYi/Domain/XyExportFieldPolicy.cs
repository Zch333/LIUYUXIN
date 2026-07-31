using System.Collections.Frozen;
using System.Globalization;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训科研导出字段策略（Functional Core，纯函数）。
// 修复审阅报告 P1-1：HMAC 伪匿名合格，但导出字段重新引入可关联标识
// （ParticipantNo + SchoolId/ClassId + 精确时间戳，在小班级样本下可重新识别）。
//
// 拆分两种导出用途：
//   ResearchDeidentified（默认，科研导出）
//     —— 删除直接标识符/准标识符列，墙钟时间泛化到日精度；
//   SubjectAccessRequest（个人数据访问权导出，PersonalData:{id}）
//     —— 数据主体本人依法获取自己的完整数据副本，不做去标识化删减。
//
// 学校、班级、风险等级等敏感列如需进入科研导出，必须由导出审批策略
// 逐项显式授权（后续演进点），不再作为所有科研导出的默认列。
// ============================================================================

/// <summary>导出用途：决定字段去标识化策略。</summary>
public enum XyExportPurpose
{
    /// <summary>科研去标识化导出（默认）：删除/泛化可关联标识，仅保留纵向分析必需字段。</summary>
    ResearchDeidentified = 0,

    /// <summary>数据主体访问请求导出：主体本人完整数据副本，保持原样。</summary>
    SubjectAccessRequest = 1
}

/// <summary>
/// 科研导出字段级去标识化策略。
/// 行集合变换为无副作用的确定性纯函数，可 100% 单元测试。
/// </summary>
public static class XyExportFieldPolicy
{
    /// <summary>数据集键：被试档案。</summary>
    public const string Participants = "participants";

    /// <summary>数据集键：训练 Session 汇总。</summary>
    public const string Sessions = "sessions";

    /// <summary>数据集键：训练 Trial 明细。</summary>
    public const string Trials = "trials";

    /// <summary>数据集键：量表答卷。</summary>
    public const string ScaleResponses = "scale";

    /// <summary>
    /// 被试档案去标识化删除列：稳定编号、学校/班级（小样本准标识符）、
    /// 年级、同意状态、风险等级（科研分析不必需，且构成敏感画像）。
    /// 保留：SubjectKey、ProjectId、Gender、AgeRange、IsMinor、RctGroupId、Status。
    /// </summary>
    private static readonly FrozenSet<string> ParticipantExcluded = new[]
    {
        "ParticipantNo", "SchoolId", "ClassId", "GradeName",
        "ConsentStatus", "GuardianConsentStatus", "RiskLevel"
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Session/Trial/量表去标识化删除列：稳定被试编号（SubjectKey 已承载纵向关联）。</summary>
    private static readonly FrozenSet<string> ParticipantNoOnlyExcluded = new[] { "ParticipantNo" }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// 日精度泛化的墙钟时间列：精确时间戳是强准标识符，泛化到 yyyy-MM-dd。
    /// 反应时/计时误差等毫秒级科研指标列不在此列（反应时是结果变量本身）。
    /// </summary>
    private static readonly FrozenSet<string> DayGeneralizedColumns = new[]
    {
        "StartTime", "EndTime", "ScheduledShowTime", "ActualShowTime", "ResponseTime", "SubmittedTime"
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// 解析导出用途：PersonalData:{participantId} 为数据主体访问请求；
    /// 其余全部为科研去标识化导出（默认严格策略，Fail Safe）。
    /// </summary>
    public static XyExportPurpose ResolvePurpose(string? datasetType)
        => datasetType?.Trim().StartsWith("personaldata:", StringComparison.OrdinalIgnoreCase) == true
            ? XyExportPurpose.SubjectAccessRequest
            : XyExportPurpose.ResearchDeidentified;

    /// <summary>按数据集键解析去标识化删除列集合。</summary>
    public static FrozenSet<string> ResolveExcludedColumns(string datasetKey)
        => datasetKey switch
        {
            Participants => ParticipantExcluded,
            Sessions or Trials or ScaleResponses => ParticipantNoOnlyExcluded,
            _ => FrozenSet<string>.Empty
        };

    /// <summary>
    /// 对导出数据行应用用途策略（不可变变换：返回新字典列表，不修改入参）。
    /// 主体访问请求导出原样返回；科研去标识化导出执行：删除列 + 日精度泛化 +
    /// Session 墙钟泛化前派生 SessionDurationMs（保留训练时长分析价值）。
    /// 注：量表 Feedback 列保留——它是系统生成的非诊断化文案（XyFeedbackGenerator），
    /// 并非被试自由文本，不构成自由文本泄露面。
    /// </summary>
    public static List<Dictionary<string, object>> ApplyPolicy(
        List<Dictionary<string, object>> rows, string datasetKey, XyExportPurpose purpose)
    {
        if (purpose == XyExportPurpose.SubjectAccessRequest || rows.Count == 0) return rows;

        var excluded = ResolveExcludedColumns(datasetKey);
        return rows.Select(row =>
        {
            var projected = new Dictionary<string, object>(row, StringComparer.Ordinal);
            foreach (var column in excluded) projected.Remove(column);

            // 会话时长派生列必须在墙钟时间泛化之前计算
            if (datasetKey == Sessions &&
                projected.TryGetValue("StartTime", out var startValue) && startValue is DateTime startTime &&
                projected.TryGetValue("EndTime", out var endValue) && endValue is DateTime endTime)
                projected["SessionDurationMs"] = (long)(endTime - startTime).TotalMilliseconds;

            foreach (var column in DayGeneralizedColumns)
                if (projected.TryGetValue(column, out var value) && value is DateTime dateTime)
                    projected[column] = dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            return projected;
        }).ToList();
    }
}
