namespace Admin.NET.Application;

/// <summary>开户表单精简关联选项。</summary>
public sealed class XyAccountOptionOutput
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public long? ParentId { get; set; }
}
