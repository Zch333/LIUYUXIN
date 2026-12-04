/**
 * 心忆轻训 API 模块化统一出口（Single Source of Truth）。
 * =======================================================
 * 按 DDD 限界上下文（Bounded Context）拆分至 modules/ 目录，
 * 所有前端调用方统一从本入口按模块导入（禁止扁平聚合，防止跨上下文重名覆盖）：
 * - clientApi      → 学生端（C 端训练 + 量表 + 通知）
 * - adminApi       → 系统管理端（学校/班级/账号/任务/量表管理）
 * - teacherApi     → 教师端（班级驾驶舱 + 学情监控 + 转介）
 * - researchApi    → 科研端（RCT 随机化 + 数据锁库 + 导出 + HRV）
 * - complianceApi  → 合规端（数据请求审批 + 审计日志 + 知情同意）
 * - operationApi   → 运营端（仪表板 + 留存 + 徽章）
 */

export { clientApi } from './modules/client';
export { adminApi } from './modules/admin';
export { teacherApi } from './modules/teacher';
export { researchApi } from './modules/research';
export { complianceApi } from './modules/compliance';
export { operationApi } from './modules/operation';
export type * from './types';
export { XyPermission, type XyPermissionCode } from './permissions';
