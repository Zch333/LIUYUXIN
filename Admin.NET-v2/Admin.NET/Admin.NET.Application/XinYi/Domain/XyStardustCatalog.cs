namespace Admin.NET.Application;

/// <summary>
/// 星尘兑换商品目录与兑换资格校验（Functional Core）。
/// 对应申报书 WP2.2.2：星尘可兑换星球皮肤、头像框及实体文创（如 1000 星尘 = 减压本）。
/// ✅ 纯函数：无 I/O，无副作用；商品 Id 确定性固定，避免跨进程 GetHashCode 漂移。
/// </summary>
public static class XyStardustCatalog
{
    public const string RedeemSourceType = "StardustRedeem";

    public sealed record RewardItem(
        long Id,
        string Code,
        string Name,
        string Category,
        int CostPoints,
        string Description);

    public static readonly IReadOnlyList<RewardItem> Items = new[]
    {
        new RewardItem(1001L, "skin-nebula", "星云漫游皮肤", "星球皮肤", 100, "解锁柔和星云主题配色，陪伴日常专注练习。"),
        new RewardItem(1002L, "frame-constellation", "限定星座头像框", "头像框", 150, "匿名排行专属星座边框，点亮你的探索者身份。"),
        new RewardItem(1003L, "merch-bookmark", "记忆星球文创书签", "实体文创", 300, "心忆轻训定制书签，提交后由心理委员或项目组线下发放。"),
        new RewardItem(1004L, "merch-notebook", "心忆轻训实体减压本", "实体文创", 1000, "申报书专属文创减压笔记本，1000 星尘即可申请兑换。"),
    };

    public static RewardItem? Find(string? code)
        => string.IsNullOrWhiteSpace(code)
            ? null
            : Items.FirstOrDefault(u => string.Equals(u.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    public static RewardItem? FindById(long id)
        => Items.FirstOrDefault(u => u.Id == id);

    /// <summary>
    /// 生成去标识化星球探索者代号（零真实姓名暴露）。
    /// </summary>
    public static string FormatAnonymousExplorerName(int rank)
    {
        string[] prefixes = { "火星探索者", "星云旅人", "轨道守望者", "极光漫步者", "彗星领航员" };
        var safeRank = Math.Max(1, rank);
        return $"{prefixes[(safeRank - 1) % prefixes.Length]} #{safeRank:00}";
    }
}
