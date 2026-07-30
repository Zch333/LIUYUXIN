/**
 * 运营管理端 API 模块。
 * ====================
 * 对应 DDD 限界上下文：运营管理。
 * 平台运营数据面板、用户留存分析、成长趋势、徽章管理体系等。
 *
 * 🧠 职责范围：
 * 1. 运营仪表板（DAU、训练完成率、注册趋势等）
 * 2. 留存分析（日/周/月活跃率、流失分析）
 * 3. 增长分析（新注册趋势、转化率）
 * 4. 徽章管理系统（成就体系配置）
 * 5. 运营排行榜
 *
 * 📘 TypeScript 语法：
 *   `data?: { startDate?: string; endDate?: string }` 是"可选对象的可选属性"。
 *   data 本身可以省略，传了 data 后其中的属性也可以省略。
 *   这种深度可选的设计让调用方可以只传需要的参数。
 */

import { http } from './base';
import type { XinyiBadge, XinyiId, XinyiPageQuery, XinyiPageResult, XinyiRecord } from '../types';

export const operationApi = {
  /** 运营仪表板数据 GET /api/xinyi/operation/dashboard（可筛选日期范围） */
  dashboard: (data?: { startDate?: string; endDate?: string }) => http.get<XinyiRecord>('/api/xinyi/operation/dashboard', data),
  /** 留存分析数据 GET /api/xinyi/operation/retention */
  retention: () => http.get<XinyiRecord>('/api/xinyi/operation/retention'),
  /** 增长分析数据 GET /api/xinyi/operation/growth */
  growth: () => http.get<XinyiRecord>('/api/xinyi/operation/growth'),

  /* ---- 徽章管理 ---- */

  /** 分页查询徽章配置 POST /api/xinyi/operation/badge/page */
  badgePage: (data: XinyiPageQuery) => http.post<XinyiPageResult<XinyiBadge>>('/api/xinyi/operation/badge/page', data),
  /** 新增/更新徽章配置 POST /api/xinyi/operation/badge */
  saveBadge: (data: XinyiBadge) => http.post<XinyiId>('/api/xinyi/operation/badge', data),

  /** 运营排行榜 GET /api/xinyi/operation/ranking */
  ranking: () => http.get<XinyiRecord[]>('/api/xinyi/operation/ranking'),
};
