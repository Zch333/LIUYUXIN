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
 *   `xinyiApi` 对象将所有 API 合并为扁平结构（已废弃，见下方 @deprecated）。
 *   `compatibilityAliases` 为旧版命名提供别名映射（如 adminGuardianConsentPage
 *   映射到 adminApi.guardianConsentPage）。
 *
 * �️ 重名防线（审阅报告 FE-05）：
 *   扁平聚合"后展开覆盖先展开"会让同名方法静默错调其他上下文的端点。
 *   mergeApiModules 对**新增**重名直接 Fail Fast 抛错（模块加载期即失败，
 *   等效构建期防线；另有 scripts/check-xinyi-api-keys.mjs 在 pnpm build 前静态扫描）。
 *   拆分时已存在的 9 组遗留重名冻结在 legacyFlatKeyCollisions 白名单中，
 *   保持历史 last-wins 行为不变；新代码一律使用模块级 API。
 *
 * �📘 TypeScript 语法：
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
 * 模块化拆分时已存在的遗留重名键（审阅报告 FE-05 白名单）。
 *
 * 🧠 这些键在扁平对象上本就含义不明（如 dashboard 同时存在于 teacher/operation），
 * 为不破坏存量行为保持"后展开覆盖先展开"（last-wins）；
 * 正确的访问方式是模块级 API 或上方显式别名。
 * ⚠️ 该集合只许收缩（随扁平对象退役而清空），禁止新增条目；
 *    scripts/check-xinyi-api-keys.mjs 会从本文件提取本集合做构建期校验，保持单一事实源。
 */
const legacyFlatKeyCollisions = new Set([
  'ranking', // clientApi（学生排行榜）与 operationApi（运营排行榜）
  'participantPage', // adminApi（被试管理）与 researchApi（科研被试视角）
  'guardianConsentPage', // adminApi（监护人授权管理）与 complianceApi（合规查询）
  'auditPage', // adminApi（操作审计）与 complianceApi（合规审计）
  'dashboard', // teacherApi（班级驾驶舱）与 operationApi（运营仪表板）
  'exportPage', // researchApi（导出申请记录）与 complianceApi（导出审批）
  'exportDownloadUrl', // researchApi 与 complianceApi（通道隔离后路径不同）
  'downloadExport', // researchApi 与 complianceApi（同上）
  'dataLockPage', // researchApi（锁库记录）与 complianceApi（合规数据锁）
]);

type ApiModule = Record<string, unknown>;

/**
 * 聚合各模块 API 为扁平兼容对象，并对重名键设防（审阅报告 FE-05）。
 *
 * 🧠 防线语义：
 * - 命中 legacyFlatKeyCollisions 的遗留重名：保持 last-wins（不改存量行为）；
 * - 任何**新增**重名：立即抛错（Fail Fast），迫使调用方改用模块级 API——
 *   静默覆盖会让前端调错限界上下文端点（本仓库已发生 admin/audit 实例）。
 *
 * @param modules - 按展开顺序排列的模块清单（后者覆盖前者的顺序语义保持不变）
 * @returns 扁平聚合对象
 */
const mergeApiModules = (modules: Array<{ name: string; api: ApiModule }>): ApiModule => {
  const merged: ApiModule = {};
  const owners = new Map<string, string>();

  for (const module of modules) {
    for (const [key, value] of Object.entries(module.api)) {
      const previousOwner = owners.get(key);
      if (previousOwner && !legacyFlatKeyCollisions.has(key)) {
        throw new Error(
          `[XinYi] Duplicate flat API key "${key}" in "${previousOwner}" and "${module.name}". ` +
            'Silent overwrite would misroute calls across bounded contexts; use module-level APIs instead.',
        );
      }
      owners.set(key, module.name);
      merged[key] = value;
    }
  }

  return merged;
};

/**
 * 扁平化兼容对象——将各模块 API 合并为一层。
 *
 * @deprecated 审阅报告 FE-05：扁平聚合存在重名静默覆盖语义，仅作存量兼容。
 * 新代码必须使用模块级导入（如 `import { clientApi } from '/@/api/xinyi'`），
 * 以获得明确的所有权与更好的 Tree-shaking 效果。
 *
 * 📘 类型说明：返回值标注为各模块类型的交叉类型（&）。
 * TS 对交叉类型的函数调用按"声明在前者优先"解析签名，
 * 因此交叉顺序与 mergeApiModules 的展开顺序相反（让运行时的 last-wins 获胜者排在类型前面），
 * 与历史逐层展开的类型推断行为保持一致（已经最小用例验证）。
 */
export const xinyiApi = mergeApiModules([
  { name: 'clientApi', api: clientApi },
  { name: 'adminApi', api: adminApi },
  { name: 'teacherApi', api: teacherApi },
  { name: 'researchApi', api: researchApi },
  { name: 'complianceApi', api: complianceApi },
  { name: 'operationApi', api: operationApi },
  { name: 'compatibilityAliases', api: compatibilityAliases },
]) as typeof compatibilityAliases &
  typeof operationApi &
  typeof complianceApi &
  typeof researchApi &
  typeof teacherApi &
  typeof adminApi &
  typeof clientApi;

/**
 * XinyiApi 类型——xinyiApi 对象的类型推导结果。
 * 用于需要"某个符合 XinyiApi 形状"的类型约束场景。
 */
export type XinyiApi = typeof xinyiApi;
