using System.Text.Json;
using Furion.DependencyInjection;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训审计事件统一写入与脱敏权威组件（Single Source of Truth）。
/// 统一所有业务服务与后台任务的 <see cref="XyAuditEvent"/> 构造、写入与字段值清洗逻辑，
/// 消除各上下文中重复的 WriteAudit / WriteAdminAudit / SafeAuditValue 副本。
/// </summary>
public class XyAuditWriter : ITransient
{
    private readonly SqlSugarRepository<XyAuditEvent> _auditRep;

    public XyAuditWriter(SqlSugarRepository<XyAuditEvent> auditRep)
    {
        _auditRep = auditRep;
    }

    /// <summary>
    /// 构造标准审计事件实体（统一服务端权威时间戳与 PayloadJson 序列化口径）。
    /// </summary>
    public static XyAuditEvent CreateEvent(
        long? userId,
        string action,
        long? participantId,
        long? projectId,
        string summary,
        object? payload = null) => new()
    {
        UserId = userId,
        ParticipantId = participantId,
        ProjectId = projectId,
        Action = action,
        Summary = summary,
        PayloadJson = payload == null ? null : JsonSerializer.Serialize(payload),
        EventTime = DateTime.Now
    };

    /// <summary>
    /// 写入单条审计事件记录。
    /// </summary>
    public Task WriteAsync(
        long? userId,
        string action,
        long? participantId,
        long? projectId,
        string summary,
        object? payload = null)
    {
        return _auditRep.InsertAsync(CreateEvent(userId, action, participantId, projectId, summary, payload));
    }

    /// <summary>
    /// 清洗写入审计摘要或 CSV 头部的外部标识值（仅保留字母、数字及 - _ :，最长 64 字符）。
    /// </summary>
    public static string SafeAuditValue(string? value)
    {
        var safe = new string((value ?? "dataset")
            .Where(u => char.IsLetterOrDigit(u) || u is '-' or '_' or ':')
            .Take(64)
            .ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "dataset" : safe;
    }
}
