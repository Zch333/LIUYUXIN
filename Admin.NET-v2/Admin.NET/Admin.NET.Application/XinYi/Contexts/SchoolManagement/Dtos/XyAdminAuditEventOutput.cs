namespace Admin.NET.Application
{
    /// <summary>
    /// 管理端审计事件日志输出 DTO。
    /// 用于展示管理员在系统中的敏感操作记录，满足合规审计要求。
    /// </summary>
    /// <remarks>
    /// 🔒 合规要求：
    /// 根据《个人信息保护法》和科研伦理审查要求，所有对敏感数据的访问和修改
    /// 都必须记录审计日志，包括操作人、操作时间、操作内容和操作对象。
    /// XyAuditEvent 实体持久化完整 JSON 载荷，但输出时进行截断脱敏，
    /// 避免在日志列表中泄露过多敏感信息。
    /// </remarks>
    public class XyAdminAuditEventOutput
    {
        public long Id { get; set; }
        /// <summary>操作人用户 Id</summary>
        public long? UserId { get; set; }
        /// <summary>关联的被试学生 Id（如有）</summary>
        public long? ParticipantId { get; set; }
        /// <summary>关联的研究项目 Id（如有）</summary>
        public long? ProjectId { get; set; }
        /// <summary>操作类型标识，如"ConsentTemplateVersioned""DataLockCreated"</summary>
        public string Action { get; set; }
        /// <summary>操作摘要文字描述，便于人工查阅审计轨迹</summary>
        public string Summary { get; set; }
        /// <summary>载荷 JSON 截断摘要，最多 64 字符，脱敏防止信息泄露</summary>
        public string PayloadSummary { get; set; }
        /// <summary>操作事件时间</summary>
        public DateTime EventTime { get; set; }
    }
}
