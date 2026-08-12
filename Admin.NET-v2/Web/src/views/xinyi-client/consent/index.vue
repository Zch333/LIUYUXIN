<template>
	<ClientLayout>
		<XinyiSection title="知情同意" subtitle="请阅读项目说明、数据使用范围、退出和删除权利。">
			<el-alert v-if="template?.versionWarning" class="consent-alert" :type="template.isExpired ? 'warning' : 'info'" show-icon :title="template.versionWarning" />
			<el-scrollbar height="420px">
				<div class="consent-content">{{ template?.content ?? '暂无启用模板，请联系项目管理员。' }}</div>
			</el-scrollbar>
			<el-checkbox v-model="confirmed">我已阅读并理解，确认签署</el-checkbox>
			<el-button v-auth="'xinyi:client:view'" type="primary" :disabled="!confirmed || !template" :loading="saving" @click="sign">签署</el-button>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientConsent">
/**
 * 学生端知情同意签署页面。
 *
 * 🧠 知情同意（Informed Consent）是伦理合规的核心环节：
 * - 学生首次登录后必须先完成知情同意，才能进入正式训练
 * - 页面展示项目说明、数据使用范围、退出和删除权利等关键信息
 * - 学生勾选"我已阅读并理解"后才能签署
 *
 * 🎯 合规要求（BLUE.MD 8.1）：
 * - 知情同意必须包含：项目目的、训练内容、测评内容、数据采集范围、退出权利等
 * - 未成年人需要额外监护人授权（GuardianConsent）
 * - 签署后生成签署记录，作为伦理审查的审计证据
 *
 * 🎯 模板版本控制：
 * 模板可能更新（如研究方案修订），后端返回 versionWarning 提示学生版本变化。
 * isExpired 表示模板已过期，需要重新签署。
 *
 * 📘 Vue 3 语法：
 * - `el-scrollbar` 提供可滚动区域，展示长篇知情同意文本
 * - `white-space: pre-wrap` 保留文本中的换行符
 */
import { ElMessage } from 'element-plus';
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
import { clientApi, type XinyiClientConsent } from '/@/api/xinyi';
import { useXinyiClient } from '/@/stores/xinyiClient';

const router = useRouter();
const clientStore = useXinyiClient();
/** 知情同意模板数据（含内容、版本警告、是否过期） */
const template = ref<XinyiClientConsent>();
/** 学生是否已勾选"我已阅读并理解" */
const confirmed = ref(false);
/** 签署操作进行中标记 */
const saving = ref(false);

/** 签署知情同意：校验模板存在 → 调 API 签署 → 跳转今日任务页 */
const sign = async () => {
	saving.value = true;
	try {
		if (!template.value?.templateId) throw new Error('知情同意模板不存在');
		await clientApi.signConsent({ templateId: template.value.templateId, confirmed: confirmed.value });
		ElMessage.success('知情同意已签署');
		router.push('/xinyi/client/today');
	} finally {
		saving.value = false;
	}
};

/** 页面挂载时加载当前启用的知情同意模板 */
onMounted(async () => {
	template.value = await clientApi.currentConsent();
	// 将模板 ID 存入 store，供后续门控判断使用
	clientStore.setToday({ currentConsentTemplateId: template.value.templateId });
});
</script>

<style scoped>
.consent-alert {
	margin-bottom: 12px;
}

.consent-content {
	white-space: pre-wrap;
	line-height: 1.8;
}
</style>
