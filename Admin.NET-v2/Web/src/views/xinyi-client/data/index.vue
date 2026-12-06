<template>
	<ClientLayout>
		<XinyiSection title="个人信息处理报告" subtitle="依据《个人信息保护法》与项目伦理审查要求透明披露您的数据处理情况。">
			<div class="xy-record-toolbar">
				<span>伦理审查批件号：<strong>{{ privacyReport?.ethicsApprovalNo ?? 'SDNU2025-011-PSY' }}</strong></span>
				<el-button type="primary" plain :disabled="!privacyReport" @click="exportPrivacyReport">导出报告（JSON）</el-button>
			</div>
			<el-descriptions v-if="privacyReport" :column="2" border size="small">
				<el-descriptions-item label="匿名被试编号">{{ privacyReport.participantNo }}</el-descriptions-item>
				<el-descriptions-item label="心理支持热线">{{ privacyReport.supportHotline }}</el-descriptions-item>
				<el-descriptions-item label="已完成训练场次">{{ privacyReport.finishedTrainingSessions }}</el-descriptions-item>
				<el-descriptions-item label="已提交量表份数">{{ privacyReport.submittedScaleResponses }}</el-descriptions-item>
				<el-descriptions-item label="最小采集原则" :span="2">{{ privacyReport.dataMinimizationSummary }}</el-descriptions-item>
				<el-descriptions-item label="加密与去标识化" :span="2">{{ privacyReport.encryptionAndDesensitization }}</el-descriptions-item>
				<el-descriptions-item label="留存与自动销毁" :span="2">{{ privacyReport.retentionPolicy }}</el-descriptions-item>
				<el-descriptions-item label="注销与退出权利" :span="2">{{ privacyReport.erasureRightsSummary }}</el-descriptions-item>
			</el-descriptions>
		</XinyiSection>

		<XinyiSection title="个人数据管理" subtitle="提交个人数据导出、去标识化删除或退出研究申请。申请将进入合规审核流程。" class="xy-record-section">
			<el-alert
				title="导出文件生成后仅在页面显示的有效期内可下载；过期后需要重新提交导出申请。"
				type="info"
				:closable="false"
				show-icon
				class="xy-data-alert"
			/>
			<el-form ref="formRef" :model="form" :rules="rules" label-width="110px" class="xy-data-form">
				<el-form-item label="申请类型" prop="requestType">
					<el-select v-model="form.requestType" style="width: 100%">
						<el-option label="导出个人数据副本" :value="1" />
						<el-option label="删除个人数据（去标识化）" :value="2" />
						<el-option label="退出研究" :value="3" />
					</el-select>
				</el-form-item>
				<el-form-item label="申请原因" prop="reason">
					<el-input
						v-model="form.reason"
						type="textarea"
						:rows="4"
						maxlength="512"
						show-word-limit
						placeholder="请说明申请原因（至少 5 个字）"
					/>
				</el-form-item>
				<el-form-item>
					<el-button
						v-auth="'xinyi:client:data-request'"
						type="primary"
						:loading="submitting"
						@click="submit"
					>
						提交申请
					</el-button>
				</el-form-item>
			</el-form>
		</XinyiSection>

		<XinyiSection title="申请进度" subtitle="可查看审核结论、处理状态和个人数据文件下载有效期。" class="xy-record-section">
			<div class="xy-record-toolbar">
				<span>展示最近 100 条申请</span>
				<el-button :loading="loading" @click="load">刷新状态</el-button>
			</div>
			<el-table v-loading="loading" :data="rows" row-key="id" border empty-text="暂无申请记录">
				<el-table-column label="申请类型" width="170">
					<template #default="{ row }">
						<el-tag :type="requestTypeTag(row.requestType)">{{ requestTypeText(row.requestType) }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column prop="reason" label="申请原因" min-width="220" show-overflow-tooltip />
				<el-table-column label="状态" width="110">
					<template #default="{ row }">
						<el-tag :type="statusTag(row.status)">{{ statusText(row.status) }}</el-tag>
					</template>
				</el-table-column>
				<el-table-column label="提交时间" min-width="175">
					<template #default="{ row }">{{ formatDateTime(row.createTime) }}</template>
				</el-table-column>
				<el-table-column label="审批时间" min-width="175">
					<template #default="{ row }">{{ formatDateTime(row.reviewTime) }}</template>
				</el-table-column>
				<el-table-column label="审批意见" min-width="220" show-overflow-tooltip>
					<template #default="{ row }">{{ row.reviewRemark || '-' }}</template>
				</el-table-column>
				<el-table-column label="文件有效期" min-width="175">
					<template #default="{ row }">
						<span v-if="row.requestType === 1">{{ formatDateTime(row.expireTime) }}</span>
						<span v-else>-</span>
					</template>
				</el-table-column>
				<el-table-column label="处理结果" width="120">
					<template #default="{ row }">
						<template v-if="row.requestType === 1">
							<el-tag v-if="row.canDownload" type="success">可下载</el-tag>
							<el-tag v-else-if="isExpired(row)" type="info">已过期</el-tag>
							<el-tag v-else-if="Number(row.status) === 5" type="danger">生成失败</el-tag>
							<span v-else>-</span>
						</template>
						<el-tag v-else-if="Number(row.status) === 4" type="success">已生效</el-tag>
						<span v-else>-</span>
					</template>
				</el-table-column>
				<el-table-column label="操作" width="120" fixed="right">
					<template #default="{ row }">
						<el-button
							v-if="row.requestType === 1"
							v-auth="'xinyi:client:data-request'"
							link
							type="primary"
							:disabled="!row.canDownload"
							:loading="downloadingId === row.id"
							@click="download(row)"
						>
							下载
						</el-button>
						<span v-else>-</span>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientData">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import type { FormInstance, FormRules } from 'element-plus';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi, type XinyiClientDataRequest } from '/@/api/xinyi/modules/client';
import type { XinyiId, XinyiRecord } from '/@/api/xinyi';
import { downloadStreamFile } from '/@/utils/download';

const formRef = ref<FormInstance>();
const form = reactive({ requestType: 1, reason: '' });
const rules: FormRules = {
	requestType: [{ required: true, message: '请选择申请类型', trigger: 'change' }],
	reason: [
		{ required: true, message: '请填写申请原因', trigger: 'blur' },
		{ min: 5, max: 512, message: '申请原因需为 5 至 512 个字', trigger: 'blur' },
	],
};
const rows = ref<XinyiClientDataRequest[]>([]);
const privacyReport = ref<XinyiRecord>();
const loading = ref(false);
const submitting = ref(false);
const downloadingId = ref<XinyiId | null>(null);

const load = async () => {
	loading.value = true;
	try {
		const [listData, reportData] = await Promise.all([
			clientApi.dataRequestList(),
			clientApi.privacyReport().catch(() => undefined),
		]);
		rows.value = listData ?? [];
		privacyReport.value = reportData;
	} finally {
		loading.value = false;
	}
};

const exportPrivacyReport = () => {
	if (!privacyReport.value) return;
	const blob = new Blob([JSON.stringify(privacyReport.value, null, 2)], { type: 'application/json;charset=utf-8' });
	const url = URL.createObjectURL(blob);
	const anchor = document.createElement('a');
	anchor.href = url;
	anchor.download = `xinyi-privacy-report-${privacyReport.value.participantNo || 'self'}.json`;
	anchor.click();
	URL.revokeObjectURL(url);
};

const confirmSensitiveRequest = async () => {
	if (form.requestType === 2) {
		await ElMessageBox.confirm(
			'审批通过后，系统将撤回与您身份直接绑定的信息并在 48 小时内完成清除停用。该操作不能通过页面撤销。',
			'确认提交删除申请',
			{ type: 'warning', confirmButtonText: '继续提交', cancelButtonText: '取消' }
		);
	}
	if (form.requestType === 3) {
		await ElMessageBox.confirm(
			'审批通过后，您的研究参与状态将变更为已退出，个人训练计划将停用。',
			'确认提交退出申请',
			{ type: 'warning', confirmButtonText: '继续提交', cancelButtonText: '取消' }
		);
	}
};

const submit = async () => {
	const valid = await formRef.value?.validate().catch(() => false);
	if (!valid) return;

	try {
		await confirmSensitiveRequest();
	} catch {
		return;
	}

	submitting.value = true;
	try {
		await clientApi.submitDataRequest({ requestType: form.requestType, reason: form.reason.trim() });
		ElMessage.success('申请已提交，可在下方查看处理进度');
		form.reason = '';
		formRef.value?.clearValidate();
		await load();
	} finally {
		submitting.value = false;
	}
};

const download = async (row: XinyiClientDataRequest) => {
	if (!row.canDownload) return;
	downloadingId.value = row.id;
	try {
		const response = await clientApi.downloadDataRequest(row.id);
		downloadStreamFile(response, `xinyi-personal-data-${row.id}.csv`);
	} finally {
		downloadingId.value = null;
	}
};

const requestTypeTexts: Record<number, string> = { 1: '导出个人数据', 2: '删除个人数据', 3: '退出研究' };
const requestTypeText = (requestType: number) => requestTypeTexts[requestType] ?? `未知类型(${requestType})`;
const requestTypeTag = (requestType: number) => {
	if (requestType === 2) return 'danger';
	if (requestType === 3) return 'warning';
	return 'primary';
};
const statusTexts: Record<number, string> = { 0: '待审核', 1: '已通过', 2: '已拒绝', 3: '处理中', 4: '已完成', 5: '已关闭' };
const statusText = (status: number) => statusTexts[Number(status)] ?? `未知状态(${status})`;
const statusTag = (status: number) => {
	if (Number(status) === 4) return 'success';
	if (Number(status) === 2 || Number(status) === 5) return 'danger';
	if (Number(status) === 3) return 'warning';
	if (Number(status) === 1) return 'primary';
	return 'info';
};

const dateTimeFormatter = new Intl.DateTimeFormat('zh-CN', {
	year: 'numeric',
	month: '2-digit',
	day: '2-digit',
	hour: '2-digit',
	minute: '2-digit',
	second: '2-digit',
	hour12: false,
});
const formatDateTime = (value?: string | null) => {
	if (!value) return '-';
	const date = new Date(value);
	return Number.isNaN(date.getTime()) ? value : dateTimeFormatter.format(date);
};
const isExpired = (row: XinyiClientDataRequest) => {
	if (row.requestType !== 1 || Number(row.status) !== 4 || !row.expireTime) return false;
	const expireAt = new Date(row.expireTime).getTime();
	return !Number.isNaN(expireAt) && expireAt <= Date.now();
};

onMounted(load);
</script>

<style scoped>
.xy-data-alert {
	margin-bottom: 20px;
}

.xy-data-form {
	max-width: 720px;
}

.xy-record-section {
	margin-top: 20px;
}

.xy-record-toolbar {
	display: flex;
	align-items: center;
	justify-content: space-between;
	gap: 16px;
	margin-bottom: 14px;
	color: var(--el-text-color-secondary);
	font-size: 13px;
}
</style>
