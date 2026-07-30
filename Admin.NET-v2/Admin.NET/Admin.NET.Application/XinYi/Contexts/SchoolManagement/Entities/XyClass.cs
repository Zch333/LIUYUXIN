using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 班级实体（XyClass）。
/// 对应学校中的一个行政班级，学生账号通过班级与学校关联。
/// </summary>
/// <remarks>
/// 🏫 业务含义：
/// 班级是学校下的核心组织单元，学生（被试）通过班级与学校关联。
/// 在 RCT 实验中，为了减少"班级效应"对实验结果的污染（同一班级学生相互影响），
/// 同一班级的学生应尽量分配到同一个研究项目中，以组（Group）为单位进行随机化。
/// 
/// 🧑‍🏫 教师关联：
/// - TeacherUserId（心理教师）：负责该班学生的心理健康跟踪，有查看训练数据和危机预警的权限。
/// - AdvisorUserId（班主任/辅导员）：配合心理教师完成知情同意和日常督促。
/// 
/// 📘 SqlSugar 特性：
/// [SugarTable] 的第二个参数是表注释，数据库建表时会写入 COMMENT 信息。
/// [SugarIndex] 用于在 SchoolId 列上创建普通索引，加速按学校查询班级的性能。
/// </remarks>
[SugarTable("xy_class", "心忆轻训班级表")]
[SugarIndex("idx_xy_class_school", nameof(SchoolId), OrderByType.Asc)]
public class XyClass : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属学校的主键 Id，外键逻辑关联 xy_school 表。
    /// 班级必须挂载在一个学校下，不允许存在游离的班级。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校Id")]
    public long SchoolId { get; set; }

    /// <summary>
    /// 所属年级的主键 Id（可空）。
    /// 部分自由组合班级（如"心理兴趣小组"）可能不挂载特定年级。
    /// 为 null 时表示该班级不属于任何预设年级，直接挂在学校下。
    /// </summary>
    /// <remarks>
    /// 📘 long? 表示可空长整型（Nullable&lt;long&gt;），
    /// 在数据库中对应可为 NULL 的 bigint 列。
    /// </remarks>
    [SugarColumn(ColumnDescription = "年级Id")]
    public long? GradeId { get; set; }

    /// <summary>
    /// 班级名称，例如"高一（3）班""卓越班""心理社团"。
    /// 同一学校内建议使用不重复的班级名称以便区分。
    /// </summary>
    [SugarColumn(ColumnDescription = "班级名称", Length = 64)]
    [Required, MaxLength(64)]
    public string Name { get; set; }

    /// <summary>
    /// 负责该班级的心理教师（系统用户 Id）。
    /// 该教师具有本班被试的训练数据查看权限、危机预警处理权限。
    /// 若为 null 则表示该班级暂未分配心理教师。
    /// </summary>
    [SugarColumn(ColumnDescription = "心理教师用户Id")]
    public long? TeacherUserId { get; set; }

    /// <summary>
    /// 该班级的班主任/辅导员（系统用户 Id）。
    /// 班主任通常作为知情同意书签署的见证人和日常训练督促的配合人员。
    /// 若为 null 则表示该班级暂未分配班主任。
    /// </summary>
    [SugarColumn(ColumnDescription = "班主任用户Id")]
    public long? AdvisorUserId { get; set; }
}
