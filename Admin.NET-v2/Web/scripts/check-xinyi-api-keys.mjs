/**
 * 心忆轻训扁平 API 重名键构建期防线（审阅报告 FE-05）。
 *
 * src/api/xinyi/index.ts 会把各限界上下文的 API 展开到一个扁平对象；同名键如果没有
 * 明确白名单，就可能出现后展开覆盖先展开。这里使用项目已有的 TypeScript Compiler
 * API 解析对象字面量，不依赖缩进、行首格式或正则匹配函数体。
 *
 * 校验规则：
 * 1. 解析 modules/*.ts 中 export const xxxApi = { ... } 的顶层键，以及 index.ts 中
 *    compatibilityAliases 的别名键；
 * 2. 跨模块重名必须全部落在 index.ts 的 legacyFlatKeyCollisions 白名单内；
 * 3. 白名单中的条目如果已经不重名也失败，倒逼白名单只收缩不扩张。
 */

import ts from 'typescript';
import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const webRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const modulesDir = join(webRoot, 'src', 'api', 'xinyi', 'modules');
const indexPath = join(webRoot, 'src', 'api', 'xinyi', 'index.ts');

const parseSource = (source, filePath) => ts.createSourceFile(filePath, source, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS);

const unwrapExpression = (expression) => {
	if (ts.isObjectLiteralExpression(expression)) return expression;
	if (ts.isParenthesizedExpression(expression)) return unwrapExpression(expression.expression);
	if (ts.isAsExpression(expression) || ts.isTypeAssertionExpression(expression) || ts.isSatisfiesExpression(expression)) return unwrapExpression(expression.expression);
	return undefined;
};

const getVariableInitializer = (sourceFile, variableName) => {
	for (const statement of sourceFile.statements) {
		if (!ts.isVariableStatement(statement)) continue;
		for (const declaration of statement.declarationList.declarations) {
			if (ts.isIdentifier(declaration.name) && declaration.name.text === variableName) return declaration.initializer;
		}
	}
	return undefined;
};

const getPropertyName = (property, sourceFile, filePath) => {
	if (ts.isSpreadAssignment(property)) {
		throw new Error(`[xinyi-api-keys] ${filePath} contains a spread property in a scanned object; static key ownership is ambiguous.`);
	}
	if (!property.name) return undefined;
	if (ts.isIdentifier(property.name) || ts.isStringLiteral(property.name) || ts.isNumericLiteral(property.name)) return property.name.text;
	if (ts.isComputedPropertyName(property.name)) {
		throw new Error(`[xinyi-api-keys] ${filePath} contains a computed property in a scanned object; static key ownership is ambiguous.`);
	}
	return property.name.getText(sourceFile);
};

const extractObjectKeys = (source, filePath, variableName) => {
	const sourceFile = parseSource(source, filePath);
	const initializer = getVariableInitializer(sourceFile, variableName);
	if (!initializer) throw new Error(`[xinyi-api-keys] ${filePath} is missing ${variableName}.`);
	const objectLiteral = unwrapExpression(initializer);
	if (!objectLiteral) throw new Error(`[xinyi-api-keys] ${filePath} ${variableName} is not a statically analyzable object literal.`);
	return objectLiteral.properties.map((property) => getPropertyName(property, sourceFile, filePath)).filter((key) => key !== undefined);
};

const ownersByKey = new Map();
const moduleFiles = readdirSync(modulesDir)
	.filter((name) => name.endsWith('.ts'))
	.sort();
for (const file of moduleFiles) {
	const filePath = join(modulesDir, file);
	const source = readFileSync(filePath, 'utf8');
	const sourceFile = parseSource(source, filePath);
	for (const statement of sourceFile.statements) {
		if (!ts.isVariableStatement(statement)) continue;
		for (const declaration of statement.declarationList.declarations) {
			if (!ts.isIdentifier(declaration.name) || !declaration.name.text.endsWith('Api')) continue;
			const keys = extractObjectKeys(source, filePath, declaration.name.text);
			for (const key of keys) {
				if (!ownersByKey.has(key)) ownersByKey.set(key, []);
				ownersByKey.get(key).push(declaration.name.text);
			}
		}
	}
}

const indexSource = readFileSync(indexPath, 'utf8');
for (const key of extractObjectKeys(indexSource, indexPath, 'compatibilityAliases')) {
	if (!ownersByKey.has(key)) ownersByKey.set(key, []);
	ownersByKey.get(key).push('compatibilityAliases');
}

const indexSourceFile = parseSource(indexSource, indexPath);
const allowlistInitializer = getVariableInitializer(indexSourceFile, 'legacyFlatKeyCollisions');
if (!allowlistInitializer || !ts.isNewExpression(allowlistInitializer)) {
	throw new Error('[xinyi-api-keys] index.ts legacyFlatKeyCollisions must be new Set([...]).');
}
const allowlistValues = allowlistInitializer.arguments?.[0];
if (!allowlistValues || !ts.isArrayLiteralExpression(allowlistValues)) {
	throw new Error('[xinyi-api-keys] index.ts legacyFlatKeyCollisions must contain a literal string array.');
}
const legacyAllowlist = new Set();
for (const element of allowlistValues.elements) {
	if (!ts.isStringLiteral(element)) throw new Error('[xinyi-api-keys] legacyFlatKeyCollisions contains a non-literal key.');
	legacyAllowlist.add(element.text);
}

const duplicates = [...ownersByKey.entries()].filter(([, owners]) => new Set(owners).size > 1);
const violations = duplicates.filter(([key]) => !legacyAllowlist.has(key));
const duplicatedKeys = new Set(duplicates.map(([key]) => key));
const staleAllowlist = [...legacyAllowlist].filter((key) => !duplicatedKeys.has(key));

if (violations.length > 0) {
	console.error('[xinyi-api-keys] 发现白名单外的扁平 API 重名键（静默覆盖风险）：');
	for (const [key, owners] of violations) console.error(`  - "${key}" 同时存在于: ${owners.join(', ')}`);
	console.error('请改用模块级 API 调用；确属遗留兼容时方可登记 legacyFlatKeyCollisions。');
	process.exit(1);
}

if (staleAllowlist.length > 0) {
	console.error(`[xinyi-api-keys] legacyFlatKeyCollisions 中存在已不再重名的条目: ${staleAllowlist.join(', ')}`);
	console.error('请从 index.ts 的白名单中移除（白名单只许收缩）。');
	process.exit(1);
}

console.log(`[xinyi-api-keys] 通过：${ownersByKey.size} 个扁平键，${duplicates.length} 组遗留重名均在白名单内。`);
