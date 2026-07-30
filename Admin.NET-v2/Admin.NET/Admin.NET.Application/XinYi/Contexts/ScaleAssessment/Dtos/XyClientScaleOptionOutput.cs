namespace Admin.NET.Application;

/// <summary>
/// 学生端量表选项输出 DTO。
/// 每个选项包含展示文案、分值和排序信息。
/// 📘 语法：DTO 使用简单属性，不包含业务逻辑。
/// </summary>
public class XyClientScaleOptionOutput
{
    /// <summary>选项 Id</summary>
    public long OptionId { get; set; }
    /// <summary>选项文案（如"完全没有"、"有几天"等）</summary>
    public string OptionText { get; set; }
    /// <summary>选择该选项对应的分值</summary>
    public decimal Score { get; set; }
    /// <summary>选项排序权重</summary>
    public int SortNo { get; set; }
}
