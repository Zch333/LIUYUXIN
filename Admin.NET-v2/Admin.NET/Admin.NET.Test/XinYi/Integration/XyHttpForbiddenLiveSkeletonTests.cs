using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Admin.NET.Core;
using Xunit;

namespace Admin.NET.Test.XinYi.Integration;

/// <summary>
/// 真 HTTP 403 回归（默认 Skip）。
/// <para>
/// 启用：
/// <c>XINYI_HTTP_IT=1</c> + <c>XINYI_API_BASE=http://localhost:5005</c>
/// 可选 <c>XINYI_STUDENT_TOKEN</c> / <c>XINYI_TEACHER_TOKEN</c> / <c>XINYI_TEST_PASSWORD</c>
/// </para>
/// <para>
/// 路由以 <c>Web/src/api/xinyi/modules/*.ts</c> 为准：
/// POST /api/xinyi/research/project/page、POST /api/xinyi/admin/school/page、GET /api/xinyi/client/me。
/// 登录：POST /api/sysAuth/login，密码经 SM2 公钥加密（与前端 account.vue 一致）。
/// 试点库若开启验证码，请将 sysconfig.sys_captcha 置 False 或提供有效 captcha（Live 默认 code 空 + 关验证码）。
/// </para>
/// </summary>
public class XyHttpForbiddenLiveSkeletonTests
{
    /// <summary>与 Web.Entry Configuration/App.json Cryptogram.PublicKey、前端 VITE_SM_PUBLIC_KEY 对齐。</summary>
    private const string DefaultSm2PublicKey =
        "0484C7466D950E120E5ECE5DD85D0C90EAA85081A3A2BD7C57AE6DC822EFCCBD66620C67B0103FC8DD280E36C3B282977B722AAEC3C56518EDCEBAFB72C5A05312";

    private static bool LiveEnabled =>
        string.Equals(Environment.GetEnvironmentVariable("XINYI_HTTP_IT"), "1", StringComparison.Ordinal);

    private static string? ApiBase => Environment.GetEnvironmentVariable("XINYI_API_BASE")?.TrimEnd('/');

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public async Task Student_Token_Cannot_Call_Research_ProjectPage()
    {
        Assert.SkipUnless(LiveEnabled && !string.IsNullOrWhiteSpace(ApiBase),
            "Set XINYI_HTTP_IT=1 and XINYI_API_BASE=http://localhost:5005");

        using var client = CreateClient();
        var token = await ResolveTokenAsync(client, "XINYI_STUDENT_TOKEN", "xinyi_student_ready");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PostAsJsonAsync(
            "/api/xinyi/research/project/page",
            new { page = 1, pageSize = 10 },
            TestContext.Current.CancellationToken);

        AssertDenied(response);
    }

    [Fact]
    public async Task Student_Token_Cannot_Call_Admin_SchoolPage()
    {
        Assert.SkipUnless(LiveEnabled && !string.IsNullOrWhiteSpace(ApiBase),
            "Set XINYI_HTTP_IT=1 and XINYI_API_BASE=http://localhost:5005");

        using var client = CreateClient();
        var token = await ResolveTokenAsync(client, "XINYI_STUDENT_TOKEN", "xinyi_student_ready");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PostAsJsonAsync(
            "/api/xinyi/admin/school/page",
            new { page = 1, pageSize = 10 },
            TestContext.Current.CancellationToken);

        AssertDenied(response);
    }

    [Fact]
    public async Task Teacher_Token_Cannot_Call_Client_Me()
    {
        Assert.SkipUnless(LiveEnabled && !string.IsNullOrWhiteSpace(ApiBase),
            "Set XINYI_HTTP_IT=1 and XINYI_API_BASE=http://localhost:5005");

        using var client = CreateClient();
        var token = await ResolveTokenAsync(client, "XINYI_TEACHER_TOKEN", "xinyi_teacher");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync(
            "/api/xinyi/client/me",
            TestContext.Current.CancellationToken);

        AssertDenied(response);
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { BaseAddress = new Uri(ApiBase!), Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    /// <summary>
    /// Furion 常把业务拒绝包成 200+code 或 400/401/403；接受「非成功业务」即可。
    /// </summary>
    private static void AssertDenied(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
            return;

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            Assert.Fail($"Endpoint not found ({response.RequestMessage?.RequestUri}). Check Furion route.");
        }

        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (response.IsSuccessStatusCode)
        {
            var looksDenied =
                body.Contains("无心忆轻训接口访问权限", StringComparison.Ordinal)
                || body.Contains("没有权限", StringComparison.Ordinal)
                || body.Contains("\"code\":401", StringComparison.OrdinalIgnoreCase)
                || body.Contains("\"code\":403", StringComparison.OrdinalIgnoreCase)
                || body.Contains("\"type\":401", StringComparison.OrdinalIgnoreCase)
                || body.Contains("\"type\":403", StringComparison.OrdinalIgnoreCase)
                || body.Contains("\"success\":false", StringComparison.OrdinalIgnoreCase);

            Assert.True(looksDenied,
                $"Expected denied response, got {(int)response.StatusCode}: {Truncate(body, 500)}");
            return;
        }

        Assert.True((int)response.StatusCode is >= 400 and < 500,
            $"Unexpected status {(int)response.StatusCode}: {Truncate(body, 300)}");
    }

    private static async Task<string> ResolveTokenAsync(HttpClient client, string tokenEnv, string account)
    {
        var preset = Environment.GetEnvironmentVariable(tokenEnv);
        if (!string.IsNullOrWhiteSpace(preset)) return preset.Trim();

        var passwordPlain = Environment.GetEnvironmentVariable("XINYI_TEST_PASSWORD") ?? "Admin.NET++010101";
        var publicKey = Environment.GetEnvironmentVariable("XINYI_SM2_PUBLIC_KEY") ?? DefaultSm2PublicKey;
        // 与前端 sm2.doEncrypt(..., cipherMode=1) / 服务端 CryptogramUtil.SM2Decrypt 对齐
        var passwordCipher = GMUtil.SM2Encrypt(publicKey, passwordPlain);

        using var res = await client.PostAsJsonAsync(
            "/api/sysAuth/login",
            new
            {
                account,
                password = passwordCipher,
                code = "",
                codeId = 0
            },
            TestContext.Current.CancellationToken);

        var json = await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(json);
        if (TryFindToken(doc.RootElement, out var token) && !string.IsNullOrWhiteSpace(token))
            return token!;

        throw new InvalidOperationException(
            $"Login failed for {account}. status={(int)res.StatusCode} body={Truncate(json, 400)}. " +
            $"If captcha is on, set sysconfig.sys_captcha=False on pilot DB or provide {tokenEnv}.");
    }

    private static bool TryFindToken(JsonElement el, out string? token)
    {
        token = null;
        if (el.ValueKind != JsonValueKind.Object) return false;
        foreach (var p in el.EnumerateObject())
        {
            if ((p.Name.Equals("accessToken", StringComparison.OrdinalIgnoreCase)
                 || p.Name.Equals("token", StringComparison.OrdinalIgnoreCase))
                && p.Value.ValueKind == JsonValueKind.String)
            {
                token = p.Value.GetString();
                return !string.IsNullOrWhiteSpace(token);
            }

            if (TryFindToken(p.Value, out token)) return true;
        }

        return false;
    }

    private static string Truncate(string s, int n) =>
        string.IsNullOrEmpty(s) ? "" : s.Length <= n ? s : s[..n] + "...";
}
