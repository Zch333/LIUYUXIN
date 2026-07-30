namespace Admin.NET.Application;

/// <summary>
/// 批量导入失败的账号行输出 DTO。
/// 每条记录表示一个导入失败的账号及其失败原因。
/// </summary>
public class XyAccountImportFailureOutput
{
    /// <summary>Excel 或列表中的行号，方便用户定位</summary>
    public int RowNo { get; set; }
    /// <summary>失败的登录账号名</summary>
    public string Account { get; set; }
    /// <summary>失败的被试编号</summary>
    public string ParticipantNo { get; set; }
    /// <summary>失败原因说明，如"账号已存在""班级不存在"等</summary>
    public string ErrorMessage { get; set; }
}
