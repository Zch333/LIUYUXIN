/**
 * 合规管理端 API 模块。
 * ====================
 * 对应 DDD 限界上下文：合规管理。
 * 处理数据请求审批、数据导出审计、知情同意记录、风险审核、数据锁、审计日志等。
 *
 * 🧠 职责范围：
 * 1. 个人数据请求审批（GDPR/个保法合规）
 * 2. 数据导出审批与下载审计
 * 3. 知情同意记录查询
 * 4. 家长知情同意记录
 * 5. 风险预警审核
 * 6. 数据锁写保护（科研数据完整性）
 * 7. 审计日志查询
 *
 * ⚠️ 合规操作所有关键操作都需要记录审计日志，不可逆的操作需审批流程。
 *
 * 📘 TypeScript 语法：
 *   `responseType: 'blob'` 是 axios 的配置选项，告诉 axios 将响应视为二进制数据。
 *   用于文件下载场景。
 */

import { http } from './base';
import { axiosInstance } from '/@/utils/axios-utils';
import type { XinyiApprovalInput, XinyiExportDownloadInput, XinyiId, XinyiPageQuery, XinyiPageResult, XinyiRecord } from '../types';

/**
 * 将相对路径拼接到完整 URL。
 * 使用 window.__env__ 环境变量中的 VITE_API_URL 作为 base URL，
 * 若不存在则回退到当前页面 origin（同源部署）。
 *
 * 📘 TypeScript 语法：
 *   `window.__env__?.VITE_API_URL` 使用了可选链（Optional Chaining）操作符 `?.`，
 *   如果 window.__env__ 不存在或为 undefined，表达式返回 undefined 而不抛 TypeError。
 *   `||` 是逻辑或运算符：左侧为 falsy（undefined / null / '' / 0）时取右侧。
 */
const toApiUrl = (path: string) => new URL(path, window.__env__?.VITE_API_URL || window.location.origin).href;

export const complianceApi = {
  /* ---- 数据请求审批 ---- */

  /** 分页查询数据请求列表 POST /api/xinyi/compliance/data-request/page */
  dataRequestPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/data-request/page', data),
  /** 审批数据请求（通过/驳回） POST /api/xinyi/compliance/data-request/approve */
  approveDataRequest: (data: XinyiApprovalInput) => http.post<void>('/api/xinyi/compliance/data-request/approve', data),

  /* ---- 数据导出审批与下载 ---- */

  /** 分页查询导出审批列表 POST /api/xinyi/compliance/export/page */
  exportPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/export/page', data),
  /** 审批导出请求 POST /api/xinyi/compliance/export/approve */
  approveExport: (data: XinyiApprovalInput) => http.post<void>('/api/xinyi/compliance/export/approve', data),
  /** 记录导出文件的下载行为（审计溯源） POST /api/xinyi/compliance/download-log */
  logExportDownload: (data: XinyiExportDownloadInput) => http.post<void>('/api/xinyi/compliance/download-log', data),
  /** 获取导出文件下载 URL（用于 a 标签 href 直接下载） */
  exportDownloadUrl: (id: XinyiId) => `/api/xinyi/compliance/export/download/${id}`,
  /** 实际下载导出文件（返回 Blob 二进制流） GET blob 响应 */
  downloadExport: (id: XinyiId) => axiosInstance.get(toApiUrl(`/api/xinyi/compliance/export/download/${id}`), { responseType: 'blob' }),
  /** 分页查询下载日志（谁在何时下载了哪个文件） POST /api/xinyi/compliance/download-log/page */
  downloadLogPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/download-log/page', data),

  /* ---- 审计与合规记录 ---- */

  /** 分页查询审计日志 POST /api/xinyi/compliance/audit/page */
  auditPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/audit/page', data),
  /** 分页查询知情同意签署记录 POST /api/xinyi/compliance/consent/page */
  consentRecordPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/consent/page', data),
  /** 分页查询家长知情同意记录 POST /api/xinyi/compliance/guardian-consent/page */
  guardianConsentPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/guardian-consent/page', data),
  /** 分页查询风险审核记录 POST /api/xinyi/compliance/risk-audit/page */
  riskAuditPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/risk-audit/page', data),

  /* ---- 数据锁（写保护） ---- */

  /** 分页查询数据锁记录 POST /api/xinyi/compliance/data-lock/page */
  dataLockPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/compliance/data-lock/page', data),
};
