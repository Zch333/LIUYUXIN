namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训 CSV 导出消毒纯函数核心。
// 修复审阅报告 P1-6：CSV Formula Injection（OWASP CSV Injection）。
// 以 = + - @ Tab CR LF 开头的单元格会被 Excel/LibreOffice 当作公式执行，
// 攻击者可经由 ParticipantNo/Feedback 等用户可控字段注入恶意公式。
// ============================================================================

/// <summary>
/// CSV 单元格消毒与转义（确定性纯函数，可单元测试）。
/// 先中和公式注入，再执行标准 CSV quoting，两步顺序不可颠倒。
/// </summary>
public static class XyCsvSanitizer
{
    /// <summary>
    /// 中和电子表格公式注入：危险起始字符前缀单引号。
    /// 单引号迫使 Excel/LibreOffice 将单元格按文本处理。
    /// 可解析为不变文化数值的单元格（如负数 "-0.68"）不中和——
    /// 公式注入风险来自用户可控文本字段，数值本身不会被当公式执行。
    /// </summary>
    public static string NeutralizeFormula(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value[0] is not ('=' or '+' or '-' or '@' or '\t' or '\r' or '\n'))
            return value;

        // 数值单元格豁免："-123.45" 是合法数据而非公式
        if (double.TryParse(value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out _))
            return value;

        return "'" + value;
    }

    /// <summary>
    /// 完整单元格转义：公式中和 + CSV quoting。
    /// </summary>
    public static string Escape(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var neutralized = NeutralizeFormula(value);
        var mustQuote =
            neutralized.Contains(',') ||
            neutralized.Contains('"') ||
            neutralized.Contains('\r') ||
            neutralized.Contains('\n');
        var escaped = neutralized.Replace("\"", "\"\"");
        return mustQuote ? $"\"{escaped}\"" : escaped;
    }
}
