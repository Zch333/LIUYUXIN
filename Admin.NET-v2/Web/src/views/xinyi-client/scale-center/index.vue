<template>
	<ClientLayout>
		<XinyiSection title="测评中心" subtitle="测评反馈仅用于自我观察，不构成诊断。">
			<el-table :data="scales" border>
				<el-table-column prop="name" label="量表" min-width="200" />
				<el-table-column prop="code" label="编号" width="140" />
				<el-table-column label="时点" width="110">
					<template #default="{ row }">{{ formatTimePoint(Number(row.timePoint)) }}</template>
				</el-table-column>
				<el-table-column prop="questionCount" label="题目数" width="100" />
				<el-table-column label="操作" width="140">
					<template #default="{ row }">
						<el-button v-auth="'xinyi:client:scale'" type="primary" link @click="openScale(row)">开始作答</el-button>
					</template>
				</el-table-column>
			</el-table>
		</XinyiSection>

		<el-dialog v-model="dialog" :title="detail?.name ?? '量表作答'" width="720px" :close-on-click-modal="false" @closed="resetDialog">
			<el-alert v-if="detail?.instruction" type="info" show-icon :title="detail.instruction" :closable="false" class="dialog-alert" />
			<el-scrollbar max-height="420px">
				<div v-for="(q, qi) in detail?.questions ?? []" :key="q.questionId" class="question-block">
					<div class="question-title">{{ qi + 1 }}. {{ q.questionText }}</div>
					<el-radio-group v-model="answers[q.questionId]" class="option-group">
						<el-radio v-for="opt in q.options" :key="opt.optionId" :value="opt.optionId" class="option-item">
							{{ opt.optionText }}
						</el-radio>
					</el-radio-group>
				</div>
			</el-scrollbar>
			<template #footer>
				<el-button @click="dialog = false">取消</el-button>
				<el-button :disabled="!detail" @click="saveDraft">暂存</el-button>
				<el-button v-auth="'xinyi:client:scale:submit'" type="primary" :loading="submitting" :disabled="!allAnswered" @click="submit">提交答卷</el-button>
			</template>
		</el-dialog>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientScaleCenter">
import { ElMessage } from 'element-plus';
import { computed, onMounted, ref } from 'vue';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';

interface ScaleOption {
	optionId: XinyiId;
	optionText: string;
	score: number;
}

interface ScaleQuestion {
	questionId: XinyiId;
	questionText: string;
	options: ScaleOption[];
}

type ScaleDetail = XinyiRecord & {
	scaleId: XinyiId;
	timePoint: number;
	name?: string;
	instruction?: string;
	questions: ScaleQuestion[];
};

const draftTtlMs = 7 * 24 * 60 * 60 * 1000;
const scales = ref<XinyiRecord[]>([]);
const dialog = ref(false);
const submitting = ref(false);
const detail = ref<ScaleDetail>();
const answers = ref<Record<string, XinyiId>>({});

const allAnswered = computed(() => {
	const questions = detail.value?.questions ?? [];
	return questions.length > 0 && questions.every((q) => answers.value[q.questionId] != null);
});

const formatTimePoint = (timePoint: number) => {
	const labels: Record<number, string> = {
		0: 'T0 基线',
		1: '每周小测',
		2: 'T1 中测',
		3: 'T2 后测',
		4: 'T3 随访',
		5: '体验反馈',
	};
	return labels[timePoint] ?? `时点${timePoint}`;
};

const draftKey = (scaleId: XinyiId, timePoint: number) => `xinyi-scale-draft:${scaleId}:${timePoint}`;

const loadDraft = (scaleId: XinyiId, timePoint: number) => {
	const key = draftKey(scaleId, timePoint);
	const raw = localStorage.getItem(key);
	if (!raw) return {};
	try {
		const draft = JSON.parse(raw);
		if (Date.now() - draft.savedAt > draftTtlMs) {
			localStorage.removeItem(key);
			return {};
		}
		return draft.answers ?? {};
	} catch {
		localStorage.removeItem(key);
		return {};
	}
};

const clearDraft = (scaleId: XinyiId, timePoint: number) => localStorage.removeItem(draftKey(scaleId, timePoint));

const load = async () => (scales.value = await clientApi.scaleTodo());

const openScale = async (row: XinyiRecord) => {
	const scaleId = tryLosslessXinyiId(row.scaleId ?? row.id);
	const timePoint = Number(row.timePoint);
	if (!scaleId || !Number.isFinite(timePoint)) {
		ElMessage.error('测评待办数据不完整，请刷新后重试');
		return;
	}
	detail.value = {
		...((await clientApi.scaleDetail(scaleId)) as ScaleDetail),
		scaleId,
		timePoint,
	};
	answers.value = loadDraft(scaleId, timePoint);
	dialog.value = true;
};

const resetDialog = () => {
	detail.value = null;
	answers.value = {};
};

const saveDraft = () => {
	if (!detail.value?.scaleId) return;
	localStorage.setItem(draftKey(detail.value.scaleId, detail.value.timePoint), JSON.stringify({ savedAt: Date.now(), answers: answers.value }));
	ElMessage.success('测评进度已暂存');
};

const submit = async () => {
	const currentDetail = detail.value;
	if (!currentDetail || !allAnswered.value) {
		ElMessage.warning('请完成全部题目后再提交');
		return;
	}
	const questions = currentDetail.questions;
	const payload = {
		scaleId: currentDetail.scaleId,
		timePoint: currentDetail.timePoint,
		answers: questions.map((q) => ({ questionId: q.questionId, optionId: answers.value[q.questionId] })),
	};
	submitting.value = true;
	try {
		await clientApi.submitScale(payload);
		clearDraft(payload.scaleId, payload.timePoint);
		ElMessage.success('已完成本次测评。建议保持规律训练和休息。');
		dialog.value = false;
		await load();
	} finally {
		submitting.value = false;
	}
};

onMounted(load);
</script>

<style scoped lang="scss">
.dialog-alert {
	margin-bottom: 12px;
}
.question-block {
	margin-bottom: 20px;
}
.question-title {
	font-size: 15px;
	font-weight: 500;
	margin-bottom: 8px;
}
.option-group {
	display: flex;
	flex-direction: column;
	gap: 6px;
}
.option-item {
	margin-right: 0;
}
</style>
