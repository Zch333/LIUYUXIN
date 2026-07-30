namespace Admin.NET.Application;

/// <summary>
/// 批量导入操作结果输出 DTO。
/// 返回本次导入的批次信息、成功/失败数量和详细行记录。
/// </summary>
public class XyAccountImportOutput
{
    /// <summary>导入批次 Id</summary>
    public long BatchId { get; set; }
    /// <summary>批次号（以 XYB 开头）</summary>
    public string BatchNo { get; set; }
    /// <summary>导入总行数</summary>
    public int TotalCount { get; set; }
    /// <summary>成功创建数</summary>
    public int SuccessCount { get; set; }
    /// <summary>失败数</summary>
    public int FailedCount { get; set; }
    /// <summary>成功创建的账号列表（含初始密码）</summary>
    public List<XyAccountProvisionOutput> SuccessRows { get; set; } = new();
    /// <summary>导入失败的账号列表（含失败原因）</summary>
    public List<XyAccountImportFailureOutput> FailedRows { get; set; } = new();
}
