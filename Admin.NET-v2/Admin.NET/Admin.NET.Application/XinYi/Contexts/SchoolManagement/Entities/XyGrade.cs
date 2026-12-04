using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 年级实体（XyGrade）。
/// 用于将学校内的班级和被试按学届/年级进行分类管理。
/// </summary>
/// <remarks>
/// 🏫 业务含义：
/// 年级是学校下的时间维度的组织结构，例如"高一""高二""初一""初二"。
/// 通过入学年份（EntranceYear）可以动态计算当前学届，便于按年级推送训练计划
/// 和进行纵向科研追踪（如追踪同一批学生多个学期的变化）。
/// 
/// 📘 与 XyClass 的关系：
/// XyGrade 是一级分类，XyClass 是二级分类。一个年级下可以有多个班级，
/// XyClass.GradeId 引用 XyGrade.Id。但 GradeId 可为空，允许存在"自由班级"。
/// </remarks>
[SugarTable("xy_grade", "心忆轻训年级表")]
[SugarIndex("idx_xy_grade_school", nameof(SchoolId), OrderByType.Asc)]
public class XyGrade : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属学校的主键 Id，外键逻辑关联 xy_school 表。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 年级名称，例如"高一""高二""初一""初二"等。
    /// </summary>
    [SugarColumn(ColumnDescription = "年级名称", Length = 64)]
    [Required, MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 入学年份（如 2025、2026）。
    /// 用于动态计算当前学年和学届，例如 2025 年入学的高一学生到 2026 年升入高二。
    /// 在科研分析中，可按入学年份纵向追踪同一批学生的训练效果变化。
    /// </summary>
    /// <remarks>
    /// 📘 int 类型在数据库中对应 integer，不带时区信息，纯数值存储。
    /// </remarks>
    [SugarColumn(ColumnDescription = "入学年份")]
    public int EntranceYear { get; set; }
}
