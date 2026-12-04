/**
 * 心忆轻训前端 API 边界与重名键构建期防线（ADR-002 / FE-05）。
 *
 * 校验规则（零外部依赖，可在任意 Node >= 18 环境与 CI 中运行）：
 * 1. src/api/xinyi/index.ts 禁止重新引入扁平聚合对象（xinyiApi / compatibilityAliases /
 *    legacyFlatKeyCollisions / mergeApiModules）；
 * 2. src/api/xinyi/modules/*.ts 中每个限界上下文 API 对象都必须在 index.ts 显式导出，
 *    且单模块内部不允许出现重复键；
 * 3. src/ 下所有业务代码禁止引用已退役的扁平对象 xinyiApi。
 */

import { readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const srcDir = join(webRoot, 'src');
const modulesDir = join(srcDir, 'api', 'xinyi', 'modules');
const indexPath = join(srcDir, 'api', 'xinyi', 'index.ts');

const errors = [];

// 1. Check index.ts has no deprecated flat aggregator
const indexSource = readFileSync(indexPath, 'utf8');
for (const forbidden of ['xinyiApi', 'compatibilityAliases', 'legacyFlatKeyCollisions', 'mergeApiModules']) {
	if (new RegExp(`\\b${forbidden}\\b`).test(indexSource)) {
		errors.push(`src/api/xinyi/index.ts 不允许重新引入已退役的扁平聚合符号: ${forbidden}`);
	}
}

// 2. Check each modules/*.ts (excluding base.ts) for internal duplicate keys and index.ts re-export
const moduleFiles = readdirSync(modulesDir)
	.filter((name) => name.endsWith('.ts') && name !== 'base.ts' && !name.endsWith('.types.ts'))
	.sort();

let totalKeys = 0;
for (const file of moduleFiles) {
	const filePath = join(modulesDir, file);
	const source = readFileSync(filePath, 'utf8');
	const exportMatch = source.match(/export\s+const\s+(\w+Api)\s*=\s*\{/);
	if (!exportMatch) {
		errors.push(`src/api/xinyi/modules/${file} 缺少标准的 "export const xxxApi = {" 导出。`);
		continue;
	}
	const apiName = exportMatch[1];
	const moduleStem = file.replace(/\.ts$/, '');
	if (!new RegExp(`export\\s*\\{\\s*${apiName}\\s*\\}\\s*from\\s*['"]\\./modules/${moduleStem}['"]`).test(indexSource)) {
		errors.push(`src/api/xinyi/index.ts 缺少对模块 ${apiName} (./modules/${moduleStem}) 的显式导出。`);
	}

	// Extract top-level keys inside the exported API object (tab-indented property definitions)
	const seen = new Set();
	for (const match of source.matchAll(/^\t([A-Za-z_$][\w$]*)\s*:/gm)) {
		const key = match[1];
		if (seen.has(key)) {
			errors.push(`src/api/xinyi/modules/${file} (${apiName}) 内部存在重复键: "${key}"`);
		}
		seen.add(key);
		totalKeys++;
	}
}

// 3. Walk src/ to ensure zero references to retired flat xinyiApi
const walk = (dir) => {
	for (const entry of readdirSync(dir)) {
		const full = join(dir, entry);
		const st = statSync(full);
		if (st.isDirectory()) {
			walk(full);
		} else if (/\.(ts|tsx|vue|js|mjs)$/.test(entry)) {
			const rel = relative(webRoot, full).replace(/\\/g, '/');
			if (rel === 'src/api/xinyi/index.ts') continue;
			const content = readFileSync(full, 'utf8');
			if (/\bxinyiApi\b/.test(content)) {
				errors.push(`${rel} 仍引用了已退役的扁平对象 xinyiApi，请改用模块级 API（如 clientApi/adminApi 等）。`);
			}
		}
	}
};
walk(srcDir);

if (errors.length > 0) {
	console.error('[xinyi-api-keys] 检查失败：');
	for (const err of errors) console.error(`  - ${err}`);
	process.exit(1);
}

console.log(`[xinyi-api-keys] 通过：${moduleFiles.length} 个限界上下文模块、${totalKeys} 个端点键，零扁平 xinyiApi 引用，零模块内重名键。`);
