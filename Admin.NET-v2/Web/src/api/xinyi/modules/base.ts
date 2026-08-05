/**
 * 心忆轻训 HTTP 请求基础模块。
 * ===========================
 * 封装 axios 实例，提供统一的数据解包（unwrap）逻辑。
 * 所有 API 模块文件都基于此模块发送 HTTP 请求。
 *
 * 🧠 设计模式：装饰器模式（Wrapper）
 *   基于项目既有的 axiosInstance 做一层轻量封装，统一处理后端的响应结构。
 *   后端响应格式为 `{ result?: T }` 或直接 `T`，unwrap 自动提取真正的数据负载。
 *
 * 📘 TypeScript 语法详解：
 *
 *   1. 泛型 `<T>`：
 *      泛型（Generics）是 TypeScript 最强大的特性之一——允许函数/类型在使用时
 *      才指定具体类型。`get: <T = unknown>(url: string, params?: object) => Promise<T>`
 *      表示调用时可以指定 T 为期望的返回类型，如 `http.get<XinyiSchool[]>(url)`。
 *      默认 T = unknown 确保类型安全（使用前必须类型收窄）。
 *
 *   2. Promise<T>：
 *      表示一个异步操作的最终结果。Promise<T> 在 resolve 时交付 T 类型的值，
 *      reject 时交付 Error。async/await 语法可以像同步代码一样消费 Promise。
 *
 *   3. 箭头函数类型标注：
 *      `get: <T>(url, params) => ...` 方法签名为"接收 url 和可选 params，
 *      返回 Promise<T>"。调用时指定 T 推导返回类型。
 *
 *   4. `res.data as { result?: T }` 类型断言（Type Assertion）：
 *      当 TS 无法自己推导类型时，用 `as` 告诉编译器"这个值的形状是 X"。
 *      注意：类型断言是编译时行为，不改变运行时值。误用会导致运行时错误。
 */

import { ElMessage } from 'element-plus';
import { axiosInstance } from '/@/utils/axios-utils';

/**
 * 将 API 相对路径解析为完整 URL。
 *
 * 🧠 前后端分离部署（前端 app.example.com、API api.example.com）时，
 * 必须显式读取 window.__env__?.VITE_API_URL 作为 base，
 * 否则相对路径会错误地命中前端域名。
 * 本函数是唯一的 URL 解析出口——各 API 模块禁止再写私有副本（DRY）。
 *
 * @param path - 以 /api/... 开头的相对路径
 * @returns 完整 URL（href 字符串）
 */
export const resolveApiUrl = (path: string) => new URL(path, window.__env__?.VITE_API_URL?.trim() || window.location.origin).href;

/**
 * 响应信封类型守卫：判断响应体是否"拥有 result 属性"。
 *
 * 🧠 审阅报告 FE-04：不能用 `result` 是否非空来判断信封——
 * 后端返回 `{ result: null }` 是合法响应（如"查询无数据"），
 * 若用 `?.result ?? fallback` 会把整个信封对象错误地当作数据返回。
 * 正确语义：只要对象持有 result 键（哪怕值为 null），就按信封解包。
 *
 * 📘 TypeScript 语法：
 *   `Object.prototype.hasOwnProperty.call(value, 'result')` 只检查对象自身属性，
 *   不受原型链污染；`value is ApiEnvelope<T>` 是类型谓词，收窄后续分支的类型。
 */
type ApiEnvelope<T> = { result: T };

const hasResultProperty = <T>(value: unknown): value is ApiEnvelope<T> => typeof value === 'object' && value !== null && Object.prototype.hasOwnProperty.call(value, 'result');

/**
 * 解包——从后端响应中提取实际数据，并统一失败提示。
 *
 * 🧠 后端响应信封格式存在两种可能，原因可能是不同版本或不同控制器：
 *   1. `{ result: T }` 嵌套格式：真正的数据在 result 字段中
 *   2. T 直接作为响应体：data 字段本身就是数据
 *
 * 判定规则（审阅报告 FE-04）：按"是否持有 result 键"区分，而不是按值是否非空——
 * `{ result: null }` 必须解包为 null，禁止用 `?? fallback` 把信封整体返回给调用方。
 *
 * 失败时：弹出用户可读错误（不泄露堆栈），再 rethrow 供调用方做局部处理。
 */
const unwrap = <T>(promise: Promise<{ data: ApiEnvelope<T> | T }>) =>
	promise
		.then((res) => (hasResultProperty<T>(res.data) ? res.data.result : (res.data as T)))
		.catch((err: unknown) => {
			const e = err as {
				message?: string;
				response?: { data?: { message?: string; errors?: string[] } };
			};
			const rawMessage = e?.response?.data?.message || (Array.isArray(e?.response?.data?.errors) ? e.response!.data!.errors!.join('; ') : undefined) || e?.message || '请求失败，请稍后重试';
			const msg = typeof rawMessage === 'string' ? rawMessage : JSON.stringify(rawMessage);
			ElMessage.error(msg);
			throw err;
		});

/**
 * http 工具对象——统一 GET/POST/PUT/DELETE 请求封装。
 *
 * 所有 API 模块（adminApi, clientApi 等）都通过此对象发送请求。
 * 相比直接调用 axiosInstance，本封装会自动：
 * 1. 提取 result 字段（兼容后端信封格式）
 * 2. 推断返回类型（调用方指定 T）
 *
 * 📘 使用示例：
 * ```typescript
 * const schools = await http.get<XinyiSchool[]>('/api/xinyi/admin/school/list');
 * ```
 */
export const http = {
	/** GET 请求，可传 URL 查询参数 */
	get: <T = unknown>(url: string, params?: object) => unwrap<T>(axiosInstance.get(resolveApiUrl(url), { params, customCatch: true })),
	/** POST 请求，body 为 JSON 对象 */
	post: <T = unknown>(url: string, data?: object) => unwrap<T>(axiosInstance.post(resolveApiUrl(url), data ?? {}, { customCatch: true })),
	/** PUT 请求，body 为 JSON 对象（全量更新） */
	put: <T = unknown>(url: string, data?: object) => unwrap<T>(axiosInstance.put(resolveApiUrl(url), data ?? {}, { customCatch: true })),
	/** DELETE 请求 */
	delete: <T = void>(url: string) => unwrap<T>(axiosInstance.delete(resolveApiUrl(url), { customCatch: true })),
};
