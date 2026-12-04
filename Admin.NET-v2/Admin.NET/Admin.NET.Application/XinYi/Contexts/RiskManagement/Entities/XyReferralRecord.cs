using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训专业医疗或医院转介申请单记录实体。
/// 当发生高级红色级别危机，心理老师决定将学生转介给专业精神卫生医疗机构时的伦理和过程档案。
/// </summary>
[SugarTable("xy_referral_record", "心忆轻训转介记录表")]
[SugarIndex("idx_xy_referral_participant", nameof(ParticipantId), OrderByType.Asc)]
[SugarIndex("idx_xy_referral_alert", nameof(AlertId), OrderByType.Asc)]
public class XyReferralRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 转介目标学生档案Id
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 关联并引发转介的心理危机警报Id
    /// </summary>
    [SugarColumn(ColumnDescription = "关联预警Id", IsNullable = true)]
    public long? AlertId { get; set; }

    /// <summary>
    /// 建议转介去的医院或心理咨询中心名称
    /// </summary>
    [SugarColumn(ColumnDescription = "转介去向", Length = 128)]
    public string ReferralTo { get; set; }

    /// <summary>
    /// 教师填写的转介前置辅导说明、家长知情确认备注
    /// </summary>
    [SugarColumn(ColumnDescription = "转介说明", Length = 512, IsNullable = true)]
    public string Remark { get; set; }
}