using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训知情同意模板实体（映射表 xy_consent_template）。
/// </summary>
[SugarTable("xy_consent_template", "心忆轻训知情同意模板表")]
public class XyConsentTemplate : EntityBaseTenantOrgDel
{
    [SugarColumn(ColumnDescription = "模板标题", Length = 128)]
    [Required, MaxLength(128)]
    public string Title { get; set; }

    [SugarColumn(ColumnDescription = "版本号", Length = 32)]
    [Required, MaxLength(32)]
    public string Version { get; set; }

    [SugarColumn(ColumnDescription = "正文内容", ColumnDataType = "text")]
    [Required]
    public string Content { get; set; }

    [SugarColumn(ColumnDescription = "是否启用")]
    public bool IsEnabled { get; set; } = true;
}
