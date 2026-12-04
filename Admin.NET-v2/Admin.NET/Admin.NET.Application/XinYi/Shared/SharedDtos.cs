namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训通用分页查询参数输入 DTO。
/// 继承自框架的 BasePageInput（包含 Page、PageSize 等基础分页字段），
/// 额外添加业务相关的筛选条件字段。
/// 🧠 业务含义：列表查询 API 统一使用此 DTO 提交分页和过滤条件，
/// 避免每个查询方法各自声明大量参数，保持 API 接口整洁。
/// 📘 语法：所有字段使用 long?（可空 long）和 DateTime?（可空 DateTime），
/// 用 ? 表示可空值类型（Nullable Value Type），不传的字段后端会用 null 判断跳过筛选。
/// C# 中值类型（struct）默认不可空，? 后缀将其包装为 Nullable&lt;T&gt;。
/// </summary>
public class XyPageInput : BasePageInput
{
    /// <summary>单页最大条数：分页接口不是批量导出通道，整表拉取必须走导出审批 + 水印流程。</summary>
    public const int MaxPageSize = 200;

    /// <summary>当前页码，小于 1 时按第 1 页处理。</summary>
    public override int Page
    {
        get => field;
        set => field = Math.Max(1, value);
    } = 1;

    /// <summary>页容量，钳制在 [1, <see cref="MaxPageSize"/>]，防止超大页绕过导出审批或耗尽内存。</summary>
    public override int PageSize
    {
        get => field;
        set => field = Math.Clamp(value, 1, MaxPageSize);
    } = 20;

    /// <summary>研究项目 Id 筛选（可为 null，表示不按项目过滤）</summary>
    public long? ProjectId { get; set; }
    /// <summary>学校 Id 筛选</summary>
    public long? SchoolId { get; set; }
    /// <summary>班级 Id 筛选</summary>
    public long? ClassId { get; set; }
    /// <summary>训练任务 Id 筛选</summary>
    public long? TaskId { get; set; }
    /// <summary>被试档案 Id 筛选</summary>
    public long? ParticipantId { get; set; }
    /// <summary>量表 Id 筛选</summary>
    public long? ScaleId { get; set; }
    /// <summary>状态枚举筛选（0/1/2 等，按各枚举定义）</summary>
    public int? Status { get; set; }
    /// <summary>创建/更新日期范围筛选（起始）</summary>
    public DateTime? StartDate { get; set; }
    /// <summary>创建/更新日期范围筛选（截止）</summary>
    public DateTime? EndDate { get; set; }
}

/// <summary>
/// 通用单 Id 输入 DTO。
/// 继承自框架的 BaseIdInput（含 Id 属性），用于只需要一个 Id 参数的查询/操作。
/// 📘 语法：继承（Inheritance）是面向对象的基本特征，
/// XyIdInput 继承了 BaseIdInput 的所有公开属性（Id），自身无需重复声明。
/// </summary>
public class XyIdInput : BaseIdInput
{
}
