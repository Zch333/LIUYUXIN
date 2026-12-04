namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训数据脱敏保护器静态工具类。
///
/// 隐私合规背景：
/// 根据《个人信息保护法》和"最小必要"原则，敏感个人信息（如姓名、被试编号、IP 地址）
/// 在日志、导出报表和查询结果中必须进行脱敏处理（Data Masking），
/// 确保即使数据被非授权访问，敏感信息也不直接暴露。
///
/// 脱敏策略：
///   - 被试编码 / 哈希凭证：保留头 2 位 + ****** + 尾 4 位（如 "ab******1234"）
///   - 中文姓名：保留首尾字，中间用 * 替代（如 "李***三"）
///   - IP 地址：C 类网段隐藏后两段（如 "192.168.*.*"）
///   - JSON 摘要：超过 64 字符截断加 "..."
///
/// ✅ 纯函数：无副作用，输入相同则输出相同，可单元测试。
/// </summary>
public static class XyDataMasker
{
    /// <summary>
    /// 对唯一被试编号或哈希指纹凭证进行星号脱敏。
    /// 保留头 2 位和尾 4 位，中间用 6 个星号填充。
    /// 如果文本长度 &lt;= 4 位，直接返回 "****"（全部掩码）。
    /// 使用 C# 范围运算符（Range Operator `..`）和末尾索引（`^`）进行字符串切片：
    ///   - text[..headLength] 等价于 text.Substring(0, headLength)
    ///   - text[^tailLength..] 等价于 text.Substring(text.Length - tailLength)
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="value">待脱敏的编码字符串（如被试编号、哈希特征码）</param>
    /// <returns>脱敏后的字符串</returns>
    public static string MaskCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        if (text.Length <= 4) return "****";
        var headLength = Math.Min(2, text.Length);  // 至少保留前 2 位
        var tailLength = Math.Min(4, text.Length - headLength);  // 至少保留后 4 位
        return $"{text[..headLength]}******{text[^tailLength..]}";
    }

    /// <summary>
    /// 对自然人真实姓名或监护人姓名进行遮蔽。
    /// 规则：
    ///   - 1 字姓名 → "*"
    ///   - 2 字姓名 → "张*"（保留姓）
    ///   - 3+ 字姓名 → "李***三"（保留首尾，中间用 * 填充）
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="value">待脱敏的中文姓名</param>
    /// <returns>脱敏后的姓名</returns>
    public static string MaskName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        if (text.Length == 1) return "*";
        if (text.Length == 2) return $"{text[0]}*";
        // new string('*', count)：
        // 这是 string 类的构造函数重载，创建一个由指定数量的指定 Unicode 字符组成的新字符串
        return $"{text[0]}{new string('*', text.Length - 2)}{text[^1]}";
    }

    /// <summary>
    /// 对网络 IPv4 地址进行 C 类网段级脱敏。
    /// 形如 192.168.1.120 → 192.168.*.*
    /// 非 IPv4 格式直接返回 "****" 保证不泄露。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="value">原始 IPv4 地址字符串</param>
    /// <returns>脱敏后的 IP 地址</returns>
    public static string MaskIp(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var parts = value.Split('.');
        if (parts.Length == 4) return $"{parts[0]}.{parts[1]}.*.*";
        return "****";
    }

    /// <summary>
    /// 截取冗长 JSON 数据的摘要描述。
    /// 超过 64 字符时截断并追加 "..."
    /// 防止在列表页或日志中展示过多内部 JSON 数据。
    /// ✅ 纯函数。
    /// </summary>
    /// <param name="value">原始 JSON 字符串</param>
    /// <returns>摘要字符串（最多 64 字符 + "..."）</returns>
    public static string JsonSummary(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var text = value.Trim();
        return text.Length <= 64 ? text : $"{text[..64]}...";
    }
}
