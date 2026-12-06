<template>
	<ClientLayout>
		<XinyiSection title="帮助与心理支持" subtitle="训练反馈仅用于专注力与情绪自我观察，不构成医学诊断；如持续不适，请及时联系学校心理中心。">
			<el-alert
				title="校心理健康教育与咨询中心热线：0531-86180038（伦理审查批件号：SDNU2025-011-PSY）"
				type="warning"
				:closable="false"
				show-icon
				class="xy-help-alert"
			/>
			<el-row :gutter="16">
				<el-col :xs="24" :md="8">
					<el-card shadow="never">
						<template #header>训练前 · 环境准备</template>
						保持安静环境，确认键盘、全屏与网络状态稳定；建议每日利用课间或自习间隙进行 5 分钟微训练。
					</el-card>
				</el-col>
				<el-col :xs="24" :md="8">
					<el-card shadow="never">
						<template #header>训练中 · 动态安全阀</template>
						若连续感到疲惫或提示“星球需要充能”，可随时暂停并跟随 5 秒正念呼吸动画放松，必要时休息 1 天。
					</el-card>
				</el-col>
				<el-col :xs="24" :md="8">
					<el-card shadow="never">
						<template #header>训练后 · 数据与隐私权</template>
						所有训练和量表反馈仅作自我观察；你可随时在“个人数据管理”中查看《个人信息处理报告》或申请退出/删除。
					</el-card>
				</el-col>
			</el-row>

			<el-card shadow="never" class="xy-crisis-card">
				<template #header>三级关怀与心理支持通道</template>
				<el-descriptions :column="1" border>
					<el-descriptions-item label="一级关怀（日常疲惫 / 轻度波动）">
						优先使用 5 秒正念呼吸放松、减少当日训练强度，或联系校心理中心热线 <strong>0531-86180038</strong> 获取自助建议。
					</el-descriptions-item>
					<el-descriptions-item label="二级支持（持续高负荷 / 量表显著升高）">
						平台将通过合规通道通知授权心理教师开展温和回访与面谈评估，协助安排针对性校园心理支持。
					</el-descriptions-item>
					<el-descriptions-item label="三级紧急转介（强烈情绪危机）">
						如出现极度痛苦或危机想法，请立即拨打校心理中心 <strong>0531-86180038</strong>、联系辅导员，或拨打全国心理援助热线 <strong>12356</strong> / 紧急救助 <strong>120</strong>。
					</el-descriptions-item>
				</el-descriptions>
			</el-card>
		</XinyiSection>
	</ClientLayout>
</template>

<script lang="ts" setup name="xinyiClientHelp">
import ClientLayout from '/@/layouts/ClientLayout.vue';
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
</script>

<style scoped>
.xy-help-alert {
	margin-bottom: 16px;
}

.xy-crisis-card {
	margin-top: 16px;
}
</style>
