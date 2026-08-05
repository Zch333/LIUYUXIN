using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;

namespace Admin.NET.Application;

// ============================================================================
// 心忆轻训导出密钥环（Imperative Shell：读取配置/环境变量，不参与加解密原语）。
// 修复审阅报告 review P1-密钥轮换：
//   XYENC2 文件头无 KeyId，换钥后旧文件无法解密、无法滚动轮换。
//   XYENC3 文件头携带 KeyId，配置侧 Key Ring 支持多钥并存：
//     XinYi:Export:ActiveKeyId   —— 新文件使用的活动密钥 Id
//     XinYi:Export:Keys:{KeyId}  —— 各版本密钥材料（Base64 编码的 32 字节随机密钥）
//   未配置 Keys 节时回退到历史单钥（XinYi:Export:AesKey / 环境变量），KeyId="default"。
//
// 密钥材料硬化（review P1）：Key Ring 条目强制 Base64-32；
// 历史单钥路径保留任意字符串 SHA256 派生仅用于开发兼容，
// 生产环境（IsProduction）遇到非 Base64-32 材料直接启动失败，不静默接受低熵口令。
// ============================================================================

/// <summary>导出密钥材料值对象。</summary>
public sealed record XyExportKeyMaterial(string KeyId, byte[] Key);

/// <summary>心忆导出密钥环解析器。</summary>
public static class XyExportKeyRing
{
    /// <summary>历史单钥路径的兼容 KeyId（XYENC3 文件头中标识该密钥）。</summary>
    public const string LegacyDefaultKeyId = "default";

    /// <summary>Key Ring 配置节路径（XinYi:Export:Keys）。</summary>
    private const string KeyRingConfigurationPath = "XinYi:Export:Keys";

    /// <summary>活动密钥 Id 配置路径（XinYi:Export:ActiveKeyId）。</summary>
    private const string ActiveKeyIdConfigurationPath = "XinYi:Export:ActiveKeyId";

    /// <summary>历史单钥的配置路径（IConfiguration）。</summary>
    private const string LegacyKeyConfigurationPath = "XinYi:Export:AesKey";

    /// <summary>
    /// XYENC1 迁移密钥 Id 配置路径。
    /// Key Ring 轮换模式读取无认证的 XYENC1 时必须显式指定唯一历史密钥。
    /// </summary>
    private const string LegacyV1KeyIdConfigurationPath = "XinYi:Export:LegacyV1KeyId";

    /// <summary>历史单钥的备用环境变量名。</summary>
    private const string LegacyKeyEnvironmentVariable = "XINYI_EXPORT_AES_KEY";

    /// <summary>判定 Key Ring 是否已配置（有任何 Keys 子节即视为启用多钥模式）。</summary>
    private static bool IsKeyRingConfigured()
        => App.Configuration?.GetSection(KeyRingConfigurationPath).GetChildren().Any() == true;

    /// <summary>
    /// 解析新文件加密使用的活动密钥。
    /// Key Ring 模式必须显式配置 ActiveKeyId 且指向存在的条目；单钥模式回退历史配置。
    /// </summary>
    public static XyExportKeyMaterial ResolveActiveKey()
    {
        if (IsKeyRingConfigured())
        {
            var activeKeyId = App.Configuration?[ActiveKeyIdConfigurationPath];
            if (string.IsNullOrWhiteSpace(activeKeyId))
                throw new InvalidOperationException(
                    $"XinYi export key ring is configured but {ActiveKeyIdConfigurationPath} is missing.");
            return new XyExportKeyMaterial(activeKeyId, ResolveRingKey(activeKeyId));
        }

        return new XyExportKeyMaterial(LegacyDefaultKeyId, ResolveLegacyKey());
    }

    /// <summary>
    /// 按文件头 KeyId 解析解密用密钥。未知 KeyId 直接 Fail Fast（绝不回退到其他密钥静默解密）。
    /// </summary>
    public static byte[] ResolveKeyById(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId))
            throw new InvalidOperationException("XinYi export file key id is empty.");

        if (IsKeyRingConfigured())
            return ResolveRingKey(keyId);

        // 单钥兼容模式：只允许 default 标识，防止旧文件头被伪造 KeyId 绕过
        if (!string.Equals(keyId, LegacyDefaultKeyId, StringComparison.Ordinal))
            throw new InvalidOperationException($"XinYi export key id '{keyId}' is not configured.");
        return ResolveLegacyKey();
    }

    /// <summary>
    /// 枚举存量 XYENC2 文件的受控解密候选（审阅报告 review P1-跨轮换兼容）。
    /// XYENC2 文件头无 KeyId，轮换 ActiveKeyId 后旧文件必须用"生成时的密钥"解密：
    /// 依次尝试活动密钥与 Ring 中其余历史密钥，以 GCM 验签成功作为匹配依据。
    /// 候选集合仅来自已配置密钥（数量受控、全部可信），不接受外部输入。
    ///
    /// XYENC1 不得使用此候选集合：AES-CBC/PKCS7 没有认证标签，错误密钥可能产生
    /// 看似合法的填充并返回随机明文。它必须走 ResolveLegacyV1MigrationKey 的单一密钥路径。
    /// </summary>
    public static IReadOnlyList<byte[]> GetDecryptionCandidates()
    {
        if (!IsKeyRingConfigured())
            return [ResolveLegacyKey()];

        var activeKeyId = App.Configuration?[ActiveKeyIdConfigurationPath];
        var candidates = new List<byte[]>();
        // 活动密钥优先（绝大多数存量文件由最近密钥生成）
        if (!string.IsNullOrWhiteSpace(activeKeyId))
            candidates.Add(ResolveRingKey(activeKeyId));
        foreach (var section in App.Configuration!.GetSection(KeyRingConfigurationPath).GetChildren())
        {
            if (string.Equals(section.Key, activeKeyId, StringComparison.Ordinal)) continue;
            candidates.Add(ResolveRingKey(section.Key));
        }

        // 去重（同一材料可能被误配到多个 KeyId）
        return candidates
            .GroupBy(Convert.ToHexString, StringComparer.Ordinal)
            .Select(g => g.First())
            .ToList();
    }

    /// <summary>
    /// 解析 XYENC1 迁移期的唯一解密密钥。
    /// 未启用 Key Ring 时历史单钥没有轮换歧义，沿用旧配置；启用 Key Ring 后必须显式
    /// 配置 LegacyV1KeyId，禁止把未经认证的 CBC 密文交给多密钥遍历。
    /// </summary>
    public static byte[] ResolveLegacyV1MigrationKey()
    {
        if (!IsKeyRingConfigured()) return ResolveLegacyKey();

        var keyId = App.Configuration?[LegacyV1KeyIdConfigurationPath];
        if (string.IsNullOrWhiteSpace(keyId))
            throw new InvalidOperationException(
                $"Legacy XYENC1 reads require an explicit {LegacyV1KeyIdConfigurationPath} when the export key ring is configured.");

        return ResolveRingKey(keyId);
    }

    /// <summary>从 Key Ring 配置节解析指定 KeyId 的密钥（强制 Base64-32）。</summary>
    private static byte[] ResolveRingKey(string keyId)
    {
        var material = App.Configuration?.GetSection(KeyRingConfigurationPath)[keyId];
        if (string.IsNullOrWhiteSpace(material))
            throw new InvalidOperationException($"XinYi export key id '{keyId}' is not configured in {KeyRingConfigurationPath}.");
        if (TryDecodeBase64Key32(material, out var key)) return key;
        // Key Ring 为新增配置面，无历史包袱：拒绝低熵口令材料
        throw new InvalidOperationException(
            $"XinYi export key '{keyId}' must be a Base64-encoded 32-byte random key. Refusing low-entropy key material.");
    }

    /// <summary>
    /// 历史单钥解析：优先 Base64-32 原钥；其余任意字符串按历史行为 SHA256 派生（仅开发兼容）。
    /// 生产环境禁止弱材料，直接启动失败（review P1：SHA256 不提升口令熵）。
    /// </summary>
    private static byte[] ResolveLegacyKey()
    {
        var keyMaterial = App.Configuration?[LegacyKeyConfigurationPath];
        if (string.IsNullOrWhiteSpace(keyMaterial))
            keyMaterial = Environment.GetEnvironmentVariable(LegacyKeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(keyMaterial))
            throw new InvalidOperationException(
                $"XinYi export encryption key is not configured. Set {LegacyKeyConfigurationPath} or {LegacyKeyEnvironmentVariable}.");

        if (TryDecodeBase64Key32(keyMaterial, out var rawKey)) return rawKey;

        if (App.WebHostEnvironment?.IsProduction() == true)
            throw new InvalidOperationException(
                $"XinYi export encryption key must be a Base64-encoded 32-byte random key in Production. Refusing low-entropy key material.");

        // 开发/测试环境历史兼容路径：任意字符串材料 SHA256 派生
        return SHA256.HashData(Encoding.UTF8.GetBytes(keyMaterial));
    }

    /// <summary>尝试按 Base64 解码为恰好 32 字节的密钥材料。</summary>
    private static bool TryDecodeBase64Key32(string material, out byte[] key)
    {
        key = [];
        try
        {
            var decoded = Convert.FromBase64String(material.Trim());
            if (decoded.Length != 32) return false;
            key = decoded;
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
