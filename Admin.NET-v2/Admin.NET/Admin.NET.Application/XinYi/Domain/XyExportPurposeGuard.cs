using System.Collections.Frozen;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训导出用途/来源守卫（Functional Core，纯函数）。
// 修复审阅报告 review-2 P0-1：个人数据访问请求（SubjectAccessRequest）与科研导出
// 共用同一任务模型和下载通道，形成科研人员越权读取未去标识化个人数据的路径。
//
// 核心原则：法律处理目的（Purpose）与任务来源（Origin）是数据库不可变字段，
// 不再由 DatasetType 字符串前缀隐式表达。字符串前缀仅作为存量数据的兼容回退。
// ============================================================================

/// <summary>导出任务来源：决定任务的创建通道。</summary>
public enum XyExportOrigin
{
    /// <summary>科研人员通过 export/apply 提交，经合规审批后生成。</summary>
    ResearchApplication = 0,

    /// <summary>数据主体访问/导出请求（xy_data_request）批准后由系统内部创建。</summary>
    DataRequest = 1
}

/// <summary>
/// 导出用途/来源判定与科研数据集封闭枚举白名单。
/// 全部为无副作用的确定性纯函数，可 100% 单元测试。
/// </summary>
public static class XyExportPurposeGuard
{
    /// <summary>存量数据中个人数据任务的 DatasetType 前缀（兼容回退判定用）。</summary>
    public const string LegacyPersonalDataPrefix = "personaldata:";

    /// <summary>
    /// 科研导出允许的数据集封闭枚举（小写别名全集，含历史命名）。
    /// 白名单之外的任意字符串（含 PersonalData:*）一律拒绝——
    /// 安全边界由服务端强制，不依赖审批者人工识别字符串。
    /// </summary>
    private static readonly FrozenSet<string> AllowedResearchDatasetTypes = new[]
    {
        // 被试档案
        "participants", "participantinfo",
        // 训练 Session 汇总
        "sessionsummary", "trainingsession",
        // 训练 Trial 长表明细
        "triallongtable", "trainingtrialdetails",
        // 量表响应长表
        "scalelongtable", "scaleresponse", "scaleresponses",
        // 数据完整率摘要
        "integrity", "dataintegrity"
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// 判定科研导出申请的数据集类型是否合法（封闭枚举白名单）。
    /// PersonalData:* 及任何未知字符串一律返回 false。
    /// </summary>
    public static bool IsAllowedResearchDatasetType(string? datasetType)
    {
        var normalized = (datasetType ?? string.Empty).Trim().ToLowerInvariant();
        return normalized.Length > 0 && AllowedResearchDatasetTypes.Contains(normalized);
    }

    /// <summary>
    /// 解析任务的有效用途：以数据库 Purpose 字段为准；
    /// 存量任务（Purpose 字段默认 Research）若 DatasetType 仍带 PersonalData: 前缀，
    /// 按 SubjectAccessRequest 兜底，保证历史个人数据文件不会落入科研通道。
    /// </summary>
    public static XyExportPurpose ResolveEffectivePurpose(XyExportPurpose storedPurpose, string? datasetType)
        => storedPurpose == XyExportPurpose.SubjectAccessRequest ||
            datasetType?.Trim().StartsWith(LegacyPersonalDataPrefix, StringComparison.OrdinalIgnoreCase) == true
            ? XyExportPurpose.SubjectAccessRequest
            : XyExportPurpose.ResearchDeidentified;

    /// <summary>判定任务是否允许出现在科研通道（分页/下载）。</summary>
    public static bool IsResearchChannelAllowed(XyExportPurpose storedPurpose, string? datasetType)
        => ResolveEffectivePurpose(storedPurpose, datasetType) == XyExportPurpose.ResearchDeidentified;

    /// <summary>
    /// 统一校验导出任务用途不变量（审阅报告 review P2）。
    /// 实体属性可被赋值、字段"不可变"此前仅是约定；Worker 在生成文件前必须再次执行本校验，
    /// 防止任何异常落库的任务带着矛盾用途组合进入生成链路。
    /// </summary>
    public static void ValidateInvariant(XyExportPurpose purpose, XyExportOrigin origin, long? dataRequestId, long? subjectParticipantId, string? datasetType)
    {
        if (purpose == XyExportPurpose.ResearchDeidentified)
        {
            if (origin != XyExportOrigin.ResearchApplication || dataRequestId != null || subjectParticipantId != null)
                throw new InvalidOperationException("Invalid research export invariant.");
            if (!IsAllowedResearchDatasetType(datasetType))
                throw new InvalidOperationException("Invalid research export dataset type.");
            return;
        }

        // SubjectAccessRequest：必须源自已批准的数据请求且主体明确
        if (origin != XyExportOrigin.DataRequest || !dataRequestId.HasValue || !subjectParticipantId.HasValue)
            throw new InvalidOperationException("Invalid subject access export invariant.");
    }
}
