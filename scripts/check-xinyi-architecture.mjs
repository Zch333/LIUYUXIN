/**
 * 心忆轻训（XinYi）架构防回归自动化检查守卫（Enforceable Architecture）。
 *
 * 零外部依赖（Node >= 18 即可运行），将核心架构与规范红线直接固化为可执行门禁：
 * 1.  [BE-LEGACY] 禁止在 XinYi 后端重新引入 *.legacy.cs 死代码影子文件；
 * 2.  [FE-FLAT-API] 禁止在前端重新引入已退役的扁平 xinyiApi 聚合对象；
 * 3.  [BE-DUP] 禁止在权威模块之外重复定义已归一化的后端私有实现；
 * 4.  [BE-DYNAMIC / BE-CONSOLE] 禁止在 XinYi 后端使用 dynamic 或 Console.Write；
 * 5.  [FE-API-URL] 禁止在前端业务代码硬编码 /api/xy 路径；
 * 6.  [FE-ANY] 禁止在前端 XinYi 业务面引入 `: any` / `as any`；
 * 7.  [BE-SYNTAX] 校验 XinYi 后端所有 C# 文件花括号配平；
 * 8.  [FE-WATERMARK] 科研端与教师端视图必须包裹 ResearchLayout / TeacherLayout 盲水印布局；
 * 9.  [FE-TABLE-ID] 前端表格禁止直接暴露原始数据库主键 prop="id"；
 * 10. [FE-COHESION] 禁止在 src/composables/ 根目录散落 useXinyi*.ts；
 * 11. [BE-PAGE-ORDER] 所有 *Page 分页方法必须显式 OrderBy / OrderByDescending；
 * 12. [BE-RAW-SQL] 禁止在 SqlSugar Where 中拼接字符串 SQL；
 * 13. [BE-PII-ISOLATION] 科研与教师服务禁止 LeftJoin/InnerJoin<SysUser> 防止 PII 垂直泄露；
 * 14. [BE-ORM-RECORD] SqlSugar [SugarTable] 实体禁止声明为 C# record；
 * 15. [BE-SDK-PIN] 根目录 global.json 必须锁定 10.0.302，且 .csproj 禁止 LangVersion=latest；
 * 16. [FE-TIMING] 前端训练引擎核心目录 training-engine/core/ 禁止使用 Date.now()。
 */

import { readdirSync, readFileSync, statSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = join(dirname(fileURLToPath(import.meta.url)), '..');
const beRoot = join(repoRoot, 'Admin.NET-v2', 'Admin.NET', 'Admin.NET.Application', 'XinYi');
const csprojRoot = join(repoRoot, 'Admin.NET-v2', 'Admin.NET');
const webSrcRoot = join(repoRoot, 'Admin.NET-v2', 'Web', 'src');

const errors = [];

const walkFiles = (dir, filterFn) => {
	const results = [];
	const visit = (current) => {
		for (const entry of readdirSync(current)) {
			if (entry === 'bin' || entry === 'obj' || entry === 'node_modules') continue;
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

	const withoutComments = content.replace(/\/\/[^\n]*/g, '').replace(/\/\*[\s\S]*?\*\//g, '');

	// Rule 4: No dynamic / Console.Write in XinYi backend
	if (/\bdynamic\b/.test(withoutComments)) {
		errors.push(`[BE-DYNAMIC] XinYi/${rel} 使用了禁止的 dynamic 关键字`);
	}
	if (/\bConsole\.Write/.test(withoutComments)) {
		errors.push(`[BE-CONSOLE] XinYi/${rel} 使用了 Console.Write，请改用 ILogger`);
	}

	// Rule 7: Balanced braces sanity check
	const stripped = withoutComments
		.replace(/@"(?:""|[^"])*"/g, '""')
		.replace(/"(?:\\.|[^"\\])*"/g, '""')
		.replace(/'(?:\\.|[^'\\])'/g, "''");
	const opens = (stripped.match(/\{/g) || []).length;
	const closes = (stripped.match(/\}/g) || []).length;
	if (opens !== closes) {
		errors.push(`[BE-SYNTAX] XinYi/${rel} 花括号不配平（{=${opens}, }=${closes}）`);
	}

	// Rule 11: All *Page endpoints must explicitly specify OrderBy / OrderByDescending
	const pageMethodRegex = /public\s+async\s+Task<[^>]+>\s+(\w*Page)\s*\(/g;
	let pm;
	while ((pm = pageMethodRegex.exec(withoutComments)) !== null) {
		const snippet = withoutComments.slice(pm.index, pm.index + 3500);
		if (!snippet.includes('OrderBy')) {
			errors.push(`[BE-PAGE-ORDER] XinYi/${rel} -> ${pm[1]}() 缺少显式 OrderBy/OrderByDescending 排序`);
		}
	}

	// Rule 12: No raw SQL string concatenation in .Where("..." + ...)
	if (/\.Where\(\s*"[^"]*"\s*\+/.test(withoutComments)) {
		errors.push(`[BE-RAW-SQL] XinYi/${rel} 存在字符串拼接 Where SQL，请改用强类型 Lambda 表达式`);
	}

	// Rule 13: Research & Teacher services must not join SysUser (PII vertical isolation)
	if (/(?:ResearchAppService|TeacherAppService)/.test(rel)) {
		if (/(?:LeftJoin|InnerJoin)<SysUser>/.test(withoutComments)) {
			errors.push(`[BE-PII-ISOLATION] XinYi/${rel} 禁止 Join SysUser 拉取学生 PII，请保持伪名化隔离`);
		}
	}

	// Rule 14: SqlSugar [SugarTable] entities must not be declared as C# record
	if (/\[SugarTable\b/.test(withoutComments) && /\bpublic\s+(?:sealed\s+|partial\s+)*record\b/.test(withoutComments)) {
		errors.push(`[BE-ORM-RECORD] XinYi/${rel} 将 SqlSugar 实体声明为了 record，可能破坏 ORM 变更追踪`);
	}
}

// Rule 15: Root global.json SDK pin & no LangVersion=latest in .csproj
try {
	const globalJson = JSON.parse(readFileSync(join(repoRoot, 'global.json'), 'utf8'));
	if (globalJson?.sdk?.version !== '10.0.302' || globalJson?.sdk?.rollForward !== 'disable') {
		errors.push(`[BE-SDK-PIN] 根目录 global.json 必须锁定 sdk.version="10.0.302" 且 rollForward="disable"`);
	}
} catch {
	errors.push(`[BE-SDK-PIN] 缺少或无法解析根目录 global.json`);
}

for (const csproj of walkFiles(csprojRoot, (_, name) => name.endsWith('.csproj'))) {
	const content = readFileSync(csproj, 'utf8');
	if (/<LangVersion>\s*latest\s*<\/LangVersion>/i.test(content)) {
		errors.push(`[BE-SDK-PIN] ${relative(repoRoot, csproj)} 禁止设置 <LangVersion>latest</LangVersion>`);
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
	const withoutComments = content.replace(/\/\/[^\n]*/g, '').replace(/\/\*[\s\S]*?\*\//g, '');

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

	// Rule 8: Blind watermark layout coverage on research & teacher views
	if (rel.startsWith('views/xinyi-research/') && rel.endsWith('.vue') && !content.includes('ResearchLayout')) {
		errors.push(`[FE-WATERMARK] Web/src/${rel} 缺少 ResearchLayout（盲水印防泄密强制要求）`);
	}
	if (rel.startsWith('views/xinyi-teacher/') && rel.endsWith('.vue') && !content.includes('TeacherLayout')) {
		errors.push(`[FE-WATERMARK] Web/src/${rel} 缺少 TeacherLayout（盲水印防泄密强制要求）`);
	}

	// Rule 9: Hide raw DB primary key id in el-table
	if (rel.startsWith('views/xinyi-') && rel.endsWith('.vue') && /<el-table-column[^>]*prop="id"/.test(content)) {
		errors.push(`[FE-TABLE-ID] Web/src/${rel} 在表格中直接暴露了原始数据库主键 prop="id"，请改用 type="index" 序号列`);
	}

	// Rule 16: No Date.now() in training-engine/core/
	if (rel.startsWith('training-engine/core/') && /\bDate\.now\s*\(/.test(withoutComments)) {
		errors.push(`[FE-TIMING] Web/src/${rel} 禁止在训练引擎核心路径使用 Date.now()，请使用 performance.now()`);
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

console.log(`[xinyi-arch-guard] 通过：已校验后端 ${csFiles.length} 个 C# 文件、前端 ${feFiles.length} 个 XinYi TS/Vue 文件，全部符合 16 项架构红线。`);
