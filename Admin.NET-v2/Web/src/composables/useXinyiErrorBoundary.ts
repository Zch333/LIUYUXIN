/**
 * 心忆轻训页面统一错误边界 composable（V1.1 工程化）。
 * 业务页不散落 try/catch 弹窗；由调用方在关键异步入口使用 wrap。
 * 全局 HTTP 错误仍由 axios 拦截器处理。
 */
import { ElMessage } from 'element-plus';
import { ref } from 'vue';

export const useXinyiErrorBoundary = (scope = 'xinyi') => {
	const lastError = ref<string | null>(null);
	const busy = ref(false);

	const report = (error: unknown, fallback = '操作失败，请稍后重试') => {
		const msg =
			error && typeof error === 'object' && 'message' in error && typeof (error as { message: unknown }).message === 'string'
				? (error as { message: string }).message
				: fallback;
		lastError.value = msg;
		// 拦截器已弹窗的业务异常避免重复；仅本地失败兜底
		if (!(error && typeof error === 'object' && 'isAxiosError' in error)) {
			ElMessage.error(`[${scope}] ${msg}`);
		}
		console.warn(`[${scope}]`, error);
	};

	const wrap = async <T>(fn: () => Promise<T>, fallback?: string): Promise<T | undefined> => {
		busy.value = true;
		lastError.value = null;
		try {
			return await fn();
		} catch (error) {
			report(error, fallback);
			return undefined;
		} finally {
			busy.value = false;
		}
	};

	return { lastError, busy, report, wrap };
};
