namespace Admin.NET.Application;

/// <summary>
/// 管理端班级列表输出 DTO。
/// 在管理后台的班级管理页展示班级信息，含教师名称（脱敏）和被试数量。
/// </summary>
public class XyAdminClassOutput
{
    public long Id { get; set; }
    /// <summary>所属学校 Id</summary>
    public long SchoolId { get; set; }
    /// <summary>所属年级 Id（可空）</summary>
    public long? GradeId { get; set; }
    /// <summary>班级名称</summary>
    public string Name { get; set; }
    /// <summary>心理教师用户 Id</summary>
    public long? TeacherUserId { get; set; }
    /// <summary>心理教师姓名（脱敏展示，如"张*师"）</summary>
    public string TeacherName { get; set; }
    /// <summary>班主任用户 Id</summary>
    public long? AdvisorUserId { get; set; }
    /// <summary>班主任姓名（脱敏展示，如"李*任"）</summary>
    public string AdvisorName { get; set; }
    /// <summary>该班级下在册的被试/学生总数（动态统计，非持久化字段）</summary>
    public int ParticipantCount { get; set; }
    /// <summary>创建时间</summary>
    public DateTime CreateTime { get; set; }
}
