// 心忆轻训 V1.1 发布门 #4：全角色 HTTP 越权矩阵（2026-07-28）
// 用法：node xinyi-e2e-http.mjs  （从 Web 目录解析 sm-crypto-v2；Node 24 内置 fetch 不走系统代理）
// 证据输出：docs/xinyi/ops/e2e-evidence-2026-07-28/http-matrix-results.json
import { createRequire } from 'node:module';
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';

const require = createRequire('C:/D/WORK/NewP/LIUYUXIN/Admin.NET-v2/Web/package.json');
const { sm2 } = require('sm-crypto-v2');

const API = 'http://localhost:5005/api';
const PUBLIC_KEY = '0484C7466D950E120E5ECE5DD85D0C90EAA85081A3A2BD7C57AE6DC822EFCCBD66620C67B0103FC8DD280E36C3B282977B722AAEC3C56518EDCEBAFB72C5A05312';
const PASSWORD = 'Admin.NET++010101';

const ACCOUNTS = [
  'xinyi_student_ready', 'xinyi_student_pending', 'xinyi_student_baseline',
  'xinyi_teacher', 'xinyi_class_advisor', 'xinyi_psychological_commissioner',
  'xinyi_project_owner', 'xinyi_pi', 'xinyi_data_analyst',
  'xinyi_school_admin', 'xinyi_system_admin',
  'xinyi_compliance_officer', 'xinyi_operation_manager', 'xinyi_demo_viewer',
];

// 只读端点矩阵：避免任何写操作（变更类端点不测，防止污染测试库）
const ENDPOINTS = {
  client_me: '/xinyi/client/me',
  client_today: '/xinyi/client/today',
  teacher_dashboard: '/xinyi/teacher/dashboard',
  research_project_page: '/xinyi/research/project/page',
  research_rct_balance: '/xinyi/research/rct/balance-report',
  admin_school_page: '/xinyi/admin/school/page',
  compliance_audit_page: '/xinyi/compliance/audit/page',
  operation_dashboard: '/xinyi/operation/dashboard',
};
const PAGEBODY = { page: 1, pageSize: 5 };

async function login(account) {
  const password = sm2.doEncrypt(PASSWORD, PUBLIC_KEY, 1);
  const res = await fetch(`${API}/sysAuth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ account, password }),
  });
  const json = await res.json();
  if (json.code !== 200) throw new Error(`login ${account}: ${json.code} ${json.message}`);
  return json.result.accessToken;
}

async function probe(token, path) {
  const isPage = path.includes('/page');
  const res = await fetch(`${API}${path}`, {
    method: isPage ? 'POST' : 'GET',
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    body: isPage ? JSON.stringify(PAGEBODY) : undefined,
  });
  const text = await res.text();
  let code = res.status;
  try { code = JSON.parse(text).code ?? code; } catch { /* 非 JSON */ }
  return { http: res.status, code };
}

const results = { date: '2026-07-28', gate: 'V1.1 发布门#4 HTTP 越权矩阵', logins: {}, matrix: [] };

for (const account of ACCOUNTS) {
  let token;
  try {
    token = await login(account);
    results.logins[account] = 'OK';
  } catch (e) {
    results.logins[account] = `FAIL ${e.message}`;
    console.log(`[LOGIN-FAIL] ${account}: ${e.message}`);
    continue;
  }
  for (const [name, path] of Object.entries(ENDPOINTS)) {
    const r = await probe(token, path);
    results.matrix.push({ account, endpoint: name, path, ...r });
    console.log(`${account.padEnd(30)} ${name.padEnd(26)} http=${r.http} code=${r.code}`);
  }
}

const out = join(dirname(fileURLToPath(import.meta.url)), 'http-matrix-results.json');
writeFileSync(out, JSON.stringify(results, null, 2));
console.log(`\n证据已写入: ${out}`);
