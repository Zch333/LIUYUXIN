using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 学校实体（XySchool）。
/// 对应合作中学/小学的基本信息，是班级和学期年级的根容器。
/// </summary>
/// <remarks>
/// 🏫 业务含义：
/// 心忆轻训以"学校"为最小部署单元，学校负责人（通常是心理老师或德育处主任）
/// 承担学生入组、知情同意组织、危机转介配合等协调角色。
/// 每一所学校在系统中有一个唯一编码（Code），用于批量导入学生账号时的学校标识。
/// 
/// 📘 继承体系：EntityBaseTenantOrgDel 是多租户+组织机构+逻辑删除基类，
/// 提供 Id、TenantId、OrgId、IsDelete、CreateTime、UpdateTime 等公共字段。
/// SqlSugar ORM 会自动识别 IsDelete=true 的记录为逻辑删除，查询时默认过滤。
/// </remarks>
[SugarTable("xy_school", "心忆轻训学校表")]
[SugarIndex("idx_xy_school_code", nameof(Code), OrderByType.Asc, true)]
public class XySchool : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 学校名称，例如"心忆第一中学""华南师范大学附属中学"。
    /// 在管理端创建学校和班级时供用户识别选择。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校名称", Length = 128)]
    [Required, MaxLength(128)]
    public string Name { get; set; }

    /// <summary>
    /// 学校编码，全局唯一（由数据库唯一索引保证）。
    /// 用于批量导入学生账号时的学校标识，以及对外接口对接。
    /// 编码规则建议：地区缩写+学校名缩写，如"GZXY"表示广州心忆中学。
    /// </summary>
    /// <remarks>
    /// 📘 SugarIndex 第三个参数 true 表示唯一索引（Unique Index），
    /// 数据库层面强制不可重复，业务层在 AddSchool/UpdateSchool 中也做了二次校验。
    /// </remarks>
    [SugarColumn(ColumnDescription = "学校编码", Length = 64)]
    [Required, MaxLength(64)]
    public string Code { get; set; }

    /// <summary>
    /// 学校项目联系人姓名，通常为学校心理教师或德育处项目对接人。
    /// 当学生出现危机预警等级（如 Red 级别）时，系统可通过此联系人进行转介通知。
    /// </summary>
    [SugarColumn(ColumnDescription = "学校联系人", Length = 64)]
    [MaxLength(64)]
    public string ContactName { get; set; }

    /// <summary>
    /// 学校联系人电话，用于紧急联络或日常沟通。
    /// </summary>
    [SugarColumn(ColumnDescription = "联系电话", Length = 32)]
    [MaxLength(32)]
    public string ContactPhone { get; set; }

    /// <summary>
    /// 备注信息，用于记录学校合作背景、项目推行限制条件或特殊历史情况。
    /// </summary>
    [SugarColumn(ColumnDescription = "备注", Length = 256)]
    [MaxLength(256)]
    public string Remark { get; set; }
}

