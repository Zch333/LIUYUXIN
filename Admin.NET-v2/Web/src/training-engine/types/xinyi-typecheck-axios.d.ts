/**
 * XinYi focused typecheck 的边界适配声明。
 *
 * 仓库中的通用 axios wrapper 依赖旧版生成 api-services；TypeScript 6 对这些未重生成
 * 文件报告了与 XinYi 训练缓存无关的基线错误。该声明只用于不改变运行时代码的 XinYi
 * focused project，生产运行仍使用 src/utils/axios-utils.ts。
 */
type XinyiTypecheckApiEnvelope<T> = { result: T };

export declare const axiosInstance: {
	get<T = unknown>(url: string, config?: Record<string, unknown>): Promise<{ data: XinyiTypecheckApiEnvelope<T> | T }>;
	post<T = unknown>(url: string, data?: unknown, config?: Record<string, unknown>): Promise<{ data: XinyiTypecheckApiEnvelope<T> | T }>;
	put<T = unknown>(url: string, data?: unknown, config?: Record<string, unknown>): Promise<{ data: XinyiTypecheckApiEnvelope<T> | T }>;
	delete<T = unknown>(url: string, config?: Record<string, unknown>): Promise<{ data: XinyiTypecheckApiEnvelope<T> | T }>;
};
