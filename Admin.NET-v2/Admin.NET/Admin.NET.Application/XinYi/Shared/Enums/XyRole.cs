namespace Admin.NET.Application;

/// <summary>
/// 心忆轻训角色准入策略标记（枚举门面）。
/// 用于 AOP 特性 [XyAuthorize(XyRole.Xxx)] 的声明式角色域表达。
///
/// 🧠 设计意图：本枚举不是一个完整的"角色"定义，而是**角色域（Role Domain）**的抽象标记。
/// 它作为 AOP Attribute 的参数，指示该接口所属的业务角色域，
/// 实际的角色编码映射由 XyResearchAccessPolicy.GetRoleCodes() 统一维护。
///
/// 为什么不用角色编码字符串直接做 AOP 参数？
/// - 编译期类型安全：XyRole.Teacher 在编译期检查，而 "xinyi_teacher" 字符串拼错不会报错
/// - 重构友好：角色编码变更时只需修改 XyResearchAccessPolicy，不修改每个 Controller
/// - 枚举值可用作 Swagger 文档的枚举注释
///
/// 📘 C# 语法：enum 是值类型，默认底层为 int。
/// 枚举值可以用作 Attribute 构造函数的参数（必须是编译期常量）。
/// 枚举值存储在栈上（Boxing/Unboxing 时需要注意性能）。
/// </summary>
public enum XyRole
{
    /// <summary>
    /// 学生/被试域（C 端）。
    /// 映射角色编码：xinyi_student
    /// 对应 BLUE.MD 4.1 的学生角色。
    /// </summary>
    Student = 1,

    /// <summary>
    /// 教师域（B 端教师角色集合）。
    /// 映射角色编码：xinyi_teacher, xinyi_class_advisor, xinyi_psychological_commissioner
    /// 教师、班主任、心理委员统一归入此域。
    /// </summary>
    Teacher = 2,

    /// <summary>
    /// 学校/系统管理员域（管理端）。
    /// 映射角色编码：xinyi_school_admin, xinyi_system_admin
    /// 负责学校、班级、账号的配置管理。
    /// </summary>
    Admin = 3,

    /// <summary>
    /// 科研域（科研端查看权限）。
    /// 映射角色编码：xinyi_project_owner, xinyi_pi, xinyi_data_analyst, xinyi_demo_viewer
    /// 项目负责人、PI、数据分析员共享此域。
    /// </summary>
    Research = 4,

    /// <summary>
    /// 科研管理域（科研端管理权限，高于 Research）。
    /// 映射角色编码：xinyi_project_owner, xinyi_pi
    /// 拥有 RCT 分组修改、数据锁库等管理操作权限。
    /// </summary>
    ResearchManager = 5,

    /// <summary>
    /// 合规域（合规审计端）。
    /// 映射角色编码：xinyi_compliance_officer
    /// 负责数据请求审批、审计日志查阅、伦理合规监督。
    /// </summary>
    Compliance = 6,

    /// <summary>
    /// 运营域（运营管理端）。
    /// 映射角色编码：xinyi_operation_manager
    /// 负责运营看板、留存分析、增长活动管理。
    /// </summary>
    Operation = 7
}
