<template>
	<TeacherLayout>
		<XinyiSection title="风险处理" subtitle="处理意见必须留痕，建议行动保持非诊断化。">
			<el-form :model="form" label-width="120px">
				<el-form-item label="当前预警">
					<div v-if="form.alertId" class="selected-alert">
						<el-tag type="warning">#{{ form.alertId }}</el-tag>
						<span>{{ selectedParticipantNo || '已选择待处理预警' }}</span>
						<el-button link type="primary" @click="clearAlert">重新选择</el-button>
					</div>
					<el-alert v-else type="warning" title="请从下方复查提醒列表选择预警，或从关注名单进入处理。" :closable="false" show-icon />
				</el-form-item>
				<el-form-item label="处理方式">
					<el-select v-model="form.followupMethod" placeholder="请选择处理方式" style="width: 240px">
						<el-option v-for="item in followupMethodOptions" :key="item.value" :label="item.label" :value="item.value" />
					</el-select>
				</el-form-item>
				<el-form-item label="处理摘要"><el-input v-model="form.interviewSummary" type="textarea" /></el-form-item>
				<el-form-item label="复查天数"><el-input-number v-model="form.recheckDays" :min="1" :max="90" /></el-form-item>
				<el-form-item label="是否转介"><el-switch v-model="form.isReferralTriggered" /></el-form-item>
				<el-form-item v-if="form.isReferralTriggered" label="转介去向"><el-input v-model="form.referralTo" /></el-form-item>
				<el-form-item>
					<el-button v-auth="'xinyi:teacher:risk-handle'" type="primary" :loading="submitting" @click="submit">提交处理</el-button>
				</el-form-item>
			</el-form>
			<el-table class="mt16" :data="reminders" border>
				<el-table-column prop="participantNo" label="匿名编号" min-width="140" />
				<el-table-column prop="riskLevel" label="风险等级" width="110" />
				<el-table-column prop="recheckTime" label="复查时间" min-width="170" />
				<el-table-column prop="overdueDays" label="逾期天数" width="110" />
				<el-table-column prop="suggestedAction" label="建议行动" min-width="220" />
				<el-table-column label="操作" width="110" fixed="right">
					<template #default="{ row }">
						<el-button link type="primary" @click="fillAlert(row)">处理</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>
	</TeacherLayout>
</template>

<script lang="ts" setup name="xinyiTeacherRiskHandle">
import { onMounted, reactive, ref } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage } from 'element-plus';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { teacherApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

const route = useRoute();
const form = reactive({ alertId: 0 as XinyiId, followupMethod: null as number | null, interviewSummary: '', isReferralTriggered: false, referralTo: '', recheckDays: 7 });
const reminders = ref<XinyiRecord[]>([]);
const selectedParticipantNo = ref('');
const submitting = ref(false);
const followupMethodOptions = [
	{ label: '面谈随访', value: 1 },
	{ label: '电话/线上沟通', value: 2 },
	{ label: '家校沟通', value: 3 },
	{ label: '校内转介', value: 4 },
	{ label: '外部专业转介', value: 5 },
];
const loadReminders = async () => {
	reminders.value = (await teacherApi.recheckReminders(14)) ?? [];
};

const fillAlert = (row: XinyiRecord) => {
	const alertId = tryLosslessXinyiId(row.alertId ?? row.id);
	if (alertId) form.alertId = alertId;
	selectedParticipantNo.value = String(row.participantNo ?? '');
	form.interviewSummary = String(row.suggestedAction ?? form.interviewSummary ?? '');
};

const fillAlertFromRoute = () => {
	const alertId = tryLosslessXinyiId(route.query.alertId);
	if (!alertId) return;
	form.alertId = alertId;
	selectedParticipantNo.value = String(route.query.participantNo ?? '');
	form.interviewSummary = String(route.query.suggestedAction ?? form.interviewSummary ?? '');
};

const clearAlert = () => {
	form.alertId = 0;
	selectedParticipantNo.value = '';
};

const submit = async () => {
	if (!form.alertId) return ElMessage.warning('请先选择待处理预警');
	if (!form.followupMethod) return ElMessage.warning('请选择处理方式');
	if (!form.interviewSummary.trim()) return ElMessage.warning('请填写处理摘要');
	if (form.isReferralTriggered && !form.referralTo.trim()) return ElMessage.warning('启动转介时请填写转介去向');
	submitting.value = true;
	try {
		await teacherApi.handleRisk({ ...form });
		ElMessage.success('风险处理已记录');
		await loadReminders();
	} catch {
		ElMessage.error('风险处理提交失败，请稍后重试');
	} finally {
		submitting.value = false;
	}
};

onMounted(async () => {
	await loadReminders();
	fillAlertFromRoute();
});
</script>

<style scoped>
.mt16 {
	margin-top: 16px;
}

.selected-alert {
	display: inline-flex;
	align-items: center;
	gap: 8px;
}
</style>
