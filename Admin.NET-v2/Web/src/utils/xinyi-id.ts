/**
 * JavaScript 无损业务主键。
 *
 * 后端 Snowflake 主键使用 Int64，并通过 JSON 字符串返回。所有前端业务边界必须
 * 一直保留十进制字符串表示，禁止经 Number 转换后再用于比较、缓存、签名或 API 回传。
 */
export type LosslessXinyiId = string;

const positiveDecimalId = /^[1-9]\d*$/;
const int64MaxValue = '9223372036854775807';

const isPositiveInt64 = (value: string): boolean =>
	positiveDecimalId.test(value) &&
	(value.length < int64MaxValue.length || (value.length === int64MaxValue.length && value <= int64MaxValue));

/** 将后端或路由中的主键归一化为无损十进制字符串。 */
export const requireLosslessXinyiId = (value: unknown, fieldName: string): LosslessXinyiId => {
	if (typeof value === 'string') {
		const normalized = value.trim();
		if (isPositiveInt64(normalized)) return normalized;
	}

	if (typeof value === 'number' && Number.isSafeInteger(value) && value > 0) {
		return String(value);
	}

	throw new Error(`${fieldName} must be a positive, lossless integer identifier`);
};

/** 归一化可省略主键；0 保留为“由后端自动选择”的既有协议值。 */
export const optionalLosslessXinyiId = (value: unknown, fieldName: string): LosslessXinyiId | 0 => {
	if (Array.isArray(value)) return optionalLosslessXinyiId(value[0], fieldName);
	if (value === undefined || value === null || value === '' || value === 0 || value === '0') return 0;
	return requireLosslessXinyiId(value, fieldName);
};

/** 尝试读取主键，供可选列表/路由数据做受控降级。 */
export const tryLosslessXinyiId = (value: unknown): LosslessXinyiId | undefined => {
	try {
		return requireLosslessXinyiId(value, 'id');
	} catch {
		return undefined;
	}
};

/** 比较可能来自 JSON 字符串或安全整数的两个主键。 */
export const sameLosslessXinyiId = (left: unknown, right: unknown): boolean => {
	const normalizedLeft = tryLosslessXinyiId(left);
	const normalizedRight = tryLosslessXinyiId(right);
	return normalizedLeft !== undefined && normalizedLeft === normalizedRight;
};
