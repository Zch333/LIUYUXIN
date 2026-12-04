using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 站内消息。Client 端按 UserId 列表/已读；Session 风险通知写入 UserId/Title/Content/IsRead。
/// </summary>
[SugarTable("xy_notification", "心忆轻训通知表")]
[SugarIndex("idx_xy_notif_user_read", nameof(UserId), OrderByType.Asc, nameof(IsRead), OrderByType.Asc)]
public class XyNotification : EntityBaseTenantOrgDel
{
    public long UserId { get; set; }

    [SugarColumn(ColumnDescription = "标题", Length = 256)]
    public string Title { get; set; }

    [SugarColumn(ColumnDescription = "内容", ColumnDataType = "text")]
    public string Content { get; set; }

    public bool IsRead { get; set; }
}
