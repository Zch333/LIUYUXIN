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
/**
 * 教师端关注名单页面。
 *
 * 🧠 页面职责：
 * - 展示授权班级内触发风险预警的被试列表（仅摘要，不展示敏感量表明细）
 * - 提供"处理"（进入风险处理页）和"转介"（创建心理转介记录）操作入口
 * - 接收实时风险预警推送，自动刷新列表
 *
 * 🎯 隐私保护：
 * 非诊断化红线——页面不展示敏感量表明细，仅显示匿名编号、风险等级、建议行动等摘要信息。
 * 教师无法看到具体的心理量表得分，只能看到"需要关注"的提示。
 *
 * 🎯 数据范围控制：
 * 教师只能查询自己授权班级的风险名单，后端通过 ABAC 校验保证行级安全。
 *
 * 📘 Vue 3 语法：
 * - `tryLosslessXinyiId` 将可能来自路由/表格的 ID 安全转为无损字符串
 * - `useXinyiRiskHub` 是自定义组合式函数，封装 SignalR 连接逻辑
 */
import { reactive, ref } from 'vue';
import { ElMessage, ElNotification } from 'element-plus';
import { useRouter } from 'vue-router';
import TeacherLayout from '/@/layouts/TeacherLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import XinyiIdInput from '/@/components/xinyi/XinyiIdInput.vue';
import { teacherApi, type XinyiId, type XinyiRecord } from '/@/api/xinyi';
import { tryLosslessXinyiId } from '/@/utils/xinyi-id';
import { isXinyiRiskNotificationTitle, useXinyiRiskHub } from '/@/composables/xinyi/useXinyiRiskHub';

/** 风险名单行数据类型（扩展 XinyiRecord，补充业务字段类型） */
interface XinyiClassRiskRow extends XinyiRecord {
	participantId?: XinyiId;
	participantNo?: string;
	alertId?: XinyiId;
	suggestedAction?: string;
	lastTrainingDate?: string;
}

const router = useRouter();
/** 当前查询的班级 ID（教师输入） */
const classId = ref<XinyiId>();
/** 加载状态标记 */
const loading = ref(false);
/** 风险名单数据 */
const rows = ref<XinyiClassRiskRow[]>([]);
/** 转介记录弹窗显示标记 */
const referralDialogVisible = ref(false);
/** 转介记录保存中标记 */
const savingReferral = ref(false);
/** 转介记录表单：被试 ID、匿名编号、转介去向、转介说明 */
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
		const result = (await teacherApi.classRiskList(classId.value)) as XinyiClassRiskRow[] | null;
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
		await teacherApi.createReferral({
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
