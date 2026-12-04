/**
 * 科研管理端 API 模块。
 * ====================
 * 对应 DDD 限界上下文：科研管理（RCT 中台）。
 * 科研人员管理 RCT 项目、分组、随机化、数据锁库、原始数据导出、HRV 数据等。
 *
 * 🧠 职责范围：
 * 1. 科研项目管理（CRUD + 归档）
 * 2. 项目成员管理
 * 3. 被试查询与状态更新
 * 4. RCT 分组定义与随机化（含种子+分层变量）
 * 5. RCT 随机化记录查询与平衡报告
 * 6. 原始训练数据查询（Session + Trial 级）
 * 7. 量表作答数据查询
 * 8. 数据完整性校验与数据锁库
 * 9. 数据导出申请与下载审计
 * 10. HRV 心率变异性数据录入与查询
 *
 * ⚠️ 研究数据导出必须经过合规审批流程，每次下载记录审计日志。
 *
 * 📘 TypeScript 语法：
 *   JSDoc 注释（格式为 `斜杠 两个星号 ... 星号 斜杠`）可在 VSCode 中显示为方法说明。
 *   泛型 http.get 指定返回类型，XinyiRecord = Record 表示一个动态键值对象
 *   （后端返回的复杂结构，前端不定义具体类型）。
 */

import { http, resolveApiUrl } from './base';
import { axiosInstance } from '/@/utils/axios-utils';
import type {
	XinyiControlContent,
	XinyiId,
	XinyiPageQuery,
	XinyiPageResult,
	XinyiProject,
	XinyiProjectMember,
	XinyiRctGroup,
	XinyiRctRandomizeInput,
	XinyiRecord,
	XinyiResearchDataIntegrity,
	XinyiResearchScaleAnswer,
	XinyiResearchScaleResponse,
} from '../types';

export const researchApi = {
	/* ---- 科研项目管理 ---- */

	/** 分页查询项目列表 POST /api/xinyi/research/project/page */
	projectPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiProject>>('/api/xinyi/research/project/page', data),
	/** 新增科研项目 POST /api/xinyi/research/project */
	addProject: (data: XinyiProject) => http.post<XinyiId>('/api/xinyi/research/project', data),
	/** 更新科研项目 PUT /api/xinyi/research/project */
	updateProject: (data: XinyiProject) => http.put<void>('/api/xinyi/research/project', data),
	/** 归档项目（软删除/不可编辑） POST /api/xinyi/research/project/archive */
	archiveProject: (id: XinyiId) => http.post<void>('/api/xinyi/research/project/archive', { id }),

	/* ---- 项目成员管理 ---- */

	/** 获取项目成员列表 GET /api/xinyi/research/project/member/list */
	projectMemberList: (projectId: XinyiId) => http.get<XinyiProjectMember[]>('/api/xinyi/research/project/member/list', { projectId }),
	/** 新增/更新项目成员 POST /api/xinyi/research/project/member */
	saveProjectMember: (data: XinyiProjectMember) => http.post<XinyiId>('/api/xinyi/research/project/member', data),
	/** 删除项目成员 DELETE /api/xinyi/research/project/member/:id */
	deleteProjectMember: (id: XinyiId) => http.delete(`/api/xinyi/research/project/member/${id}`),

	/* ---- 被试管理 ---- */

	/** 分页查询被试列表（科研视角） POST /api/xinyi/research/participant/page */
	participantPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/participant/page', data),
	/** 更新被试状态（入组/退出/完成等） POST /api/xinyi/research/participant/status */
	updateParticipantStatus: (data: XinyiRecord) => http.post<void>('/api/xinyi/research/participant/status', data),

	/* ---- RCT 分组与随机化 ---- */

	/** 获取项目 RCT 分组列表 GET /api/xinyi/research/rct/group/list */
	rctGroupList: (projectId: XinyiId) => http.get<XinyiRctGroup[]>('/api/xinyi/research/rct/group/list', { projectId }),
	/** 新增/更新 RCT 分组 POST /api/xinyi/research/rct/group */
	saveRctGroup: (data: XinyiRctGroup) => http.post<XinyiId>('/api/xinyi/research/rct/group', data),
	/** 删除 RCT 分组 DELETE /api/xinyi/research/rct/group/:id */
	deleteRctGroup: (id: XinyiId) => http.delete(`/api/xinyi/research/rct/group/${id}`),
	/** 分页查询随机化记录 POST /api/xinyi/research/rct/randomization/page */
	randomizationPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/rct/randomization/page', data),
	/** 获取分组平衡报告（评估随机化均衡性） GET /api/xinyi/research/rct/balance-report */
	balanceReport: (projectId: XinyiId) => http.get<XinyiRecord>('/api/xinyi/research/rct/balance-report', { projectId }),
	/**
	 * 执行随机化分配 POST /api/xinyi/research/rct/randomize
	 * 使用指定种子和分层变量，保证随机化可复现。
	 */
	randomize: (data: XinyiRctRandomizeInput) => http.post<XinyiRecord>('/api/xinyi/research/rct/randomize', data),
	/** 锁定 RCT 分组（锁定后不可再分配新被试） POST /api/xinyi/research/rct/lock */
	lockRct: (id: XinyiId) => http.post<void>('/api/xinyi/research/rct/lock', { id }),

	/* ---- 训练原始数据查询 ---- */

	/** 分页查询训练 Session 记录 POST /api/xinyi/research/training/session/page */
	sessionPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/training/session/page', data),
	/** 获取某个 Session 的所有 Trial 数据 GET /api/xinyi/research/training/session/:id/trials */
	trials: (id: XinyiId) => http.get<XinyiRecord[]>(`/api/xinyi/research/training/session/${id}/trials`),

	/* ---- 量表作答数据 ---- */

	/** 分页查询量表作答记录 POST /api/xinyi/research/scale/response/page */
	scaleResponsePage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiResearchScaleResponse>>('/api/xinyi/research/scale/response/page', data),
	/** 获取某次量表作答的题目答案详情 GET /api/xinyi/research/scale/response/:id/answers */
	scaleAnswers: (id: XinyiId) => http.get<XinyiResearchScaleAnswer[]>(`/api/xinyi/research/scale/response/${id}/answers`),

	/* ---- 数据完整性与锁库 ---- */

	/** 数据完整性校验（检查缺失/异常数据） GET /api/xinyi/research/data-integrity */
	dataIntegrity: (projectId: XinyiId) => http.get<XinyiResearchDataIntegrity>('/api/xinyi/research/data-integrity', { projectId }),
	/** 锁定数据（锁库后原始数据不可修改） POST /api/xinyi/research/data-lock */
	dataLock: (data: XinyiRecord) => http.post<XinyiRecord>('/api/xinyi/research/data-lock', data),
	/** 分页查询数据锁记录 POST /api/xinyi/research/data-lock/page */
	dataLockPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/data-lock/page', data),
	/**
	 * 释放数据锁 POST /api/xinyi/research/data-lock/release
	 * ⚠️ 解锁需要审批并记录原因。
	 */
	releaseDataLock: (data: XinyiRecord) => http.post<void>('/api/xinyi/research/data-lock/release', data),

	/* ---- 数据导出 ---- */

	/** 提交导出申请 POST /api/xinyi/research/export/apply */
	exportApply: (data: XinyiRecord) => http.post<void>('/api/xinyi/research/export/apply', data),
	/** 分页查询导出记录 POST /api/xinyi/research/export/page */
	exportPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/export/page', data),
	// 审阅报告 P1-4：独立 export/download-log 写接口已删除——权威下载审计仅由真实下载路径服务端写入。
	/** 获取导出文件下载 URL（用于 a 标签 href 直接下载；审阅报告 FE-03：必须解析到独立 API 域名，前后端分离部署时相对路径会命中前端域名） */
	exportDownloadUrl: (id: XinyiId) => resolveApiUrl(`/api/xinyi/research/export/download/${id}`),
	/** 实际下载导出文件（返回 Blob 二进制流） */
	downloadExport: (id: XinyiId) => axiosInstance.get(resolveApiUrl(`/api/xinyi/research/export/download/${id}`), { responseType: 'blob' }),

	/* ---- HRV 心率变异性数据 ---- */

	/** HRV 手工录入（G2 阶段使用心率带手动录入数据） POST /api/xinyi/research/hrv/manual-entry */
	enterHrvManually: (data: XinyiRecord) => http.post<XinyiId>('/api/xinyi/research/hrv/manual-entry', data),
	/** 分页查询 HRV 记录 POST /api/xinyi/research/hrv/page */
	hrvPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiRecord>>('/api/xinyi/research/hrv/page', data),
	/** 分页查询主动对照组阅读内容 */
	controlContentPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiControlContent>>('/api/xinyi/research/content/page', data),
	/** 新增或更新主动对照组阅读内容 */
	saveControlContent: (data: XinyiControlContent) => http.post<XinyiId>('/api/xinyi/research/content', data),
};
