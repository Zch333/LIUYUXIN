/**
 * 心忆轻训 API 模块化入口。
 * =========================
 * 按限界上下文（Bounded Context）拆分至 modules/ 目录，
 * 本文件做统一聚合导出，保持前端调用方兼容。
 *
 * 🧠 DDD 拆分策略：
 *   每个 API 模块对应一个 DDD 限界上下文：
 *   - client      → 学生端（C 端训练 + 量表 + 通知）
 *   - admin       → 系统管理端（租户/学校/班级/任务/量表管理）
 *   - teacher     → 教师端（班级驾驶舱 + 学情监控 + 转介）
 *   - research    → 科研端（RCT 随机化 + 数据锁库 + 导出 + HRV）
 *   - compliance  → 合规端（数据请求审批 + 审计日志 + 知情同意）
 *   - operation   → 运营端（仪表板 + 留存 + 徽章）
 *
 * 🔄 向后兼容性：
 *   `xinyiApi` 对象将所有 API 合并为扁平结构，与拆分前行为完全一致。
 *   `compatibilityAliases` 为旧版命名提供别名映射（如 adminGuardianConsentPage
 *   映射到 adminApi.guardianConsentPage）。
 *
 * 📘 TypeScript 语法：
 *   - `export type * from './types'`：重新导出 types.ts 中的所有类型
 *   - `typeof xinyiApi`：获取 xinyiApi 对象的类型，用于类型推断
 *   - 展开运算符 `...obj`：浅拷贝对象的可枚举属性到新对象
 */

import { clientApi } from './modules/client';
import { adminApi } from './modules/admin';
import { teacherApi } from './modules/teacher';
import { researchApi } from './modules/research';
import { complianceApi } from './modules/compliance';
import { operationApi } from './modules/operation';

export { clientApi } from './modules/client';
export { adminApi } from './modules/admin';
export { teacherApi } from './modules/teacher';
export { researchApi } from './modules/research';
export { complianceApi } from './modules/compliance';
export { operationApi } from './modules/operation';
export type * from './types';
export { XyPermission, type XyPermissionCode } from './permissions';

/**
 * 向后兼容别名映射。
 * 项目早期版本中，这些方法直接挂在 xinyiApi 顶层，
 * 拆分到模块后，通过别名保持旧的调用路径仍可用。
 * 新代码应直接使用模块级 api（如 adminApi.guardianConsentPage）。
 */
const compatibilityAliases = {
  adminGuardianConsentPage: adminApi.guardianConsentPage,
  clientToday: clientApi.today,
  complianceAuditPage: complianceApi.auditPage,
  complianceDataRequestPage: complianceApi.dataRequestPage,
  complianceExportPage: complianceApi.exportPage,
  operationDashboard: operationApi.dashboard,
  operationGrowth: operationApi.growth,
  operationRetention: operationApi.retention,
  rctBalanceReport: researchApi.balanceReport,
  rctRandomizationPage: researchApi.randomizationPage,
  researchDataLockPage: researchApi.dataLockPage,
  researchParticipantPage: researchApi.participantPage,
  teacherDashboard: teacherApi.dashboard,
  teacherWeeklyReport: teacherApi.weeklyReport,
};

/**
 * 扁平化兼容对象——将各模块 API 合并为一层。
 * 新代码推荐使用模块级导入（如 `import { clientApi } from '@/api/xinyi'`）
 * 而非从 xinyiApi 访问，以获得更好的 Tree-shaking 效果。
 */
export const xinyiApi = {
  ...clientApi,
  ...adminApi,
  ...teacherApi,
  ...researchApi,
  ...complianceApi,
  ...operationApi,
  ...compatibilityAliases,
};

/**
 * XinyiApi 类型——xinyiApi 对象的类型推导结果。
 * 用于需要"某个符合 XinyiApi 形状"的类型约束场景。
 */
export type XinyiApi = typeof xinyiApi;
