/**
 * 系统管理端 API 模块。
 * ====================
 * 对应 DDD 限界上下文：系统管理端。
 * 管理员维护学校、班级、账号、任务、量表、刺激材料、风险规则等基础数据。
 *
 * 🧠 职责范围：
 * 1. 学校/班级 CRUD
 * 2. 学生账号创建/导入/生命周期管理
 * 3. 训练任务配置管理
 * 4. 量表/题目/选项管理
 * 5. 知情同意模板管理
 * 6. 家长知情同意记录管理
 * 7. 刺激材料管理（情绪词等）
 * 8. 对照组阅读内容管理
 * 9. 风险规则配置
 * 10. 审计日志查询
 *
 * 📘 TypeScript 语法：
 *   - 泛型 `<T>` 标注返回类型，Promise<T> 表示异步操作完成后返回 T 类型
 *   - `XinyiId = LosslessXinyiId | 0`，真实 Int64 主键保持十进制字符串，0 仅作协议哨兵
 *   - `?:` 可选参数，调用方可以不传
 */

import { http } from './base';
import type {
  XinyiAccountCreateInput,
  XinyiAccountFormInit,
  XinyiAccountImportInput,
  XinyiAccountImportResult,
  XinyiAccountReadiness,
  XinyiClass,
  XinyiConsentTemplate,
  XinyiControlContent,
  XinyiGuardianConsent,
  XinyiId,
  XinyiLinkStudentAccountInput,
  XinyiLinkedAccountOutput,
  XinyiPageQuery,
  XinyiPageResult,
  XinyiParticipantLifecycleInput,
  XinyiRecord,
  XinyiRiskRule,
  XinyiScale,
  XinyiScaleOption,
  XinyiScaleQuestion,
  XinyiSchool,
  XinyiStimulus,
  XinyiStudentAccountCandidate,
  XinyiTask,
  XinyiTrainingPlan,
  XinyiUserOption,
} from '../types';

/**
 * adminApi 对象——所有系统管理相关 API 的集合。
 * 每个方法对应一个后端 RESTful 端点。
 *
 * 📘 设计模式观察：
 *   这里使用了"模块化对象字面量"模式（非 class），每个方法是一个箭头函数。
 *   优点：Tree-shaking 友好、this 绑定简单、易于分隔测试。
 */
export const adminApi = {
  /* ---- 用户/组织基础信息 ---- */

  /** 搜索用户选项（用于下拉选择器）GET /api/xinyi/admin/user/options */
  userOptions: (keyword?: string) => http.get<XinyiUserOption[]>('/api/xinyi/admin/user/options', keyword ? { keyword } : undefined),

  /* ---- 学校管理 ---- */

  /** 分页查询学校列表 POST /api/xinyi/admin/school/page */
  schoolPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiSchool>>('/api/xinyi/admin/school/page', data),
  /** 新增/更新学校（id 存在则 PUT 更新，否则 POST 新增） */
  saveSchool: (data: XinyiSchool) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/school', data) : http.post<XinyiId>('/api/xinyi/admin/school', data),
  /** 删除学校 DELETE /api/xinyi/admin/school/:id */
  deleteSchool: (id: XinyiId) => http.delete(`/api/xinyi/admin/school/${id}`),

  /* ---- 班级管理 ---- */

  /** 分页查询班级列表 POST /api/xinyi/admin/class/page */
  classPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiClass>>('/api/xinyi/admin/class/page', data),
  /** 新增/更新班级 */
  saveClass: (data: XinyiClass) =>
    data.id ? http.put<void>('/api/xinyi/admin/class', data) : http.post<XinyiId>('/api/xinyi/admin/class', data),
  /** 删除班级 DELETE /api/xinyi/admin/class/:id */
  deleteClass: (id: XinyiId) => http.delete(`/api/xinyi/admin/class/${id}`),

  /* ---- 账号管理 ---- */

  /** 创建单个学生账号 POST /api/xinyi/admin/account/create */
  createAccount: (data: XinyiAccountCreateInput) => http.post<XinyiRecord>('/api/xinyi/admin/account/create', data),
  /** 开户表单选项与系统就绪状态 GET /api/xinyi/admin/account/form-init */
  accountFormInit: () => http.get<XinyiAccountFormInit>('/api/xinyi/admin/account/form-init'),
  /** 候选学生账号分页 POST /api/xinyi/admin/account/candidate/page */
  candidateAccountPage: (data: XinyiPageQuery) =>
    http.post<XinyiPageResult<XinyiStudentAccountCandidate>>('/api/xinyi/admin/account/candidate/page', data),
  /** 将候选系统账号显式关联为心忆被试 POST /api/xinyi/admin/account/link */
  linkAccount: (data: XinyiLinkStudentAccountInput) =>
    http.post<XinyiLinkedAccountOutput>('/api/xinyi/admin/account/link', data),
  /** 查询系统或指定被试的开户就绪状态 GET /api/xinyi/admin/account/readiness */
  accountReadiness: (participantId?: XinyiId) =>
    http.get<XinyiAccountReadiness>('/api/xinyi/admin/account/readiness', participantId ? { participantId } : undefined),
  /** Excel 批量导入学生账号 POST /api/xinyi/admin/account/import */
  importAccounts: (data: XinyiAccountImportInput) => http.post<XinyiAccountImportResult>('/api/xinyi/admin/account/import', data),
  /** 批量重置密码 POST /api/xinyi/admin/account/reset-password */
  resetAccountPassword: (data: XinyiParticipantLifecycleInput) => http.post<XinyiRecord[]>('/api/xinyi/admin/account/reset-password', data),
  /** 批量启用账号 POST /api/xinyi/admin/account/enable */
  enableAccounts: (data: XinyiParticipantLifecycleInput) => http.post<void>('/api/xinyi/admin/account/enable', data),
  /** 批量停用账号 POST /api/xinyi/admin/account/disable */
  disableAccounts: (data: XinyiParticipantLifecycleInput) => http.post<void>('/api/xinyi/admin/account/disable', data),
  /** 分页查询被试列表 POST /api/xinyi/admin/participant/page */
  participantPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/admin/participant/page', data),

  /* ---- 训练任务管理 ---- */

  /** 分页查询任务配置 POST /api/xinyi/admin/task/page */
  taskPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiTask>>('/api/xinyi/admin/task/page', data),
  /** 新增/更新任务配置 */
  saveTask: (data: XinyiTask) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/task', data) : http.post<XinyiId>('/api/xinyi/admin/task', data),
  /** 删除任务配置 DELETE /api/xinyi/admin/task/:id */
  deleteTask: (id: XinyiId) => http.delete(`/api/xinyi/admin/task/${id}`),

  /* ---- 训练计划管理 ---- */

  /** 分页查询训练计划 POST /api/xinyi/admin/training-plan/page */
  trainingPlanPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiTrainingPlan>>('/api/xinyi/admin/training-plan/page', data),
  /** 新增/更新训练计划 */
  saveTrainingPlan: (data: XinyiTrainingPlan) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/training-plan', data) : http.post<XinyiId>('/api/xinyi/admin/training-plan', data),
  /** 删除训练计划 DELETE /api/xinyi/admin/training-plan/:id */
  deleteTrainingPlan: (id: XinyiId) => http.delete(`/api/xinyi/admin/training-plan/${id}`),

  /* ---- 量表管理 ---- */

  /** 分页查询量表模板 POST /api/xinyi/admin/scale/page */
  scalePage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiScale>>('/api/xinyi/admin/scale/page', data),
  /** 新增/更新量表模板 */
  saveScale: (data: XinyiScale) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/scale', data) : http.post<XinyiId>('/api/xinyi/admin/scale', data),
  /** 删除量表模板 DELETE /api/xinyi/admin/scale/:id */
  deleteScale: (id: XinyiId) => http.delete(`/api/xinyi/admin/scale/${id}`),
  /** 获取量表的所有题目列表 GET /api/xinyi/admin/scale/:scaleId/question/list */
  scaleQuestionList: (scaleId: XinyiId) => http.get<XinyiScaleQuestion[]>(`/api/xinyi/admin/scale/${scaleId}/question/list`),
  /** 新增/更新量表题目 POST /api/xinyi/admin/scale/question */
  saveScaleQuestion: (data: XinyiScaleQuestion) => http.post<XinyiId>('/api/xinyi/admin/scale/question', data),
  /** 删除量表题目 DELETE /api/xinyi/admin/scale/question/:id */
  deleteScaleQuestion: (id: XinyiId) => http.delete(`/api/xinyi/admin/scale/question/${id}`),
  /** 获取题目的选项列表 GET /api/xinyi/admin/scale/question/:questionId/option/list */
  scaleOptionList: (questionId: XinyiId) =>
    http.get<XinyiScaleOption[]>(`/api/xinyi/admin/scale/question/${questionId}/option/list`),
  /** 新增/更新题目选项 POST /api/xinyi/admin/scale/option */
  saveScaleOption: (data: XinyiScaleOption) => http.post<XinyiId>('/api/xinyi/admin/scale/option', data),
  /** 删除题目选项 DELETE /api/xinyi/admin/scale/option/:id */
  deleteScaleOption: (id: XinyiId) => http.delete(`/api/xinyi/admin/scale/option/${id}`),

  /* ---- 知情同意管理 ---- */

  /** 分页查询知情同意模板 POST /api/xinyi/admin/consent-template/page */
  consentTemplatePage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiConsentTemplate>>('/api/xinyi/admin/consent-template/page', data),
  /** 获取知情同意模板详情 GET /api/xinyi/admin/consent-template/:id */
  consentTemplateDetail: (id: XinyiId) => http.get<XinyiConsentTemplate>(`/api/xinyi/admin/consent-template/${id}`),
  /** 新增/更新知情同意模板 */
  saveConsentTemplate: (data: XinyiConsentTemplate) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/consent-template', data) : http.post<XinyiId>('/api/xinyi/admin/consent-template', data),
  /** 删除知情同意模板 DELETE /api/xinyi/admin/consent-template/:id */
  deleteConsentTemplate: (id: XinyiId) => http.delete(`/api/xinyi/admin/consent-template/${id}`),
  /** 分页查询家长知情同意记录 POST /api/xinyi/admin/guardian-consent/page */
  guardianConsentPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiGuardianConsent>>('/api/xinyi/admin/guardian-consent/page', data),
  /** 获取家长知情同意详情 GET /api/xinyi/admin/guardian-consent/:id */
  guardianConsentDetail: (id: XinyiId) => http.get<XinyiGuardianConsent>(`/api/xinyi/admin/guardian-consent/${id}`),
  /** 新增/更新家长知情同意记录 */
  saveGuardianConsent: (data: XinyiGuardianConsent) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/guardian-consent', data) : http.post<XinyiId>('/api/xinyi/admin/guardian-consent', data),
  /** 删除家长知情同意记录 DELETE /api/xinyi/admin/guardian-consent/:id */
  deleteGuardianConsent: (id: XinyiId) => http.delete(`/api/xinyi/admin/guardian-consent/${id}`),

  /* ---- 刺激材料管理 ---- */

  /** 分页查询刺激材料 POST /api/xinyi/admin/stimulus/page */
  stimulusPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiStimulus>>('/api/xinyi/admin/stimulus/page', data),
  /** 新增/更新刺激材料 */
  saveStimulus: (data: XinyiStimulus) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/stimulus', data) : http.post<XinyiId>('/api/xinyi/admin/stimulus', data),
  /** 删除刺激材料 DELETE /api/xinyi/admin/stimulus/:id */
  deleteStimulus: (id: XinyiId) => http.delete(`/api/xinyi/admin/stimulus/${id}`),

  /* ---- 对照组阅读内容管理 ---- */

  /** 分页查询对照组阅读内容 POST /api/xinyi/admin/content/page */
  controlContentPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiControlContent>>('/api/xinyi/admin/content/page', data),
  /** 新增/更新对照组阅读内容 */
  saveControlContent: (data: XinyiControlContent) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/content', data) : http.post<XinyiId>('/api/xinyi/admin/content', data),
  /** 删除对照组阅读内容 DELETE /api/xinyi/admin/content/:id */
  deleteControlContent: (id: XinyiId) => http.delete(`/api/xinyi/admin/content/${id}`),

  /* ---- 风险规则管理 ---- */

  /** 分页查询风险规则 POST /api/xinyi/admin/risk-rule/page */
  riskRulePage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRiskRule>>('/api/xinyi/admin/risk-rule/page', data),
  /** 新增/更新风险规则 */
  saveRiskRule: (data: XinyiRiskRule) =>
    data.id ? http.put<XinyiId>('/api/xinyi/admin/risk-rule', data) : http.post<XinyiId>('/api/xinyi/admin/risk-rule', data),
  /** 删除风险规则 DELETE /api/xinyi/admin/risk-rule/:id */
  deleteRiskRule: (id: XinyiId) => http.delete(`/api/xinyi/admin/risk-rule/${id}`),

  /* ---- 审计日志 ---- */

  /** 分页查询审计日志 POST /api/xinyi/admin/audit/page */
  auditPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/admin/audit/page', data),
};
