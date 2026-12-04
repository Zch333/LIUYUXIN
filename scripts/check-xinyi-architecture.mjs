/**
 * 心忆轻训（XinYi）架构防回归自动化检查守卫（Enforceable Architecture / ADR-006）。
 *
 * 零外部依赖（Node >= 18 即可运行），覆盖以下不可逆架构红线：
 * 1. 禁止在 XinYi 后端重新引入 *.legacy.cs 死代码影子文件；
 * 2. 禁止在前端重新引入已退役的扁平 xinyiApi 聚合对象；
 * 3. 禁止在权威模块之外重新复制已归一化的后端私有实现
 *    （导出下载管道、SafeAuditValue、PublishRiskAlert、ToProvisionOutput）；
 * 4. 禁止在 XinYi 后端代码使用 dynamic 或 Console.Write；
 * 5. 禁止在前端业务代码硬编码 /api/xy 路径（唯一真源：src/api/xinyi/modules/*.ts）；
 * 6. 禁止在前端 XinYi 业务面引入 `: any` / `as any`；
 * 7. 校验 XinYi 后端所有 C# 文件花括号配平（基础语法完整性）。
 */

import { readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const beRoot = join(repoRoot, 'Admin.NET-v2', 'Admin.NET', 'Admin.NET.Application', 'XinYi');
const webSrcRoot = join(repoRoot, 'Admin.NET-v2', 'Web', 'src');

const errors = [];

const walkFiles = (dir, filterFn) => {
	const results = [];
	const visit = (current) => {
		for (const entry of readdirSync(current)) {
			const full = join(current, entry);
			const st = statSync(full);
			if (st.isDirectory()) visit(full);
			else if (filterFn(full, entry)) results.push(full);
		}
	};
	visit(dir);
	return results.sort();
};

const csFiles = walkFiles(beRoot, (_, name) => name.endsWith('.cs'));

const canonicalMethodOwners = new Map([
	['AssertExportDownloadable', 'Shared/XyExportDownloadService.cs'],
	['ReadExportForDownload', 'Shared/XyExportDownloadService.cs'],
	['DisposeDownloadContentAsync', 'Shared/XyExportDownloadService.cs'],
	['AbortDownloadLogAsync', 'Shared/XyExportDownloadService.cs'],
	['SafeAuditValue', 'Shared/XyAuditWriter.cs'],
	['PublishRiskAlert', null], // Retired in favor of ClientRiskAlertPublisher.PublishAsync
	['ToProvisionOutput', 'Contexts/ParticipantManagement/Services/Internal/StudentAccountProvisioningService.cs'],
]);

for (const file of csFiles) {
	const rel = relative(beRoot, file).replace(/\\/g, '/');
	const content = readFileSync(file, 'utf8');

	// Rule 1: No *.legacy.cs
	if (rel.endsWith('.legacy.cs')) {
		errors.push(`[BE-LEGACY] 禁止保留遗留影子文件: XinYi/${rel}`);
	}

	// Rule 3: Canonical method ownership
	for (const [methodName, allowedOwner] of canonicalMethodOwners.entries()) {
		const defRegex = new RegExp(`\\b(?:private|internal|public)\\s+(?:static\\s+)?(?:async\\s+)?[\\w<>\\[\\]\\?,\\s]+\\s+${methodName}\\s*\\(`);
		if (defRegex.test(content) && rel !== allowedOwner) {
			const hint = allowedOwner ? `权威实现位于 XinYi/${allowedOwner}` : '请改用 ClientRiskAlertPublisher.PublishAsync';
			errors.push(`[BE-DUP] XinYi/${rel} 重复定义了 ${methodName}()（${hint}）`);
		}
	}

	// Rule 4: No dynamic / Console.Write in XinYi backend
	const withoutComments = content.replace(/\/\/[^\n]*/g, '').replace(/\/\*[\s\S]*?\*\//g, '');
	if (/\bdynamic\b/.test(withoutComments)) {
		errors.push(`[BE-DYNAMIC] XinYi/${rel} 使用了禁止的 dynamic 关键字`);
	}
	if (/\bConsole\.Write/.test(withoutComments)) {
		errors.push(`[BE-CONSOLE] XinYi/${rel} 使用了 Console.Write，请改用 ILogger`);
	}

	// Rule 7: Balanced braces sanity check (strip strings & comments)
	const stripped = withoutComments
		.replace(/@"(?:""|[^"])*"/g, '""')
		.replace(/"(?:\\.|[^"\\])*"/g, '""')
		.replace(/'(?:\\.|[^'\\])'/g, "''");
	const opens = (stripped.match(/\{/g) || []).length;
	const closes = (stripped.match(/\}/g) || []).length;
	if (opens !== closes) {
		errors.push(`[BE-SYNTAX] XinYi/${rel} 花括号不配平（{=${opens}, }=${closes}）`);
	}
}

// Frontend checks
const feFiles = walkFiles(webSrcRoot, (full, name) => {
	if (!/\.(ts|tsx|vue)$/.test(name)) return false;
	const rel = relative(webSrcRoot, full).replace(/\\/g, '/');
	return (
		rel.startsWith('api/xinyi/') ||
		rel.startsWith('views/xinyi-') ||
		rel.startsWith('training-engine/') ||
		rel.startsWith('components/xinyi/') ||
		rel.startsWith('composables/xinyi/') ||
		rel.startsWith('stores/xinyi') ||
		rel.startsWith('layouts/')
	);
});

for (const file of feFiles) {
	const rel = relative(webSrcRoot, file).replace(/\\/g, '/');
	const content = readFileSync(file, 'utf8');

	// Rule 2: No retired flat xinyiApi
	if (/\bxinyiApi\b/.test(content)) {
		errors.push(`[FE-FLAT-API] Web/src/${rel} 引用了已退役的扁平对象 xinyiApi`);
	}

	// Rule 5: No hardcoded /api/xy outside api/xinyi/modules/
	if (!rel.startsWith('api/xinyi/modules/') && /['"`]\/api\/xy/.test(content)) {
		errors.push(`[FE-API-URL] Web/src/${rel} 硬编码了 /api/xy 路径，请通过 src/api/xinyi/modules/*.ts 调用`);
	}

	// Rule 6: No `: any` or `as any` in XinYi frontend surfaces
	if (/:\s*any\b|\bas\s+any\b/.test(content)) {
		errors.push(`[FE-ANY] Web/src/${rel} 包含禁止的 any 类型标注`);
	}

	// Rule 8: Blind watermark layout coverage on research & teacher views (规范.md §3.2)
	if (rel.startsWith('views/xinyi-research/') && rel.endsWith('.vue') && !content.includes('ResearchLayout')) {
		errors.push(`[FE-WATERMARK] Web/src/${rel} 缺少 ResearchLayout（盲水印防泄密强制要求，见规范.md §3.2）`);
	}
	if (rel.startsWith('views/xinyi-teacher/') && rel.endsWith('.vue') && !content.includes('TeacherLayout')) {
		errors.push(`[FE-WATERMARK] Web/src/${rel} 缺少 TeacherLayout（盲水印防泄密强制要求，见规范.md §3.2）`);
	}

	// Rule 9: Hide raw DB primary key id in el-table (规范.md §2.1)
	if (rel.startsWith('views/xinyi-') && rel.endsWith('.vue') && /<el-table-column[^>]*prop="id"/.test(content)) {
		errors.push(`[FE-TABLE-ID] Web/src/${rel} 在表格中直接暴露了原始数据库主键 prop="id"，请改用 type="index" 序号列`);
	}
}

// Rule 10: No stray useXinyi*.ts composables outside src/composables/xinyi/
const composablesDir = join(webSrcRoot, 'composables');
for (const entry of readdirSync(composablesDir)) {
	if (/^useXinyi.*\.ts$/.test(entry)) {
		errors.push(`[FE-COHESION] Web/src/composables/${entry} 应归位至 Web/src/composables/xinyi/ 目录`);
	}
}

if (errors.length > 0) {
	console.error(`[xinyi-arch-guard] 检查未通过（共 ${errors.length} 项违规）：`);
	for (const err of errors) console.error(`  - ${err}`);
	process.exit(1);
}

console.log(`[xinyi-arch-guard] 通过：已校验后端 ${csFiles.length} 个 C# 文件、前端 ${feFiles.length} 个 XinYi TS/Vue 文件，全部符合架构红线。`);
