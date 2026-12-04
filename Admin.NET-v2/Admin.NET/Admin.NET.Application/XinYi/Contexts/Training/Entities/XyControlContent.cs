using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训主动对照组阅读物内容实体（XyControlContent）。
/// 为非实验干预组（主动对照组）提供的匹配负荷量但非干预性质的轻度阅读短文。
/// 🧠 业务含义：在 RTC 实验设计中，主动对照组需要接受与实验组等时长的"假训练"以控制安慰剂效应。
/// 对照组被试阅读中性科普短文（如天文、历史）而非进行工作记忆训练。
/// 📘 语法：继承 EntityBaseTenantOrgDel 获得 Id、租户隔离、组织归属、软删除能力。
/// </summary>
[SugarTable("xy_control_content", "心忆轻训主动对照内容表")]
[SugarIndex("idx_xy_control_proj_enabled", nameof(ProjectId), OrderByType.Asc, nameof(IsEnabled), OrderByType.Asc)]
public class XyControlContent : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 挂载的对照科研项目 Id。
    /// 🧠 业务含义：不同研究项目可以配置不同的对照阅读内容，满足多层实验设计需求。
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 对照阅读物标题，如"小行星的发现历史"。
    /// 🧠 业务含义：标题应使用中性、科普性内容，避免情绪唤醒或与训练主题相关的内容。
    /// </summary>
    [SugarColumn(ColumnDescription = "标题", Length = 128)]
    public string Title { get; set; }

    /// <summary>
    /// 用于前端展示渲染的富文本或纯文本短文内容。
    /// 🧠 业务含义：内容应与认知训练无关（如科普、自然、历史），控制组的阅读时长与实验组的训练时长匹配。
    /// </summary>
    [SugarColumn(ColumnDescription = "内容", ColumnDataType = "text")]
    public string Content { get; set; }

    /// <summary>
    /// 是否对外启用可读。
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}