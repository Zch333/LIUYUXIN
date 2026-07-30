using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 新增研究项目的输入参数 DTO。
/// 用于创建 RCT 干预项目，包含项目基本信息、PI 和时点配置。
/// </summary>
public class AddXyProjectInput
{
    /// <summary>项目名称，如"2026年青少年工作记忆干预研究"</summary>
    [Required, MaxLength(128)]
    public string ProjectName { get; set; }

    /// <summary>项目唯一编号，具有唯一索引，用作被试编号前缀</summary>
    [Required, MaxLength(64)]
    public string ProjectCode { get; set; }

    /// <summary>首席研究员（PI）的用户 Id</summary>
    public long? PiUserId { get; set; }

    /// <summary>关联学校 Id（单中心研究适用）</summary>
    public long? SchoolId { get; set; }

    /// <summary>项目计划启动日期</summary>
    public DateTime? StartDate { get; set; }

    /// <summary>项目计划结束日期</summary>
    public DateTime? EndDate { get; set; }

    /// <summary>目标样本量</summary>
    public int SampleTarget { get; set; }

    /// <summary>测评时点配置 JSON，如 T0/T1/T2 各阶段的开放时间段</summary>
    public string TimePointConfigJson { get; set; }
}
