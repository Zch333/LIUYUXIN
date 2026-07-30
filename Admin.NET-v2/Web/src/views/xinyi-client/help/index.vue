<template>
	<XinyiSection title="帮助与支持" subtitle="训练期间如持续不适，可联系学校心理中心或项目老师。">
		<el-row :gutter="16">
			<el-col :span="8">
				<el-card shadow="never">
					<template #header>训练前</template>
					保持安静环境，确认键盘、全屏和网络状态稳定。
				</el-card>
			</el-col>
			<el-col :span="8">
				<el-card shadow="never">
					<template #header>训练中</template>
					如感到疲劳，可按页面提示休息后再继续。
				</el-card>
			</el-col>
			<el-col :span="8">
				<el-card shadow="never">
					<template #header>训练后</template>
					反馈仅用于训练观察，不构成医学诊断。
				</el-card>
			</el-col>
		</el-row>
	</XinyiSection>
</template>

<script lang="ts" setup name="xinyiClientHelp">
import XinyiSection from '/@/components/xinyi/XinyiSection.vue';
</script>
