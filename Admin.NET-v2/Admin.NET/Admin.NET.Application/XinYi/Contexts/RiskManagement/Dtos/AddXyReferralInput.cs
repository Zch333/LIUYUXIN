using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 教师端创建心理转介记录的输入 DTO。
/// 🧠 业务含义：当教师评估学生需要外部专业机构介入时（如红色风险），
/// 通过此输入创建转介单，记录转介去向和原因。
/// 📘 语法：MaxLength 约束字段最大字符数，与数据库字段定义一致。
/// </summary>
public class AddXyReferralInput
{
    /// <summary>被转介的学生（被试）档案 Id。[Required] 确保必填</summary>
    [Required]
    public long ParticipantId { get; set; }

    /// <summary>关联的风险预警 Id（可选，标记转介的触发来源）</summary>
    public long? AlertId { get; set; }

    /// <summary>转介去向（如"市第一人民医院心理科"）。[Required] 确保必填</summary>
    [Required, MaxLength(128)]
    public string ReferralTo { get; set; }

    /// <summary>转介说明/备注（含家长知情确认等信息）。[Required] 确保必填</summary>
    [Required, MaxLength(512)]
    public string Remark { get; set; }
}
