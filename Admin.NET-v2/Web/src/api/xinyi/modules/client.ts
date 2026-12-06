/**
 * 学生端 API 模块（Client / C 端）。
 * ================================
 * 对应 DDD 限界上下文：学生端（参与者端）。
 * 被试登录后执行训练、完成量表、查看成长报告等操作的 API 集合。
 *
 * 🧠 职责范围：
 * 1. 个人信息与今日面板（me, today）
 * 2. 知情同意签署（伦理合规）
 * 3. 设备检查（显示器校准、耳机检测等）
 * 4. 训练会话生命周期（startSession → uploadSession → finishSession）
 * 5. 量表填写（todo, detail, submit）
 * 6. 成长报告与排名
 * 7. 个人数据请求（GDPR 合规）
 * 8. 通知系统
 *
 * 📘 TypeScript 语法：
 *   函数返回类型注解 `() => http.get<XinyiTodayOutput>` 中的 `=>` 不是箭头函数，
 *   而是 TypeScript 的方法签名语法——等同于 `(): Promise<XinyiTodayOutput>`。
 *   对象方法可以省略 `function` 关键字，使用简洁方法语法。
 */

import { http, resolveApiUrl } from './base';
import { axiosInstance } from '/@/utils/axios-utils';
import type { XinyiClientDataRequest } from './client.types';
import type {
	XinyiClientConsent,
	XinyiClientRankingRow,
	XinyiDataRequestInput,
	XinyiId,
	XinyiNotificationPage,
	XinyiPageQuery,
	XinyiRecord,
	XinyiScaleSubmitInput,
	XinyiStartSessionInput,
	XinyiTodayOutput,
} from '../types';

export type { XinyiClientDataRequest } from './client.types';

export const clientApi = {
	/* ---- 个人信息 ---- */

	/** 获取当前登录学生信息 GET /api/xinyi/client/me */
	me: () => http.get<XinyiRecord>('/api/xinyi/client/me'),
	/**
	 * 今日面板 GET /api/xinyi/client/today
	 * 返回：知情同意状态、设备检查、T0 量表待办、训练完成状态、门控阶段等。
	 * 这是学生端首页的核心 API。
	 */
	today: () => http.get<XinyiTodayOutput>('/api/xinyi/client/today'),

	/* ---- 知情同意 ---- */

	/** 获取当前有效的知情同意书 GET /api/xinyi/client/consent/current */
	currentConsent: () => http.get<XinyiClientConsent>('/api/xinyi/client/consent/current'),
	/**
	 * 签署知情同意书 POST /api/xinyi/client/consent/sign
	 * @param templateId - 同意模板 ID
	 * @param confirmed - 是否确认同意
	 * @param signatureHash - 可选电子签名哈希值
	 */
	signConsent: (data: { templateId: XinyiId; confirmed: boolean; signatureHash?: string }) => http.post<void>('/api/xinyi/client/consent/sign', data),

	/* ---- 设备检查 ---- */

	/** 获取设备检测配置 GET /api/xinyi/client/device/check-config */
	deviceConfig: () => http.get<XinyiRecord>('/api/xinyi/client/device/check-config'),
	/** 提交设备检测结果 POST /api/xinyi/client/device/check-result */
	submitDeviceCheck: (data: XinyiRecord) => http.post<void>('/api/xinyi/client/device/check-result', data),

	/* ---- 训练会话 ---- */

	/** 获取今日训练计划 GET /api/xinyi/client/training/today-plan */
	todayTrainingPlan: () => http.get<XinyiTodayOutput>('/api/xinyi/client/training/today-plan'),
	/** 获取训练任务详情 GET /api/xinyi/client/training/task/:id */
	trainingTask: (id: XinyiId) => http.get<XinyiRecord>(`/api/xinyi/client/training/task/${id}`),
	/**
	 * 启动训练会话 POST /api/xinyi/client/training/session/start
	 * 🧠 每次训练对应一个 Session，后端生成一次性 sessionToken，
	 *    用于后续 Trial 上报的 HMAC 签名验签（防篡改机制）。
	 */
	startSession: (data: XinyiStartSessionInput) => http.post<XinyiRecord>('/api/xinyi/client/training/session/start', data),
	/**
	 * 上传 Trial 数据 POST /api/xinyi/client/training/session/upload
	 * ⚠️ 报文附有 HMAC-SHA256 签名，后端验签失败直接拒收（Fail Fast）。
	 */
	uploadSession: (data: XinyiRecord) => http.post<void>('/api/xinyi/client/training/session/upload', data),
	/** 完成训练会话 POST /api/xinyi/client/training/session/finish */
	finishSession: (id: XinyiId) => http.post<void>('/api/xinyi/client/training/session/finish', { id }),

	/* ---- 量表 ---- */

	/** 获取待完成的量表列表 GET /api/xinyi/client/scale/todo */
	scaleTodo: () => http.get<XinyiRecord[]>('/api/xinyi/client/scale/todo'),
	/** 获取量表详情（含题目） GET /api/xinyi/client/scale/detail/:id */
	scaleDetail: (id: XinyiId) => http.get<XinyiRecord>(`/api/xinyi/client/scale/detail/${id}`),
	/** 提交量表答案 POST /api/xinyi/client/scale/submit */
	submitScale: (data: XinyiScaleSubmitInput) => http.post<void>('/api/xinyi/client/scale/submit', data),

	/* ---- 成长与排名 ---- */

	/** 获取成长摘要（训练趋势、星尘积分等） GET /api/xinyi/client/growth/summary */
	growthSummary: () => http.get<XinyiRecord>('/api/xinyi/client/growth/summary'),
	/** 获取个人报告 GET /api/xinyi/client/report/my */
	myReport: () => http.get<XinyiRecord>('/api/xinyi/client/report/my'),
	/** 获取学生端匿名排行榜（同班/同项目） GET /api/xinyi/client/ranking */
	ranking: () => http.get<XinyiClientRankingRow[]>('/api/xinyi/client/ranking'),
	/** 获取星尘兑换商品目录与历史记录 GET /api/xinyi/client/stardust/rewards */
	stardustRewards: () => http.get<XinyiRecord>('/api/xinyi/client/stardust/rewards'),
	/** 提交星尘兑换 POST /api/xinyi/client/stardust/redeem */
	redeemStardust: (rewardCode: string) => http.post<XinyiRecord>('/api/xinyi/client/stardust/redeem', { rewardCode }),
	/** 获取个人信息处理报告 GET /api/xinyi/client/privacy-report */
	privacyReport: () => http.get<XinyiRecord>('/api/xinyi/client/privacy-report'),

	/* ---- 数据合规 ---- */

	/**
	 * 提交个人数据请求 POST /api/xinyi/client/data-request
	 * 对应 GDPR/个保法的数据主体权利请求（查阅/删除/导出）。
	 */
	submitDataRequest: (data: XinyiDataRequestInput) => http.post<XinyiId>('/api/xinyi/client/data-request', data),
	/** 查询本人个人数据申请历史与处理状态 GET /api/xinyi/client/data-request/list */
	dataRequestList: () => http.get<XinyiClientDataRequest[]>('/api/xinyi/client/data-request/list'),
	/** 下载本人已完成且未过期的个人数据副本 */
	downloadDataRequest: (id: XinyiId) => axiosInstance.get(resolveApiUrl(`/api/xinyi/client/data-request/download/${id}`), { responseType: 'blob' }),

	/* ---- 通知 ---- */

	/** 获取通知列表 GET /api/xinyi/client/notification/list */
	notificationList: (data?: Partial<XinyiPageQuery>) => http.get<XinyiNotificationPage>('/api/xinyi/client/notification/list', data),
	/** 标记单条通知为已读 POST /api/xinyi/client/notification/read */
	readNotification: (id: XinyiId) => http.post<void>('/api/xinyi/client/notification/read', { id }),
	/** 全部标记已读 POST /api/xinyi/client/notification/read-all */
	readAllNotifications: () => http.post('/api/xinyi/client/notification/read-all'),
};
