using System.Security.Cryptography;
using System.Text;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训导出伪匿名化纯函数核心。
// 修复审阅报告 P1-7：无密钥 SHA-256 截断（64 bit、输入空间可枚举）
// → 带秘密密钥的 HMAC-SHA256，输出 128 bit。
//
// 威胁模型：无密钥哈希下，拿到导出文件的人可枚举 projectId/participantId
// 重算哈希建立映射表；HMAC 引入服务端秘密后，枚举攻击在不知道密钥时不可行。
// ============================================================================

/// <summary>
/// 导出伪匿名标识计算（确定性纯函数，可单元测试）。
/// 同一 (key, scope, projectId, entityId) 输入永远得到同一输出，
/// 保证科研纵向关联的稳定性；不知道密钥则无法逆向枚举。
/// </summary>
public static class XyPseudonym
{
    /// <summary>伪匿名标识输出长度（十六进制字符数，对应 128 bit）。</summary>
    public const int KeyLength = 32;

    /// <summary>
    /// 计算 HMAC-SHA256 伪匿名 Key。
    /// </summary>
    /// <param name="key">伪匿名专用子密钥（由主密钥 HKDF 派生，与文件加密密钥分离）</param>
    /// <param name="scope">作用域，如 "participant" / "session" / "trial"</param>
    /// <param name="projectId">科研项目 Id</param>
    /// <param name="entityId">实体 Id</param>
    /// <returns>32 位小写十六进制标识（128 bit）</returns>
    public static string Compute(byte[] key, string scope, long projectId, long entityId)
    {
        var raw = $"{scope}:{projectId}:{entityId}";
        var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash)[..KeyLength].ToLowerInvariant();
    }

    /// <summary>
    /// 计算审计水印 HMAC-SHA256（导出清单完整性证明）。
    /// 替代原有无密钥 SHA256 水印：攻击者即使修改内容也无法重算合法水印。
    /// </summary>
    /// <param name="key">审计水印专用子密钥（与文件加密密钥分离）</param>
    /// <param name="content">待签名内容（CSV 明文）</param>
    /// <returns>64 位小写十六进制签名（完整 256 bit）</returns>
    public static string ComputeWatermark(byte[] key, string content)
    {
        var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
