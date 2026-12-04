<template>
	<XinyiSection title="操作审计" subtitle="查看账号、训练、测评、风险和数据操作留痕。">
		<el-table :data="rows" border>
			<el-table-column prop="action" label="动作" width="180" />
			<el-table-column prop="summary" label="摘要" show-overflow-tooltip />
			<el-table-column prop="eventTime" label="时间" width="180" />
		</el-table>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiComplianceAudit">
/**
 * 合规端操作审计页面。
 *
 * 🧠 操作审计（Audit Log）是合规风控的核心机制：
 * - 记录所有关键操作（账号管理、训练数据、测评数据、风险处理、数据导出等）
 * - 提供不可篡改的审计证据，满足《个人信息保护法》和伦理审查要求
 * - 支持追溯"谁在什么时间对什么数据做了什么操作"
 *
 * 🎯 审计范围：
 * - 账号操作：创建、禁用、启用、重置密码
 * - 数据操作：训练 Session 上传、测评提交、数据锁库/解锁
 * - 风险操作：风险预警处理、转介记录创建
 * - 合规操作：数据导出申请、审批、下载
 *
 * 📘 Vue 3 语法：
 * - 页面挂载时一次性加载前 50 条审计记录，不分页（审计数据通常按时间倒序查看最近记录）
 * - `?? []` 空值合并：后端返回 null 时降级为空数组，避免模板报错
 */
import { onMounted, ref } from 'vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { complianceApi, type XinyiComplianceAuditEvent } from '/@/api/xinyi';

/** 审计事件列表（动作、摘要、时间） */
const rows = ref<XinyiComplianceAuditEvent[]>([]);
/** 页面挂载时加载审计记录 */
onMounted(async () => (rows.value = (await complianceApi.auditPage({ page: 1, pageSize: 50 }))?.items ?? []));
</script>
