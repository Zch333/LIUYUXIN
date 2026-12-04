using SqlSugar;

namespace Admin.NET.Application;

/// <summary>
/// 随机分组记录实体（XyRandomizationRecord）。
/// 记录每次 RCT 随机化操作的完整证据链，包括算法信息、分层变量和随机种子。
/// </summary>
/// <remarks>
/// 🧪 科研完整性要求：
/// 根据 CONSORT（临床试验报告统一标准）要求，RCT 的随机化过程必须
/// 可追溯、可复现。XyRandomizationRecord 保留了每次随机化的完整上下文：
/// 
/// - RandomSeed：伪随机数种子，可用于重新生成相同的随机序列
/// - StratifyJson：分层变量快照，记录了随机化时使用的分层协变量
/// - ParticipantId + GroupId：记录哪个被试被分配到了哪个组
/// 
/// 📘 继承 EntityBaseTenantOrgDel：
/// 提供逻辑删除功能，但随机化记录原则上不应逻辑删除（科研证据）。
/// 
/// 🔒 防篡改设计：
/// 随机化记录一经创建不可修改。如果分组信息有误，应记录审计日志
/// 并创建新的记录进行修正，原始记录仍需保留。
/// </remarks>
[SugarTable("xy_randomization_record", "心忆轻训随机分组记录表")]
[SugarIndex("uk_xy_rand_proj_part", nameof(ProjectId), OrderByType.Asc, nameof(ParticipantId), OrderByType.Asc, true)]
public class XyRandomizationRecord : EntityBaseTenantOrgDel
{
    /// <summary>
    /// 关联的研究项目 Id。
    /// </summary>
    public long ProjectId { get; set; }

    /// <summary>
    /// 被随机化分组的被试档案 Id。
    /// </summary>
    public long ParticipantId { get; set; }

    /// <summary>
    /// 最终随机分配结果对应的 RCT 组别 Id。
    /// 关联到 XyRctGroup 表，确定该被试属于哪个实验组。
    /// </summary>
    public long GroupId { get; set; }

    /// <summary>
    /// 本次随机化使用的伪随机数种子快照。
    /// 保存种子的目的是确保随机化过程可复现，
    /// 在审计或数据验证时可以重新运行算法验证分组结果。
    /// </summary>
    [SugarColumn(ColumnDescription = "随机种子", Length = 64)]
    public string RandomSeed { get; set; }

    /// <summary>
    /// 决定随机分组时使用的分层协变量快照。
    /// 以 JSON 格式存储，如 {"gender":"Male", "ageRange":"12-14"}。
    /// 分层随机化（Stratified Randomization）用于保障实验组和对照组的
    /// 基线均衡，减少混淆变量对干预效果的影响。
    /// </summary>
    [SugarColumn(ColumnDescription = "分层变量JSON", ColumnDataType = "text", IsNullable = true)]
    public string StratifyJson { get; set; }
}
