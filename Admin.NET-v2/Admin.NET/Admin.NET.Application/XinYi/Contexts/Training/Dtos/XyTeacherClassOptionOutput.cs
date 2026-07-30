namespace Admin.NET.Application;

/// <summary>
/// 教师端班级选项输出 DTO。
/// 教师选择班级下拉框时使用的班级选项列表，包含班级内被试数量。
/// </summary>
public sealed record XyTeacherClassOptionOutput
{
    /// <summary>班级 Id</summary>
    public long ClassId { get; set; }
    /// <summary>班级名称</summary>
    public string ClassName { get; set; }
    /// <summary>学校 Id</summary>
    public long SchoolId { get; set; }
    /// <summary>班级内被试学生数量</summary>
    public int ParticipantCount { get; set; }
}