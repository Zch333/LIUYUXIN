using System.Text.Json;

namespace Admin.NET.Application;

// ============================================================================
// 函数式核心：CONSORT-EHEALTH / TIDieR 干预描述元数据（BLUE.MD 10B.7-J / 计划 3.12.5）
// 配置驱动、优先无新表；导出水印/结项材料复用。
// ============================================================================

/// <summary>
/// 数字健康 RCT 报告规范字段（TIDieR 可复制描述 + CONSORT-EHEALTH 最小集）。
/// 纯函数：给定项目级覆盖项与默认平台描述，输出稳定字段列表。
/// </summary>
public static class XyInterventionReportMeta
{
    /// <summary>单条报告字段（Code 稳定，便于导出与论文附录对齐）。</summary>
    public sealed record ReportField(string Code, string Title, string Value);

    /// <summary>
    /// 平台默认剂量（BLUE.MD 核心结论：5 分钟微训练）。
    /// 项目可通过 TimePointConfigJson 或 overrides 覆盖。
    /// </summary>
    public const int DefaultPlannedSessions = 20;
    public const int DefaultSessionMinutes = 5;

    /// <summary>
    /// 从项目 TimePointConfigJson 解析计划剂量；缺省回落平台默认。
    /// 支持键：plannedSessions / sessionMinutes / PlannedSessions / SessionMinutes。
    /// ✅ 纯函数。
    /// </summary>
    public static (int PlannedSessions, int SessionMinutes) ResolveProtocol(string timePointConfigJson)
    {
        if (string.IsNullOrWhiteSpace(timePointConfigJson))
            return (DefaultPlannedSessions, DefaultSessionMinutes);

        try
        {
            using var doc = JsonDocument.Parse(timePointConfigJson);
            var root = doc.RootElement;
            var sessions = TryReadInt(root, "plannedSessions")
                ?? TryReadInt(root, "PlannedSessions")
                ?? DefaultPlannedSessions;
            var minutes = TryReadInt(root, "sessionMinutes")
                ?? TryReadInt(root, "SessionMinutes")
                ?? DefaultSessionMinutes;
            if (sessions < 1) sessions = DefaultPlannedSessions;
            if (minutes < 1) minutes = DefaultSessionMinutes;
            return (sessions, minutes);
        }
        catch (JsonException)
        {
            return (DefaultPlannedSessions, DefaultSessionMinutes);
        }
    }

    private static int? TryReadInt(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var el)) return null;
        return el.ValueKind switch
        {
            JsonValueKind.Number when el.TryGetInt32(out var n) => n,
            JsonValueKind.String when int.TryParse(el.GetString(), out var n) => n,
            _ => null
        };
    }

    /// <summary>
    /// 心忆轻训默认干预描述（TIDieR 条目 1–12 最小可复制集）。
    /// </summary>
    public static IReadOnlyList<ReportField> BuildTidierFields(
        string projectName = "心忆轻训试点项目",
        int plannedSessions = DefaultPlannedSessions,
        int sessionMinutes = DefaultSessionMinutes,
        IReadOnlyDictionary<string, string> overrides = null)
    {
        if (plannedSessions < 1) plannedSessions = DefaultPlannedSessions;
        if (sessionMinutes < 1) sessionMinutes = DefaultSessionMinutes;

        var defaults = new List<ReportField>
        {
            new("TIDieR.1", "Brief name", "心忆轻训（校园工作记忆微训练）"),
            new("TIDieR.2", "Why", "基于工作记忆与注意控制负荷调节的亚临床压力缓解假设；不提供临床诊断或治疗。"),
            new("TIDieR.3", "What materials", "PC Web 训练引擎（N-back/Stroop/倒背/空间广度/对照阅读/点探测）+ 标准化量表包"),
            new("TIDieR.4", "What procedures", "登录→知情同意→设备检测→基线测评→按计划训练→周测/阶段测评→成长反馈与个人报告"),
            new("TIDieR.5", "Who provided", "学校教师/科研项目组组织；系统自动自适应难度与风险关怀分级"),
            new("TIDieR.6", "How", "个体在线自学；可选班级节奏督促；无面对面心理咨询成分"),
            new("TIDieR.7", "Where", "学校机房或家庭 PC Web（Chrome/Edge 推荐）"),
            new("TIDieR.8", "When and how much",
                $"{projectName}：计划约 {plannedSessions} 次，每次约 {sessionMinutes} 分钟微训练；实际剂量以 Session 完成记录为准"),
            new("TIDieR.9", "Tailoring", "自适应难度推荐 + 情绪安全阀关怀降级；高风险中性刺激优先"),
            new("TIDieR.10", "Modifications", "版本变更以发布说明与锁库版本为准；导出绑定 LockVersion"),
            new("TIDieR.11", "How well planned", "完整率/Session 质控/HMAC 完整性签名（Strict）/孤儿 Session 补偿"),
            new("TIDieR.12", "How well actual", "导出 integrity 数据集与审计事件可复核"),
            new("CONSORT-EHEALTH.Mode", "Delivery mode", "Internet-based self-guided cognitive training (no clinical claim)"),
            new("CONSORT-EHEALTH.Adherence", "Adherence definition", "Completed training sessions per protocol window; quality flags on trials"),
            new("CONSORT-EHEALTH.NonDiagnostic", "Safety statement", "Outputs are non-diagnostic; crisis flow refers to school counseling pathway"),
        };

        if (overrides is null || overrides.Count == 0)
            return defaults;

        return defaults
            .Select(f => overrides.TryGetValue(f.Code, out var v) && !string.IsNullOrWhiteSpace(v)
                ? f with { Value = v.Trim() }
                : f)
            .ToList();
    }

    /// <summary>
    /// 转为导出 CSV 水印注释行（# Code,Title,Value）。
    /// </summary>
    public static IReadOnlyList<string> ToWatermarkLines(IReadOnlyList<ReportField> fields)
    {
        if (fields is null || fields.Count == 0) return [];
        var lines = new List<string>(fields.Count + 1)
        {
            "# CONSORT-EHEALTH / TIDieR Intervention Metadata"
        };
        foreach (var f in fields)
        {
            var title = EscapeCsvFragment(f.Title);
            var value = EscapeCsvFragment(f.Value);
            lines.Add($"# {f.Code},{title},{value}");
        }
        return lines;
    }

    /// <summary>宽表附加列：字段 Code → 值。</summary>
    public static IReadOnlyDictionary<string, string> ToFlatMap(IReadOnlyList<ReportField> fields)
    {
        if (fields is null || fields.Count == 0)
            return new Dictionary<string, string>();
        return fields.ToDictionary(f => f.Code, f => f.Value, StringComparer.Ordinal);
    }

    /// <summary>
    /// CSV 片段转义：去换行；含逗号/引号时 RFC4180 双引号包裹。
    /// 水印行以 # 开头，仍须防止 Value 内逗号破坏三段结构。
    /// 公开供单测与导出 Worker 共用，保持与水印行一致的转义语义。
    /// </summary>
    public static string EscapeCsvFragment(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var s = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (s.Contains('"') || s.Contains(',') || s.Contains('#'))
            return "\"" + s.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        return s;
    }
}
