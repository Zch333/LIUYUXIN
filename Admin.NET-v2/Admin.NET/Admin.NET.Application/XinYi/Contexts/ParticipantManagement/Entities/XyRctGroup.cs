using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// RCT 分组定义实体（XyRctGroup）。
/// 定义随机对照试验中的实验组和对照组，包括分配权重、盲态标签和锁定状态。
/// </summary>
/// <remarks>
/// 🧪 业务含义：
/// 在 RCT（Randomized Controlled Trial，随机对照试验）设计中，
/// 被试被随机分配到不同的组别，各组接受不同的干预方案。
/// 
/// 典型的分组设计：
/// - 干预组（Training）：接受工作记忆训练干预
/// - 主动对照组（ActiveControl）：接受中性阅读任务（安慰剂对照）
/// - 空白对照组（WaitlistControl）：等待列表，不接受任何干预
/// 
/// 📘 盲态设计（Blinding）：
/// BlindLabel 是双盲设计中使用的掩码标签，如 "A组"、"B组"，
/// 遮蔽了组的真实功能属性，防止被试和评估者产生预期偏差。
/// 
/// 🔒 锁定机制：
/// IsLocked = true 表示该分组的方案和随机种子已锁定，
/// 锁定后不能再分配新的被试到此组（防止组间样本量被人为操纵）。
/// 
/// 📘 Ratio（分配权重）：
/// 在随机算法中决定各组分配概率的比例。
/// 例如 Ratio=2 表示该组获得双倍的入组概率，
/// 适用于某些需要更多样本量的组别设计。
/// </remarks>
[SugarTable("xy_rct_group", "心忆轻训RCT组别表")]
[SugarIndex("idx_xy_rct_group_proj", nameof(ProjectId), OrderByType.Asc)]
public class XyRctGroup : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 所属的科研项目 Id，外键逻辑关联 xy_project 表。
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 分组业务编码，系统内部标识。
    /// 例如 "Training"（干预组）、"ActiveControl"（主动对照组）、
    /// "WaitlistControl"（空白对照组）。
    /// </summary>
    [SugarColumn(ColumnDescription = "组别编码", Length = 32)]
    public string GroupCode { get; set; }

    /// <summary>
    /// RCT 双盲设计时的盲态掩码标签。
    /// 例如 "A组"、"B组"（遮蔽真实功能属性）。
    /// 在双盲试验中，被试和评估者只知道分组标签，不知道哪个是干预组。
    /// </summary>
    [SugarColumn(ColumnDescription = "盲态标签", Length = 32)]
    public string BlindLabel { get; set; }

    /// <summary>
    /// 随机化分配权重。
    /// 在随机化算法中，该比例决定本组获得入组的概率。
    /// 默认值为 1，即所有组初始权重相同。
    /// 例如干预组 Ratio=2，对照组 Ratio=1，则干预组入组概率为 2/3。
    /// </summary>
    [SugarColumn(ColumnDescription = "分组比例")]
    public int Ratio { get; set; } = 1;

    /// <summary>
    /// 该分组的方案与分配是否已锁定。
    /// 锁定后不能再向此组分配新的被试，防止在实验过程中人为调整分组。
    /// 锁定是单向操作（不可逆），确保随机化的完整性。
    /// </summary>
    public bool IsLocked { get; set; }
}
