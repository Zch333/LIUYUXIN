/**
 * 教师端 API 模块。
 * ================
 * 对应 DDD 限界上下文：教师端（班级驾驶舱）。
 * 教师/班主任查看班级整体学情、关注高危学生、转介处理、周报等。
 *
 * 🧠 职责范围：
 * 1. 教师驾驶舱（班级总览概览）
 * 2. 班级下拉选项（含各班级被试数）
 * 3. 班级详情与风险列表
 * 4. 训练趋势（近日完成率）
 * 5. 重点关注列表（高风险/不活跃学生）
 * 6. 风险干预记录
 * 7. 转介管理（转介心理老师/医院）
 * 8. 自动复测提醒
 * 9. 周报
 *
 * ⚠️ 非诊断化红线：
 *   "风险列表"中的"风险"是指"训练数据异常"（如长期不活跃、量表分数波动大），
 *   并非临床诊断。教师端文案需避免"焦虑症患者""病人"等临床术语。
 *
 * 📘 TypeScript 语法：
 *   `days?: number` 默认参数（default=7）是 TypeScript 在函数签名中提供的语法糖。
 *   编译后变为 ES5 兼容的 `days === undefined ? 7 : days` 模式。
 *   即使调用方传了 undefined，也会触发默认值（与解构默认值行为一致）。
 */

import { http } from './base';
import type {
	XinyiId,
	XinyiPageQuery,
	XinyiPageResult,
	XinyiRecord,
	XinyiTeacherAttentionRow,
	XinyiTeacherClassOption,
	XinyiTeacherDashboard,
	XinyiTeacherReferral,
	XinyiTeacherWeeklyReport,
} from '../types';

export const teacherApi = {
	/* ---- 驾驶舱 ---- */

	/** 教师驾驶舱总览（班级数、学生数、今日完成率等） GET /api/xinyi/teacher/dashboard */
	dashboard: () => http.get<XinyiTeacherDashboard>('/api/xinyi/teacher/dashboard'),

	/* ---- 班级管理 ---- */

	/** 获取教师所辖班级下拉列表（含各班级人数） GET /api/xinyi/teacher/class/options */
	classOptions: () => http.get<XinyiTeacherClassOption[]>('/api/xinyi/teacher/class/options'),
	/** 班级概况（训练完成率、参与度等） GET /api/xinyi/teacher/class/:id/summary */
	classSummary: (id: XinyiId) => http.get<XinyiRecord>(`/api/xinyi/teacher/class/${id}/summary`),
	/** 班级风险列表（需关注的学生） GET /api/xinyi/teacher/class/:id/risk-list */
	classRiskList: (id: XinyiId) => http.get<XinyiRecord[]>(`/api/xinyi/teacher/class/${id}/risk-list`),
	/** 班级训练趋势（默认近 7 天完成率逐日数据） GET /api/xinyi/teacher/class/:id/training-trend */
	classTrainingTrend: (id: XinyiId, days = 7) => http.get<XinyiRecord[]>(`/api/xinyi/teacher/class/${id}/training-trend`, { days }),
	/** 班级整体焦虑水平热力图（近 N 周匿名聚合分布） GET /api/xinyi/teacher/class/:id/anxiety-heatmap */
	classAnxietyHeatmap: (id: XinyiId, weeks = 4) => http.get<XinyiRecord>(`/api/xinyi/teacher/class/${id}/anxiety-heatmap`, { weeks }),

	/* ---- 学生关注列表 ---- */

	/** 重点关注学生列表（可筛选班级） GET /api/xinyi/teacher/attention-list */
	attentionList: (classId?: XinyiId) => http.get<XinyiTeacherAttentionRow[]>('/api/xinyi/teacher/attention-list', classId ? { classId } : undefined),
	/** 不活跃学生列表（近期未训练） GET /api/xinyi/teacher/inactive-list */
	inactiveList: (classId?: XinyiId) => http.get<XinyiTeacherAttentionRow[]>('/api/xinyi/teacher/inactive-list', classId ? { classId } : undefined),

	/* ---- 风险干预与转介 ---- */

	/** 记录风险处理动作 POST /api/xinyi/teacher/risk/handle */
	handleRisk: (data: XinyiRecord) => http.post<void>('/api/xinyi/teacher/risk/handle', data),
	/** 创建转介记录（转至心理老师/专业机构） POST /api/xinyi/teacher/referral/create */
	createReferral: (data: XinyiRecord) => http.post<void>('/api/xinyi/teacher/referral/create', data),
	/** 分页查询转介记录 POST /api/xinyi/teacher/referral/page */
	referralPage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiTeacherReferral>>('/api/xinyi/teacher/referral/page', data),

	/* ---- 复测提醒与周报 ---- */

	/** 需要自动复测的学生列表（如量表到期） GET /api/xinyi/teacher/recheck-reminders */
	recheckReminders: (days = 7) => http.get<XinyiRecord[]>('/api/xinyi/teacher/recheck-reminders', { days }),
	/** 教师周报（本周训练概况） GET /api/xinyi/teacher/weekly-report */
	weeklyReport: () => http.get<XinyiTeacherWeeklyReport>('/api/xinyi/teacher/weekly-report'),
};
