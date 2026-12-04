using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训知情同意书正式签署记录实体（映射表 xy_consent_record）。
/// </summary>
[SugarTable("xy_consent_record", "心忆轻训知情同意签署记录表")]
[SugarIndex("idx_xy_consent_part_tpl", nameof(ParticipantId), OrderByType.Asc, nameof(TemplateId), OrderByType.Asc)]
public class XyConsentRecord : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "被试Id")]
    public long ParticipantId { get; set; }

    [SugarColumn(ColumnDescription = "模板Id")]
    public long TemplateId { get; set; }

    [SugarColumn(ColumnDescription = "模板版本", Length = 32)]
    [MaxLength(32)]
    public string TemplateVersion { get; set; }

    [SugarColumn(ColumnDescription = "签署状态")]
    public XyConsentStatusEnum Status { get; set; } = XyConsentStatusEnum.Signed;

    [SugarColumn(ColumnDescription = "签署时间")]
    public DateTime SignedTime { get; set; } = DateTime.Now;

    [SugarColumn(ColumnDescription = "签署指纹", Length = 128)]
    [MaxLength(128)]
    public string SignatureHash { get; set; }
}
