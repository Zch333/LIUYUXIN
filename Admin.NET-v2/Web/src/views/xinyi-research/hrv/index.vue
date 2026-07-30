<template>
	<ResearchLayout>
		<XinyiSection title="HRV 生理记录" subtitle="WEB 手工填入（当前无法设备直连）。优先粘贴 RR 间期，系统即时预览并以后端复算入库。">
			<el-alert
				type="info"
				:closable="false"
				show-icon
				title="HRV 仅供研究分析，非诊断依据；须被试已完成知情同意。学生端仅见「已记录/未记录」。"
				style="margin-bottom: 12px"
			/>

			<el-form :model="form" label-width="120px" style="max-width: 760px" class="xy-hrv-form">
				<el-form-item label="项目ID">
					<XinyiIdInput v-model="form.projectId" placeholder="项目ID" @change="loadParticipants" />
				</el-form-item>
				<el-form-item label="被试">
					<el-select v-model="form.participantId" filterable placeholder="选择被试编号" style="width: 100%">
						<el-option v-for="p in participants" :key="p.id" :label="p.participantNo" :value="p.id" />
					</el-select>
				</el-form-item>
				<el-form-item label="采集阶段">
					<el-radio-group v-model="form.phase">
						<el-radio value="rest">静息基线</el-radio>
						<el-radio value="training">训练中</el-radio>
					</el-radio-group>
				</el-form-item>
				<el-form-item label="RR 间期(ms)">
					<el-input
						v-model="form.rrText"
						type="textarea"
						:rows="4"
						placeholder="粘贴 RR 间期序列，毫秒，如：820, 812, 835, 800 ..."
						@input="preview"
					/>
					<div v-if="form.rrText" class="xy-hrv-preview">
						<el-tag>MeanHR {{ metrics.meanHr }} bpm</el-tag>
						<el-tag type="success">SDNN {{ metrics.sdnn }} ms</el-tag>
						<el-tag type="success">RMSSD {{ metrics.rmssd }} ms</el-tag>
						<el-tag type="success">pNN50 {{ metrics.pnn50 }} %</el-tag>
						<el-tag type="warning">有效 {{ metrics.acceptedCount }}/{{ metrics.sampleCount }}，伪迹率 {{ (metrics.artifactRatio * 100).toFixed(1) }}%</el-tag>
					</div>
				</el-form-item>
				<el-divider>或：无 RR 时仅录外部已算指标</el-divider>
				<el-form-item label="MeanHR / SDNN">
					<el-input-number v-model="form.meanHr" :min="0" :precision="2" :disabled="!!form.rrText" />
					<el-input-number v-model="form.sdnn" :min="0" :precision="2" :disabled="!!form.rrText" style="margin-left: 8px" />
				</el-form-item>
				<el-form-item label="RMSSD / pNN50">
					<el-input-number v-model="form.rmssd" :min="0" :precision="2" :disabled="!!form.rrText" />
					<el-input-number v-model="form.pnn50" :min="0" :max="100" :precision="2" :disabled="!!form.rrText" style="margin-left: 8px" />
				</el-form-item>
				<el-form-item label="设备 / 备注">
					<el-input v-model="form.deviceModel" placeholder="如 Polar H10" style="width: 200px" />
					<el-input v-model="form.note" placeholder="备注" style="width: 260px; margin-left: 8px" />
				</el-form-item>
				<el-form-item>
					<el-button type="primary" :loading="saving" @click="submit">保存 HRV 记录</el-button>
					<el-button @click="reloadList">刷新列表</el-button>
				</el-form-item>
			</el-form>

			<el-table v-loading="loading" :data="rows" border stripe style="margin-top: 16px">
				<el-table-column type="index" label="序号" width="70" />
				<el-table-column prop="participantNo" label="被试编号" min-width="120" />
				<el-table-column prop="phase" label="阶段" width="100" />
				<el-table-column prop="meanHr" label="MeanHR" width="100" />
				<el-table-column prop="sdnn" label="SDNN" width="90" />
				<el-table-column prop="rmssd" label="RMSSD" width="90" />
				<el-table-column prop="pnn50" label="pNN50" width="90" />
				<el-table-column prop="captureSource" label="来源" width="120" />
				<el-table-column prop="captureTime" label="采集时间" min-width="170" />
			</el-table>
			<el-pagination
				class="xy-pager"
				background
				layout="total, prev, pager, next"
				:total="total"
				:current-page="query.page"
				:page-size="query.pageSize"
				@current-change="onPage"
			/>
		</XinyiSection>
	</ResearchLayout>
</template>

<script lang="ts" setup name="xinyiResearchHrv">
import { onMounted, reactive, ref } from 'vue';
import { ElMessage } from 'element-plus';
import ResearchLayout from '/@/layouts/ResearchLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { researchApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { requireLosslessXinyiId } from '/@/utils/xinyi-id';
import { useXinyiResearch } from '/@/stores/xinyiResearch';
import { computeHrvFromText, type HrvResult } from '/@/training-engine/core/hrv-metrics';
import { useXinyiErrorBoundary } from '/@/composables/useXinyiErrorBoundary';

const researchStore = useXinyiResearch();
const { wrap } = useXinyiErrorBoundary('hrv');
const participants = ref<{ id: XinyiId; participantNo: string }[]>([]);
const rows = ref<XinyiRecord[]>([]);
const total = ref(0);
const loading = ref(false);
const saving = ref(false);
const metrics = ref<HrvResult>({ meanHr: 0, sdnn: 0, rmssd: 0, pnn50: 0, sampleCount: 0, acceptedCount: 0, artifactRatio: 0 });
const form = reactive({
	projectId: researchStore.projectId as XinyiId | undefined,
	participantId: undefined as XinyiId | undefined,
	phase: 'rest',
	rrText: '',
	meanHr: 0,
	sdnn: 0,
	rmssd: 0,
	pnn50: 0,
	deviceModel: '',
	note: '',
});
const query = reactive({ page: 1, pageSize: 20, projectId: researchStore.projectId as XinyiId | undefined });

const preview = () => {
	metrics.value = computeHrvFromText(form.rrText);
};

const loadParticipants = async () => {
	if (!form.projectId) return;
	const page = await researchApi.participantPage({ page: 1, pageSize: 200, projectId: form.projectId });
	participants.value = (page?.items ?? []).map((p: XinyiRecord) => ({
		id: requireLosslessXinyiId(p.id, 'participantId'),
		participantNo: String(p.participantNo ?? p.id),
	}));
};

const reloadList = async () => {
	loading.value = true;
	await wrap(async () => {
		const page = await researchApi.hrvPage({
			page: query.page,
			pageSize: query.pageSize,
			projectId: form.projectId ?? query.projectId ?? null,
		});
		rows.value = page?.items ?? [];
		total.value = page?.total ?? 0;
	}, '加载 HRV 列表失败');
	loading.value = false;
};

const onPage = (p: number) => {
	query.page = p;
	void reloadList();
};

const submit = async () => {
	if (!form.participantId) return ElMessage.warning('请先选择被试');
	if (!form.rrText && !(form.meanHr && form.sdnn && form.rmssd && form.pnn50)) {
		return ElMessage.warning('请粘贴 RR 序列，或完整填写四项指标');
	}
	saving.value = true;
	const ok = await wrap(async () => {
		await researchApi.enterHrvManually({
			participantId: form.participantId,
			phase: form.phase,
			rrText: form.rrText || undefined,
			meanHr: form.rrText ? undefined : form.meanHr,
			sdnn: form.rrText ? undefined : form.sdnn,
			rmssd: form.rrText ? undefined : form.rmssd,
			pnn50: form.rrText ? undefined : form.pnn50,
			deviceModel: form.deviceModel || undefined,
			note: form.note || undefined,
		});
		ElMessage.success('HRV 记录已保存');
		form.rrText = '';
		await reloadList();
	}, '保存 HRV 失败');
	saving.value = false;
	return ok;
};

onMounted(async () => {
	await loadParticipants();
	await reloadList();
});
</script>

<style scoped>
.xy-hrv-preview {
	display: flex;
	flex-wrap: wrap;
	gap: 8px;
	margin-top: 8px;
}
.xy-pager {
	margin-top: 12px;
	justify-content: flex-end;
}
</style>
