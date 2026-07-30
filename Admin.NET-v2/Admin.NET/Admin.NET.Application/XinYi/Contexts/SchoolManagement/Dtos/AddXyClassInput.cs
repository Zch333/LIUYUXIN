using System.ComponentModel.DataAnnotations;

namespace Admin.NET.Application;

/// <summary>
/// 新增班级的输入参数 DTO。
/// 包含班级关联的学校、年级、教师等信息。
/// </summary>
public class AddXyClassInput
{
    /// <summary>
    /// 所属学校的 Id，必填。
    /// </summary>
    [Required]
    public long SchoolId { get; set; }

    /// <summary>
    /// 所属年级的 Id，可选。
    /// 为 null 时不挂载特定年级，形成自由班级。
    /// </summary>
    public long? GradeId { get; set; }

    /// <summary>
    /// 班级名称，必填，最长 64 字符。
    /// 例如"一班""卓越班""心理兴趣小组"。
    /// </summary>
    [Required(ErrorMessage = "班级名称不能为空"), MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 心理教师用户 Id，可选。
    /// 负责该班学生的心理健康跟踪和危机处理。
    /// </summary>
    public long? TeacherUserId { get; set; }

    /// <summary>
    /// 班主任/辅导员用户 Id，可选。
    /// 配合心理教师完成知情同意和日常督促。
    /// </summary>
    public long? AdvisorUserId { get; set; }
}
