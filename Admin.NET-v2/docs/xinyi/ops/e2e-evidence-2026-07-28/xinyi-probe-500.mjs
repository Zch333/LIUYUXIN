// 500 异常探针：打印响应正文以定位根因（2026-07-28）
import { createRequire } from 'node:module';
const require = createRequire('C:/D/WORK/NewP/LIUYUXIN/Admin.NET-v2/Web/package.json');
const { sm2 } = require('sm-crypto-v2');

const K = '0484C7466D950E120E5ECE5DD85D0C90EAA85081A3A2BD7C57AE6DC822EFCCBD66620C67B0103FC8DD280E36C3B282977B722AAEC3C56518EDCEBAFB72C5A05312';

const login = async (a) => {
  const r = await fetch('http://localhost:5005/api/sysAuth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ account: a, password: sm2.doEncrypt('Admin.NET++010101', K, 1) }),
  });
  return (await r.json()).result.accessToken;
};

const tS = await login('xinyi_student_ready');
const tC = await login('xinyi_compliance_officer');
const tA = await login('xinyi_system_admin');
const tO = await login('xinyi_operation_manager');

const show = async (label, p) => {
  const r = await p;
  const body = await r.text();
  console.log(`\n### ${label} → http=${r.status}\n${body.substring(0, 500)}`);
};

await show('student → research/rct/balance-report?projectId=0', fetch('http://localhost:5005/api/xinyi/research/rct/balance-report?projectId=0', { headers: { Authorization: `Bearer ${tS}` } }));
await show('compliance_officer → compliance/audit/page', fetch('http://localhost:5005/api/xinyi/compliance/audit/page', { method: 'POST', headers: { Authorization: `Bearer ${tC}`, 'Content-Type': 'application/json' }, body: JSON.stringify({ page: 1, pageSize: 5 }) }));
await show('system_admin → compliance/audit/page', fetch('http://localhost:5005/api/xinyi/compliance/audit/page', { method: 'POST', headers: { Authorization: `Bearer ${tA}`, 'Content-Type': 'application/json' }, body: JSON.stringify({ page: 1, pageSize: 5 }) }));
await show('operation_manager → operation/dashboard', fetch('http://localhost:5005/api/xinyi/operation/dashboard', { headers: { Authorization: `Bearer ${tO}` } }));
await show('system_admin → client/me', fetch('http://localhost:5005/api/xinyi/client/me', { headers: { Authorization: `Bearer ${tA}` } }));
