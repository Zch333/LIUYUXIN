/**
 * 心忆轻训扁平 API 重名键构建期防线（审阅报告 FE-05）。
 *
 * 背景：src/api/xinyi/index.ts 的扁平 xinyiApi 聚合"后展开覆盖先展开"，
 * 同名方法会静默错调其他限界上下文的端点（已发生 admin 审计页实例）。
 * 运行时 mergeApiModules 对新增重名 Fail Fast；本脚本在 `pnpm run build`
 * 前做静态扫描，把同一防线前移到构建/CI 阶段。
 *
 * 校验规则：
 * 1. 解析 modules/*.ts 中 `export const xxxApi = { ... }` 的顶层方法键，
 *    以及 index.ts 中 compatibilityAliases 的别名键；
 * 2. 跨模块重名必须全部落在 index.ts 的 legacyFlatKeyCollisions 白名单内，
 *    否则构建失败（白名单只许收缩、禁止扩张）；
 * 3. 白名单中存在"已不再重名"的条目也会失败——倒逼白名单随扁平对象退役而清空。
 *
 * 说明：模块文件键名采用统一风格（行首一个 Tab 或两个空格 + `key:`），
 * 本脚本按此约定做轻量静态解析，不引入任何新依赖。
 */

import { readFileSync, readdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const modulesDir = join(webRoot, 'src', 'api', 'xinyi', 'modules');
const indexPath = join(webRoot, 'src', 'api', 'xinyi', 'index.ts');

/** 提取对象字面量的顶层键（键约定：行首恰好一个 Tab 或两个空格） */
const extractTopLevelKeys = (source, objectStartMarker) => {
	const start = source.indexOf(objectStartMarker);
	if (start < 0) return [];
	const bodyStart = source.indexOf('{', start);
	// 顶层键的行首缩进 = 恰一个 Tab 或恰两个空格（与模块文件风格约定一致）
	const keyPattern = /^(?:\t| {2})(\w+):/gm;
	const keys = [];
	let match;
	keyPattern.lastIndex = bodyStart;
	while ((match = keyPattern.exec(source)) !== null) keys.push(match[1]);
	return keys;
};

// 1) 收集各模块 API 键（仅扫描参与扁平聚合的 xxxApi 导出对象）
const ownersByKey = new Map();
for (const file of readdirSync(modulesDir).filter((name) => name.endsWith('.ts'))) {
	const source = readFileSync(join(modulesDir, file), 'utf8');
	for (const match of source.matchAll(/export const (\w+Api) = \{/g)) {
		for (const key of extractTopLevelKeys(source, match[0])) {
			if (!ownersByKey.has(key)) ownersByKey.set(key, []);
			ownersByKey.get(key).push(match[1]);
		}
	}
}

// 2) compatibilityAliases 与模块键同池校验（别名同样参与扁平聚合）
const indexSource = readFileSync(indexPath, 'utf8');
for (const key of extractTopLevelKeys(indexSource, 'const compatibilityAliases = {')) {
	if (!ownersByKey.has(key)) ownersByKey.set(key, []);
	ownersByKey.get(key).push('compatibilityAliases');
}

// 3) 从 index.ts 提取遗留重名白名单（单一事实源，禁止脚本内另存副本）
const allowlistMatch = indexSource.match(/legacyFlatKeyCollisions = new Set\(\[([\s\S]*?)\]\)/);
if (!allowlistMatch) {
	console.error('[xinyi-api-keys] 未能在 index.ts 中找到 legacyFlatKeyCollisions 白名单定义。');
	process.exit(1);
}
const legacyAllowlist = new Set([...allowlistMatch[1].matchAll(/'([^']+)'/g)].map((m) => m[1]));

// 4) 校验：新增重名 → 失败；白名单条目已不重名 → 失败（倒逼收缩）
const duplicates = [...ownersByKey.entries()].filter(([, owners]) => new Set(owners).size > 1);
const violations = duplicates.filter(([key]) => !legacyAllowlist.has(key));
const duplicatedKeys = new Set(duplicates.map(([key]) => key));
const staleAllowlist = [...legacyAllowlist].filter((key) => !duplicatedKeys.has(key));

if (violations.length > 0) {
	console.error('[xinyi-api-keys] 发现白名单外的扁平 API 重名键（静默覆盖风险）：');
	for (const [key, owners] of violations) {
		console.error(`  - "${key}" 同时存在于: ${owners.join(', ')}`);
	}
	console.error('请改用模块级 API 调用；确属遗留兼容时方可登记 legacyFlatKeyCollisions。');
	process.exit(1);
}

if (staleAllowlist.length > 0) {
	console.error(`[xinyi-api-keys] legacyFlatKeyCollisions 中存在已不再重名的条目: ${staleAllowlist.join(', ')}`);
	console.error('请从 index.ts 的白名单中移除（白名单只许收缩）。');
	process.exit(1);
}

console.log(`[xinyi-api-keys] 通过：${ownersByKey.size} 个扁平键，${duplicates.length} 组遗留重名均在白名单内。`);
