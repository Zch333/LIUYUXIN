using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训未成年被试的家长/监护人授权实体（映射表 xy_guardian_consent）。
/// </summary>
[SugarTable("xy_guardian_consent", "心忆轻训监护人授权表")]
[SugarIndex("idx_xy_guardian_part_status", nameof(ParticipantId), OrderByType.Asc, nameof(Status), OrderByType.Asc)]
public class XyGuardianConsent : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    [SugarColumn(ColumnDescription = "监护人姓名，敏感字段需脱敏展示", Length = 64)]
    [MaxLength(64)]
    public string GuardianName { get; set; }

    [SugarColumn(ColumnDescription = "授权文件Id")]
    public long? FileId { get; set; }

    [SugarColumn(ColumnDescription = "授权状态")]
    public XyConsentStatusEnum Status { get; set; } = XyConsentStatusEnum.GuardianPending;
}
