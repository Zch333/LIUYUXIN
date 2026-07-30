using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 被试已获得的勋章记录。
/// </summary>
[SugarTable("xy_user_badge", "心忆轻训用户勋章表")]
public class XyUserBadge : EntityBaseTenantOrgDel
{
    public long ParticipantId { get; set; }
    public long BadgeId { get; set; }
    public DateTime EarnedTime { get; set; } = DateTime.Now;
}
