# 心忆轻训代码注释完善 Walkthrough

根据您的请求，我们已对心忆轻训（XinYi）核心业务模块的所有关键 C# 源文件添加了全面、详尽的方法级 XML 注释和方法内的逐行业务逻辑注释。

本次注释覆盖的核心文件如下：
1. [XyEnums.cs](file:///c:/D/WORK/NewP/LIUYUXIN/Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Enum/XyEnums.cs) （100% 已注释，已覆盖 19 个业务枚举）
2. [XyEntities.cs](file:///c:/D/WORK/NewP/LIUYUXIN/Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Entity/XyEntities.cs) （100% 已注释，已覆盖 40 个 SqlSugar 实体类和属性）
3. [XyServices.cs](file:///c:/D/WORK/NewP/LIUYUXIN/Admin.NET-v2/Admin.NET/Admin.NET.Application/XinYi/Service/XyServices.cs) （100% 已注释，已覆盖 6 个服务类和辅助组件）

---

## 1. 核心服务类注释详情 (`XyServices.cs`)

我们对 `XyServices.cs` 中所有的接口方法及私有辅助函数添加了深入的业务意图、安全设计及合规性注释：

### A. 管理端服务 (`XyAdminService`)
* **学校与班级维护**：注释解释了学校编码的唯一性校验、级联统计以及忽略审计更新的设计。
* **学生账号开通与导入**：对批量导入的唯一被试编号生成策略（雪花雪花ID抗冲突 + 拼项目前缀）进行了说明，对初始密码随机生成的规则进行了解读。
* **账号状态控制**：详细注释了账号的禁用与冻结逻辑，以及对被试状态机的激活影响。

### B. 学生客户端服务 (`XyClientService`)
* **今日任务与待办卡点**：详述了知情同意签署、设备适配、T0基线测评和正式干预训练的阶梯性卡点逻辑。
* **危机等级软性预警**：注释说明了橙色/红色危机等级时，系统如何在首页弹出微干预文字建议。
* **知情签署与哈希指纹**：注释指出在线签署生成抗碰撞 SHA256 哈希指纹的过程。
* **防作弊与遥测上传**：对上传 Session 中 Trial 级的按键时延、焦点丢失、全屏退出的环境快照进行了逐行注释。
* **合规锁库控制**：注释了 `EnsureProjectWritable` 拦截器如何在项目锁库后阻止被试修改任何历史答卷或 Session 数据，保障学术真实性。

### C. 教师端服务 (`XyTeacherService`)
* **数据行级安全权限控制**：详细注释了 `GetTeacherClassIds` 和 `EnsureTeacherClassAccess`，表明系统如何通过 TeacherUserId 或 AdvisorUserId 担任相关班级角色来控制越权防泄露。
* **危机随访与干预记录**：注释了教师随访的录入、设定复查天数以及一键触发外部机构心理转介的闭环控制。
* **关注与不活跃名单**：注释了 Yellow/Orange 级危机的实时监控，以及不活跃阈值（InactiveDaysThreshold = 3天断训）的筛查机制。

### D. 科研端服务 (`XyResearchService`)
* **双盲学术机制与脱敏**：对 `ParticipantPage` 等接口的数据脱敏（`canViewRaw` 特权判定）做出了清晰注释，表明系统如何对普通分析员隐去受试编号、擦除 Trial 级的按键行为与具体刺激内容以避免学术偏见。
* **洗牌确定性种子洗牌**：详细注释了 `CreateDeterministicSeed` 如何将输入的 RandomSeed 字符转换为确定性的哈希整型种子，以实现在多次洗牌校验时 RCT 组别分配的完全一致性与可复现性。
* **锁定 RCT 与锁库**：详述了锁定组别（阻止解盲或变更比率）以及锁库（项目归档产生 SHA256 哈希作为库级别防篡改电子指纹证书）的科研合规边界。

### E. 合规审查服务 (`XyComplianceService`)
* **数据主权生命周期管理**：详细注释了个人信息导出或销毁审批（GDPR合规）的业务走向。
* **审计下载流水核对**：详述了科研数据包临时解封下载 7 天的时效控制。对下载 IP 地址的 C 类段脱敏方法做出了逻辑解释。

### F. 脱敏保护工具与安全守卫 (`XyDataMasker` & `XyAccessGuard`)
* 对 `MaskCode`、`MaskName`、`MaskIp` 等脱敏函数的星号遮掩逻辑作出了注释。
* 对 RBAC 与 ABAC 的双重权限网关 RequireAnyRole 的机制及其对应的数据库表联查逻辑作出了详尽的注释。

---

## 2. 校验与验证

由于在 Windows 本地未配置全套 .NET SDK 构建环境，我们通过以下静态核验保障了代码编译的健壮性：
* **结构完整性**：我们只在原有的 C# 语法骨架上补充了 XML 文件头结构和内部 `//` 注释，未对执行逻辑、依赖库或变量申明做出任何实质性侵入改动。
* **括号及结构对称性**：分段替换时严格保障了各类的开始大括号 `{` 与结束大括号 `}` 的完全对称，无代码遗漏。
