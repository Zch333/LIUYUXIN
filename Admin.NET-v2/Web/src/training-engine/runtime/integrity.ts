/**
 * Trial 数据防篡改模块（HMAC-SHA256 完整性签名）。
 *
 * 与后端 Domain/XyTrialIntegrity.cs 同构（alg = xy-trial-hmac-v2）。
 * 规范化规则变更必须前后端同步 + 固定向量单测回归。
 */

import type { LosslessXinyiId } from '/@/utils/xinyi-id';

const enc = new TextEncoder();

/** 与后端 XyTrialIntegrity.AlgorithmVersion 保持一致 */
export const ALGORITHM_VERSION = 'xy-trial-hmac-v2';

/** 参与签名的 Trial 摘要（与后端 TrialDigest 字段对齐） */
export interface TrialDigest {
	trialIndex: number;
	reactionTimeMs: number;
	isCorrect: boolean;
	isTimeout?: boolean;
	isFocusLost?: boolean;
	isVisibilityHidden?: boolean;
	isFullscreenExit?: boolean;
	isLongFrame?: boolean;
	isValidTrial?: boolean;
	difficultyLevel?: string;
}

const hex = (buf: ArrayBuffer) =>
	Array.from(new Uint8Array(buf))
		.map((b) => b.toString(16).padStart(2, '0'))
		.join('');

/** 正式训练依赖安全上下文中的 Web Crypto；不满足时必须在创建 Session 前阻断。 */
export const ensureTrialSigningEnvironment = (): void => {
	if (typeof globalThis.crypto === 'undefined' || !globalThis.crypto.subtle) {
		throw new Error('Web Crypto is unavailable in the current context');
	}
};

/** 校验签名环境与当次 Session 令牌均已就绪。 */
export const ensureTrialSigningAvailable = (sessionToken?: string): string => {
	ensureTrialSigningEnvironment();
	if (!sessionToken) throw new Error('Training session token is missing');
	return sessionToken;
};

/**
 * 难度字段规范化：分隔符 → `_`，折叠连续/首尾下划线，最长 32。
 * 与后端 XyTrialIntegrity.SanitizeDifficulty 同构。
 */
export const sanitizeDifficulty = (difficultyLevel?: string): string => {
	if (!difficultyLevel || !difficultyLevel.trim()) return '';
	let out = '';
	for (const ch of difficultyLevel.trim()) {
		const c = ch === '|' || ch === ';' || ch === ':' ? '_' : ch;
		if (c === '_' && (out.length === 0 || out[out.length - 1] === '_')) continue;
		out += c;
	}
	while (out.endsWith('_')) out = out.slice(0, -1);
	return out.length <= 32 ? out : out.slice(0, 32);
};

/** 与 JS Math.round / .NET MidpointRounding.AwayFromZero 在非负 RT 上对齐 */
export const roundReactionTimeMs = (reactionTimeMs: number): number => Math.round(reactionTimeMs);

const flag = (value: boolean | undefined, defaultValue = false) => (value ?? defaultValue ? 1 : 0);

const deriveKey = async (sessionToken: string, sessionId: LosslessXinyiId): Promise<CryptoKey> => {
	const ikm = await globalThis.crypto.subtle.importKey('raw', enc.encode(sessionToken), 'HKDF', false, ['deriveKey']);
	return globalThis.crypto.subtle.deriveKey(
		{
			name: 'HKDF',
			hash: 'SHA-256',
			salt: enc.encode(`xy-session:${sessionId}`),
			info: enc.encode(ALGORITHM_VERSION),
		},
		ikm,
		{ name: 'HMAC', hash: 'SHA-256', length: 256 },
		false,
		['sign']
	);
};

/**
 * 规范化 Trial 载荷。
 * 格式：sessionId|total|correct|idx:rt:correct:timeout:focus:hidden:fs:long:valid:diff;...
 */
export const canonicalizeTrials = (
	sessionId: LosslessXinyiId,
	totalTrials: number,
	correctTrials: number,
	trials: TrialDigest[]
): string => {
	const body = [...trials]
		.sort((a, b) => a.trialIndex - b.trialIndex)
		.map((t) => {
			const rt = roundReactionTimeMs(t.reactionTimeMs);
			const diff = sanitizeDifficulty(t.difficultyLevel);
			return `${t.trialIndex}:${rt}:${flag(t.isCorrect)}:${flag(t.isTimeout)}:${flag(t.isFocusLost)}:${flag(t.isVisibilityHidden)}:${flag(t.isFullscreenExit)}:${flag(t.isLongFrame)}:${flag(t.isValidTrial, true)}:${diff}`;
		})
		.join(';');
	return `${sessionId}|${totalTrials}|${correctTrials}|${body}`;
};

/**
 * 计算 Trial 数据包 HMAC-SHA256 签名（小写 hex）。
 * 缺少令牌、Web Crypto 不可用或签名失败时抛错，禁止生成不可补传的无签名载荷。
 */
export const signTrials = async (
	sessionToken: string,
	sessionId: LosslessXinyiId,
	totalTrials: number,
	correctTrials: number,
	trials: TrialDigest[]
): Promise<string> => {
	ensureTrialSigningAvailable(sessionToken);
	try {
		const key = await deriveKey(sessionToken, sessionId);
		const canonical = canonicalizeTrials(sessionId, totalTrials, correctTrials, trials);
		const sig = await globalThis.crypto.subtle.sign('HMAC', key, enc.encode(canonical));
		return hex(sig);
	} catch {
		throw new Error('Training payload signing failed');
	}
};
