using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 更新项目的输入 DTO。
/// 继承自 AddXyProjectInput，额外包含主键 Id。
/// </summary>
public class UpdateXyProjectInput : AddXyProjectInput
{
    [Required]
    public long Id { get; set; }
}

/// <summary>
/// 被试状态变更输入 DTO。
/// 用于科研端或教师端手动更新被试的生命周期状态。
/// </summary>
public class XyParticipantStatusInput : XyIdInput
{
    /// <summary>目标状态值</summary>
    [Required]
    public XyParticipantStatusEnum Status { get; set; }

    /// <summary>状态变更原因备注，用于审计追溯</summary>
    [MaxLength(512)]
    public string Remark { get; set; }
}

/// <summary>
/// 学生账号批量导入输入 DTO。
/// 包含多个待导入的学生记录行。
/// </summary>
public class XyStudentAccountImportInput
{
    /// <summary>待导入的学生账号行列表</summary>
    [Required]
    public List<XyStudentAccountImportRowInput> Rows { get; set; } = new();
}

/// <summary>
/// 账号生命周期操作输入 DTO（如批量激活/冻结/删除）。
/// 指定一批被试 Id 执行批量操作。
/// </summary>
public class XyAccountLifecycleInput
{
    /// <summary>待操作的被试 Id 列表</summary>
    [Required]
    public List<long> ParticipantIds { get; set; } = new();
}
