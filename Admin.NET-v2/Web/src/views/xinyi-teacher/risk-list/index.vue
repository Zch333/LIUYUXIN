<template>
	<TeacherLayout>
		<XinyiSection title="关注名单" subtitle="不展示敏感量表明细，仅显示授权范围内的风险摘要。">
			<el-form inline>
				<el-form-item label="班级ID"><XinyiIdInput v-model="classId" placeholder="班级ID" /></el-form-item>
				<el-button v-auth="'xinyi:teacher:risk-view'" type="primary" :loading="loading" @click="load">查询</el-button>
			</el-form>
			<el-table v-loading="loading" :data="rows" border>
				<el-table-column prop="participantNo" label="匿名编号" />
				<el-table-column prop="riskLevel" label="风险等级" width="120" />
				<el-table-column prop="status" label="状态" width="140" />
				<el-table-column prop="finishedSessionCount" label="完成训练" width="120" />
				<el-table-column prop="lastTrainingDate" label="最近训练" width="180" />
				<el-table-column prop="suggestedAction" label="建议行动" min-width="240" show-overflow-tooltip />
				<el-table-column label="操作" width="120" fixed="right">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:teacher:risk-handle'" link type="primary" @click="openHandle(row)">处理</el-button>
						<el-button v-auth="'xinyi:teacher:referral'" link type="primary" @click="openReferral(row)">转介</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>

		<el-dialog v-model="referralDialogVisible" title="创建转介记录" width="520px">
			<el-form :model="referralForm" label-width="92px">
				<el-form-item label="匿名编号">
					<el-input :model-value="referralForm.participantNo" disabled />
				</el-form-item>
				<el-form-item label="转介去向">
					<el-input v-model="referralForm.referralTo" maxlength="128" placeholder="如学校心理中心、合作机构等" />
				</el-form-item>
				<el-form-item label="转介说明">
					<el-input v-model="referralForm.remark" type="textarea" maxlength="512" show-word-limit />
				</el-form-item>
			</el-form>
			<template #footer>
				<el-button @click="referralDialogVisible = false">取消</el-button>
				<el-button type="primary" :loading="savingReferral" @click="submitReferral">保存</el-button>
			</template>
		</el-dialog>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherRiskList">
import { reactive, ref } from 'vue';
import { ElMessage, ElNotification } from 'element-plus';
import { useRouter } from 'vue-router';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { xinyiApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';
import { isXinyiRiskNotificationTitle, useXinyiRiskHub } from '/@/composables/xinyi/useXinyiRiskHub';

interface XinyiClassRiskRow extends XinyiRecord {
	participantId?: XinyiId;
	participantNo?: string;
	alertId?: XinyiId;
	suggestedAction?: string;
	lastTrainingDate?: string;
}

const router = useRouter();
const classId = ref<XinyiId>();
const loading = ref(false);
const rows = ref<XinyiClassRiskRow[]>([]);
const referralDialogVisible = ref(false);
const savingReferral = ref(false);
const referralForm = reactive({
	participantId: 0 as XinyiId,
	participantNo: '',
	referralTo: '',
	remark: '',
});

const load = async () => {
	if (!classId.value) {
		ElMessage.warning('请先输入班级ID');
		return;
	}
	loading.value = true;
	try {
		const result = (await xinyiApi.classRiskList(classId.value)) as XinyiClassRiskRow[] | null;
		rows.value = (result ?? []).map((item) => ({
			...item,
			lastTrainingDate: item.lastTrainingDate ? String(item.lastTrainingDate).slice(0, 10) : '-',
		}));
	} finally {
		loading.value = false;
	}
};

const openReferral = (row: XinyiClassRiskRow) => {
	const participantId = tryLosslessXinyiId(row.participantId);
	if (!participantId) {
		ElMessage.warning('当前记录缺少被试信息');
		return;
	}
	referralForm.participantId = participantId;
	referralForm.participantNo = String(row.participantNo ?? '');
	referralForm.referralTo = '';
	referralForm.remark = String(row.suggestedAction ?? '');
	referralDialogVisible.value = true;
};

const openHandle = (row: XinyiClassRiskRow) => {
	const alertId = tryLosslessXinyiId(row.alertId);
	const participantId = tryLosslessXinyiId(row.participantId);
	if (!participantId) {
		ElMessage.warning('当前记录缺少被试信息');
		return;
	}
	router.push({
		path: '/xinyi/teacher/risk-handle',
		query: {
			...(alertId ? { alertId } : {}),
			participantId,
			participantNo: String(row.participantNo ?? ''),
			suggestedAction: String(row.suggestedAction ?? ''),
		},
	});
};

const submitReferral = async () => {
	const participantId = tryLosslessXinyiId(referralForm.participantId);
	if (!participantId) {
		ElMessage.warning('当前记录缺少被试信息');
		return;
	}
	if (!referralForm.referralTo.trim() || !referralForm.remark.trim()) {
		ElMessage.warning('请填写转介去向和说明');
		return;
	}
	savingReferral.value = true;
	try {
		await xinyiApi.createReferral({
			participantId,
			referralTo: referralForm.referralTo,
			remark: referralForm.remark,
		});
		ElMessage.success('转介记录已创建');
		referralDialogVisible.value = false;
	} finally {
		savingReferral.value = false;
	}
};

const onRiskMessage = async (message: XinyiRecord) => {
	const title = String(message.title ?? message.Title ?? '');
	if (!isXinyiRiskNotificationTitle(title)) return;
	ElNotification({ title, message: String(message.message ?? message.Message ?? '请及时处理风险预警。'), type: 'warning', position: 'bottom-right' });
	if (classId.value) await load();
};

useXinyiRiskHub(onRiskMessage);
</script>
