
using System.ComponentModel;
using System.Text.Json;
using Admin.NET.Core.Service;
using Furion.FriendlyException;

namespace Admin.NET.Application;

/// <summary>
/// 管理端 - 被试学生账号生命周期管理服务（ParticipantAppService）。
/// 提供学生账号创建、批量导入、密码重置、启用/禁用及被试档案分页查询功能。
/// </summary>
/// <remarks>
/// 👤 业务职责：
/// 1. 单个创建学生账号（CreateStudentAccount）
/// 2. 批量导入学生账号（ImportStudentAccounts）
/// 3. 批量密码重置（ResetStudentPasswords）
/// 4. 批量启用/禁用账号（EnableStudentAccounts / DisableStudentAccounts）
/// 5. 被试信息分页查询（ParticipantPage）
/// 
/// 🔐 权限要求：
/// 仅允许具有管理员角色（XyRole.Admin）的用户访问。
/// 导入账号时按角色 Code（xinyi_student）动态解析角色 Id，避免种子 Id 硬编码断裂。
/// 
/// 📘 SysUserService 说明：
/// _sysUserService 是 Admin.NET 核心框架提供的系统用户管理服务，
/// 负责底层 SysUser 表的密码哈希、角色绑定等操作。
/// </remarks>
[ApiDescriptionSettings("心忆轻训管理端", Name = "XyAdmin", Order = 100)]
[Route("api/xinyi/admin")]
[Authorize]
[XyAuthorize(XyRole.Admin)]
public class ParticipantAppService : IDynamicApiController, ITransient
{
    /// <summary>被试学生档案实体仓储</summary>
    private readonly SqlSugarRepository<XyParticipant> _participantRep;
    /// <summary>导入账号批次记录仓储</summary>
    private readonly SqlSugarRepository<XyAccountBatch> _accountBatchRep;
    /// <summary>系统用户仓储，用于管理底层的登录名及加密凭证</summary>
    private readonly SqlSugarRepository<SysUser> _sysUserRep;
    /// <summary>Admin.NET 核心框架的用户管理服务，处理账号创建、密码哈希等</summary>
    private readonly SysUserService _sysUserService;
    /// <summary>操作安全审计日志仓储</summary>
    private readonly XyAuditWriter _auditWriter;
    /// <summary>当前操作人上下文管理器，提供当前登录用户信息</summary>
    private readonly UserManager _userManager;
    private readonly StudentAccountProvisioningService _provisioning;
    private readonly StudentAccountReadinessService _readiness;

    /// <summary>
    /// 构造函数 —— 由 Furion DI 容器注入所有依赖。
    /// </summary>
    public ParticipantAppService(
        SqlSugarRepository<XyParticipant> participantRep,
        SqlSugarRepository<XyAccountBatch> accountBatchRep,
        SqlSugarRepository<SysUser> sysUserRep,
        SysUserService sysUserService,
        XyAuditWriter auditWriter,
        UserManager userManager,
        StudentAccountProvisioningService provisioning,
        StudentAccountReadinessService readiness)
    {
        _participantRep = participantRep;
        _accountBatchRep = accountBatchRep;
        _sysUserRep = sysUserRep;
        _sysUserService = sysUserService;
        _auditWriter = auditWriter;
        _userManager = userManager;
        _provisioning = provisioning;
        _readiness = readiness;
    }

    /// <summary>
    /// 单个创建学生账号并开通对应的被试档案。
    /// 创建时自动生成系统用户（SysUser）和被试档案（XyParticipant），
    /// 并绑定学生角色。未成年被试的监护人授权状态默认为 GuardianPending。
    /// </summary>
    /// <param name="input">包含账号名、姓名、关联项目与班级等信息</param>
    /// <returns>自动生成的账号密码凭证及被试编号</returns>
    [HttpPost("account/create"), DisplayName("心忆轻训创建学生账号")]
    public async Task<XyAccountProvisionOutput> CreateStudentAccount(CreateXyStudentAccountInput input)
    {
        return await _provisioning.CreateNewAccount(input, 1);
    }

    [HttpGet("account/form-init"), DisplayName("心忆轻训开户表单初始化")]
    public Task<XyAccountFormInitOutput> AccountFormInit() => _provisioning.GetFormInit();

    [HttpPost("account/candidate/page"), DisplayName("心忆轻训候选学生账号分页")]
    public Task<SqlSugarPagedList<XyStudentAccountCandidateOutput>> CandidateAccountPage(XyPageInput input) =>
        _provisioning.CandidatePage(input);

    [HttpPost("account/link"), DisplayName("心忆轻训关联候选学生账号")]
    public Task<XyLinkedAccountOutput> LinkStudentAccount(LinkXyStudentAccountInput input) =>
        _provisioning.LinkExistingAccount(input);

    [HttpGet("account/readiness"), DisplayName("心忆轻训开户就绪检查")]
    public Task<XyAccountReadinessOutput> AccountReadiness(long? participantId = null) =>
        _readiness.Check(participantId);

    /// <summary>
    /// 批量导入学生账号并自动开通被试档案。
    /// 支持局部失败（如单行格式校验或编号重复），不会因单行失败阻断整个批次。
    /// 汇总结果后返回给前端展示成功/失败明细。
    /// </summary>
    /// <param name="input">包含要批量导入的行数据集合</param>
    /// <returns>导入的批次流水号，以及成功和失败的名单详情</returns>
    [HttpPost("account/import"), DisplayName("心忆轻训批量导入学生账号")]
    public async Task<XyAccountImportOutput> ImportStudentAccounts(XyStudentAccountImportInput input)
    {
        // 输入校验：导入行不能为空
        if (input?.Rows == null || input.Rows.Count == 0) throw Oops.Oh("导入行不能为空");

        // 前置元数据校验：收集全部行级错误后一次性返回
        // 避免半批入库后才发现结构问题（如必填字段缺失、格式错误等）
        var precheckFailures = ValidateImportRows(input.Rows);
        if (precheckFailures.Count > 0)
        {
            // 存在前置校验失败：直接返回错误列表，不执行任何入库操作
            return new XyAccountImportOutput
            {
                BatchNo = string.Empty,
                TotalCount = input.Rows.Count,
                SuccessCount = 0,
                FailedCount = precheckFailures.Count,
                FailedRows = precheckFailures
            };
        }

        // 构造批次号：XYB（XinYi Batch）前缀 + 时间戳 + 三位随机数
        // 时间戳格式 yyyyMMddHHmmss 保证了同一秒内的导入可按时间先后排列
        // 三位随机数防止同一秒内并发导入产生重复批次号
        var batchNo = $"XYB{DateTime.Now:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
        var output = new XyAccountImportOutput
        {
            BatchNo = batchNo,
            TotalCount = input.Rows.Count
        };

        // 逐行迭代尝试创建账号，捕捉异常记录到失败列表
        // Select((value, index) => ...)：带索引的 LINQ 投影，用于跟踪行号
        // 单行失败不影响其他行的处理（局部失败设计）
        foreach (var row in input.Rows.Select((value, index) => new { Value = value, Index = index }))
        {
            // 行号优先使用输入的 RowNo，否则使用索引 + 1
            var rowNo = row.Value.RowNo > 0 ? row.Value.RowNo : row.Index + 1;
            try
            {
                // 调用账号开通服务创建账号和被试档案
                var provision = await _provisioning.CreateNewAccount(ToCreateInput(row.Value), rowNo);
                output.SuccessRows.Add(provision);
            }
            catch (Exception ex)
            {
                // 单行失败不影响其他行的处理：记录失败原因，继续处理下一行
                output.FailedRows.Add(new XyAccountImportFailureOutput
                {
                    RowNo = rowNo,
                    Account = row.Value.Account,
                    ParticipantNo = row.Value.ParticipantNo,
                    ErrorMessage = ex.Message
                });
            }
        }

        // 统计成功和失败数量
        output.SuccessCount = output.SuccessRows.Count;
        output.FailedCount = output.FailedRows.Count;
        // 取第一行的项目 ID 和学校 ID 作为批次元数据（假设同一批次属于同一项目/学校）
        var firstRow = input.Rows.First();

        // 记录本次导入的批次信息到 xy_account_batch 表
        // 批次表用于追溯每次导入的元数据和结果统计
        var batch = await _accountBatchRep.AsInsertable(new XyAccountBatch
        {
            BatchNo = batchNo,
            ProjectId = firstRow.ProjectId,
            SchoolId = firstRow.SchoolId,
            TotalCount = output.TotalCount,
            SuccessCount = output.SuccessCount,
            FailedCount = output.FailedCount,
            OrgId = _userManager.OrgId,
            TenantId = _userManager.TenantId
        }).ExecuteReturnEntityAsync();
        output.BatchId = batch.Id;

        // 写入批量导入审计日志：记录成功/失败数量和失败明细（合规要求）
        await _auditWriter.WriteAsync(_userManager.UserId, "AccountImport", null, firstRow.ProjectId, $"批量导入学生账号：成功{output.SuccessCount}，失败{output.FailedCount}",
            new { output.BatchNo, output.TotalCount, output.SuccessCount, output.FailedCount, output.FailedRows });
        return output;
    }

    /// <summary>
    /// 批量重置学生登录密码。
    /// 为密码丢失的学生生成全新的10位去混淆随机密码（剔除 0、O、I、L 等易混淆字符）。
    /// </summary>
    /// <param name="input">需要重置密码的被试档案 Id 集合</param>
    /// <returns>每个被试账号对应的新生成初始密码列表</returns>
    [HttpPost("account/reset-password"), DisplayName("心忆轻训重置学生密码")]
    public async Task<List<XyAccountProvisionOutput>> ResetStudentPasswords(XyAccountLifecycleInput input)
    {
        var participants = await GetLifecycleParticipants(input);
        var outputs = new List<XyAccountProvisionOutput>();

        var userIds = participants.Select(u => u.UserId).Distinct().ToList();
        var userMap = userIds.Count == 0
            ? new Dictionary<long, SysUser>()
            : (await _sysUserRep.AsQueryable().Where(u => userIds.Contains(u.Id)).ToListAsync())
                .ToDictionary(u => u.Id);

        var auditEvents = new List<XyAuditEvent>(participants.Count);
        foreach (var participant in participants)
        {
            if (participant.UserId <= 0 || participant.Status == XyParticipantStatusEnum.Withdrawn)
                throw Oops.Oh($"被试{participant.ParticipantNo}已退出或已匿名化，不能重置密码");
            if (!userMap.TryGetValue(participant.UserId, out var user))
                throw Oops.Oh($"被试{participant.ParticipantNo}关联账号不存在");

            // 调用 Admin.NET 核心服务重置密码，返回新生成的明文密码
            var password = await _sysUserService.ResetPwd(new ResetPwdUserInput { Id = participant.UserId });
            outputs.Add(StudentAccountProvisioningService.ToProvisionOutput(0, user.Account, user.RealName, participant.UserId, participant, password, "PasswordReset"));

            auditEvents.Add(XyAuditWriter.CreateEvent(_userManager.UserId, "AccountResetPassword", participant.Id, participant.ProjectId, $"重置学生密码：{user.Account}/{participant.ParticipantNo}"));
        }
        if (auditEvents.Count > 0)
            await _participantRep.Context.Insertable(auditEvents).ExecuteCommandAsync();
        return outputs;
    }

    /// <summary>
    /// 批量启用选中的学生账号。
    /// 账号启用后，被试状态从 Frozen 恢复为 PendingConsent 或 PendingBaseline。
    /// </summary>
    /// <param name="input">选中的被试档案 Id 集合</param>
    [HttpPost("account/enable"), DisplayName("心忆轻训启用学生账号")]
    public async Task EnableStudentAccounts(XyAccountLifecycleInput input)
    {
        await SetStudentAccountStatus(input, StatusEnum.Enable);
    }

    /// <summary>
    /// 批量禁用选中的学生账号并冻结其心理轻训状态。
    /// 账号禁用后，被试状态自动切为 Frozen（冻结），无法登录和训练。
    /// </summary>
    /// <param name="input">选中的被试档案 Id 集合</param>
    [HttpPost("account/disable"), DisplayName("心忆轻训禁用学生账号")]
    public async Task DisableStudentAccounts(XyAccountLifecycleInput input)
    {
        await SetStudentAccountStatus(input, StatusEnum.Disable);
    }

    /// <summary>
    /// 分页查询被试档案及登录账号（管理端专用）。
    /// 支持按项目、学校、班级等多维筛选项，以及按账号名/真实姓名关键字搜索。
    /// 返回结果中包含知情签署状态、心理危机风险等级等信息。
    /// </summary>
    /// <param name="input">多维搜索入参</param>
    /// <returns>包含完整信息的被试分页对象</returns>
    [HttpPost("participant/page"), DisplayName("心忆轻训被试分页")]
    public async Task<SqlSugarPagedList<XyParticipantAccountOutput>> ParticipantPage(XyPageInput input)
    {
        // 如果有关键字搜索，先在系统用户表中匹配账号或真实姓名
        List<long> keywordUserIds = null;
        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            keywordUserIds = await _sysUserRep.AsQueryable()
                .Where(u => u.Account.Contains(input.Keyword) || u.RealName.Contains(input.Keyword))
                .Select(u => u.Id)
                .ToListAsync();
        }

        // 📘 SqlSugar 链式查询：
        // WhereIF 条件查询——仅当条件满足时才添加 WHERE 子句
        var page = await _participantRep.AsQueryable()
            .WhereIF(input.ProjectId.HasValue, u => u.ProjectId == input.ProjectId)
            .WhereIF(input.SchoolId.HasValue, u => u.SchoolId == input.SchoolId)
            .WhereIF(input.ClassId.HasValue, u => u.ClassId == input.ClassId)
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), u => u.ParticipantNo.Contains(input.Keyword) || keywordUserIds.Contains(u.UserId))
            .OrderByDescending(u => u.CreateTime)
            .Select(u => new XyParticipantAccountOutput
            {
                Id = u.Id,
                UserId = u.UserId,
                ParticipantNo = u.ParticipantNo,
                ProjectId = u.ProjectId,
                SchoolId = u.SchoolId,
                ClassId = u.ClassId,
                GradeName = u.GradeName,
                Gender = u.Gender,
                AgeRange = u.AgeRange,
                IsMinor = u.IsMinor,
                ConsentStatus = u.ConsentStatus,
                GuardianConsentStatus = u.GuardianConsentStatus,
                RiskLevel = u.RiskLevel,
                Status = u.Status
            })
            .ToPagedListAsync(input.Page, input.PageSize);

        // 批量查询系统用户信息填充账号名和脱敏后的真实姓名
        var userIds = page.Items.Select(u => u.UserId).Distinct().ToList();
        var userMap = userIds.Count == 0
            ? new Dictionary<long, (string Account, string RealName, StatusEnum Status)>()
            : (await _sysUserRep.AsQueryable()
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Account, u.RealName, u.Status })
                    .ToListAsync())
                .ToDictionary(u => u.Id, u => (u.Account, u.RealName, u.Status));

        // 对真实姓名脱敏展示（如"张三"→"张*"），保护隐私
        foreach (var item in page.Items)
        {
            if (!userMap.TryGetValue(item.UserId, out var user)) continue;
            item.Account = user.Account;
            item.RealName = XyDataMasker.MaskName(user.RealName);
            item.AccountStatus = user.Status;
        }

        return page;
    }

    /// <summary>
    /// 将批量导入的原始行数据转化为标准账号注册输入模型的映射方法。
    /// 保持两个 DTO 之间的字段映射关系。
    /// </summary>
    private static CreateXyStudentAccountInput ToCreateInput(XyStudentAccountImportRowInput input)
    {
        return new CreateXyStudentAccountInput
        {
            Account = input.Account,
            RealName = input.RealName,
            Password = input.Password,
            ProjectId = input.ProjectId,
            SchoolId = input.SchoolId,
            ClassId = input.ClassId,
            ParticipantNo = input.ParticipantNo,
            GradeName = input.GradeName,
            Gender = input.Gender,
            AgeRange = input.AgeRange,
            IsMinor = input.IsMinor
        };
    }

    /// <summary>
    /// 批量导入前置校验：账号/姓名/项目/学校/班级必填；失败行一次性汇总返回。
    /// </summary>
    private static List<XyAccountImportFailureOutput> ValidateImportRows(List<XyStudentAccountImportRowInput> rows)
    {
        var failures = new List<XyAccountImportFailureOutput>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var rowNo = row.RowNo > 0 ? row.RowNo : i + 1;
            var messages = new List<string>();
            if (string.IsNullOrWhiteSpace(row.Account)) messages.Add("账号不能为空");
            if (string.IsNullOrWhiteSpace(row.RealName)) messages.Add("姓名不能为空");
            if (row.ProjectId <= 0) messages.Add("项目 ID 必须大于 0");
            if (row.SchoolId <= 0) messages.Add("学校 ID 必须大于 0");
            if (row.ClassId <= 0) messages.Add("班级 ID 必须大于 0");
            if (messages.Count == 0) continue;

            failures.Add(new XyAccountImportFailureOutput
            {
                RowNo = rowNo,
                Account = row.Account,
                ParticipantNo = row.ParticipantNo,
                ErrorMessage = string.Join("；", messages)
            });
        }
        return failures;
    }

    /// <summary>
    /// 查询并检验生命周期变更所需的被试档案。
    /// 确保请求的所有被试 Id 都存在。
    /// </summary>
    private async Task<List<XyParticipant>> GetLifecycleParticipants(XyAccountLifecycleInput input)
    {
        if (input.ParticipantIds.Count == 0) throw Oops.Oh("请选择被试");
        var ids = input.ParticipantIds.Distinct().ToList();
        var participants = await _participantRep.AsQueryable().Where(u => ids.Contains(u.Id)).ToListAsync();
        if (participants.Count != ids.Count) throw Oops.Oh("部分被试不存在");
        return participants;
    }

    /// <summary>
    /// 协同控制系统登录账号状态与被试科研状态。
    /// 账号禁用时被试冻结（Frozen），启用时根据知情同意状态恢复。
    /// </summary>
    /// <remarks>
    /// 🔄 状态恢复逻辑：
    /// 账号从禁用恢复为启用时：
    /// - 如果知情同意已签署 → 回到 PendingBaseline（待基线测评）
    /// - 如果知情同意未签署 → 回到 PendingConsent（待知情同意）
    /// </remarks>
    private async Task SetStudentAccountStatus(XyAccountLifecycleInput input, StatusEnum status)
    {
        var participants = await GetLifecycleParticipants(input);

        // PIPL/终态保护：已退出研究或已匿名化解绑账号的被试严禁再启用/禁用，防止覆盖 Withdrawn 状态或操作 UserId=0
        foreach (var participant in participants)
        {
            if (participant.UserId <= 0 || participant.Status == XyParticipantStatusEnum.Withdrawn)
                throw Oops.Oh($"被试{participant.ParticipantNo}已退出研究或已匿名化，不能变更账号状态");
        }

        // 批量预查 T0 基线完成集：从 Frozen 恢复启用时，若已完成 T0 基线必须恢复到 Training，
        // 避免误退回 PendingBaseline 导致“无法训练又无法重做 T0”的永久死锁。
        HashSet<long> t0CompletedIds = [];
        if (status == StatusEnum.Enable)
        {
            var frozenSignedIds = participants
                .Where(u => u.Status == XyParticipantStatusEnum.Frozen
                    && XyConsentGating.IsConsentPassed(u.ConsentStatus, u.GuardianConsentStatus, u.IsMinor))
                .Select(u => u.Id)
                .ToList();
            if (frozenSignedIds.Count > 0)
            {
                t0CompletedIds = (await _participantRep.Context.Queryable<XyScaleResponse>().ClearFilter()
                    .Where(u => frozenSignedIds.Contains(u.ParticipantId) && u.TimePoint == XyScaleTimePointEnum.T0 && !u.IsDelete)
                    .Select(u => u.ParticipantId)
                    .Distinct()
                    .ToListAsync()).ToHashSet();
            }
        }

        var auditEvents = new List<XyAuditEvent>(participants.Count);
        var action = status == StatusEnum.Enable ? "AccountEnable" : "AccountDisable";
        var verb = status == StatusEnum.Enable ? "启用" : "禁用";

        foreach (var participant in participants)
        {
            await _sysUserService.SetStatus(new UserInput { Id = participant.UserId, Status = status });

            if (status == StatusEnum.Disable)
            {
                participant.Status = XyParticipantStatusEnum.Frozen;
            }
            else if (participant.Status == XyParticipantStatusEnum.Frozen)
            {
                if (!XyConsentGating.IsConsentPassed(participant.ConsentStatus, participant.GuardianConsentStatus, participant.IsMinor))
                    participant.Status = XyParticipantStatusEnum.PendingConsent;
                else if (t0CompletedIds.Contains(participant.Id))
                    participant.Status = XyParticipantStatusEnum.Training;
                else
                    participant.Status = XyParticipantStatusEnum.PendingBaseline;
            }

            auditEvents.Add(XyAuditWriter.CreateEvent(_userManager.UserId, action,
                participant.Id, participant.ProjectId,
                $"{verb}学生账号：{participant.ParticipantNo}"));
        }

        // 批量回写被试状态与审计事件，消除 N+1 逐行更新与写入
        await _participantRep.AsUpdateable(participants).UpdateColumns(u => new { u.Status }).ExecuteCommandAsync();
        await _participantRep.Context.Insertable(auditEvents).ExecuteCommandAsync();
    }




}
