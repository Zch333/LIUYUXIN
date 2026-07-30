<template>
	<div class="xinyi-client-layout">
		<header>
			<strong>心忆轻训</strong>
			<nav>
				<router-link to="/xinyi/client/today">今日任务</router-link>
				<router-link to="/xinyi/client/training-center">训练中心</router-link>
				<router-link to="/xinyi/client/scale-center">测评中心</router-link>
				<router-link to="/xinyi/client/growth">我的成长</router-link>
				<router-link to="/xinyi/client/report">个人报告</router-link>
				<router-link to="/xinyi/client/message-center">消息中心</router-link>
				<router-link to="/xinyi/client/consent">知情同意</router-link>
				<router-link to="/xinyi/client/data">个人数据</router-link>
				<router-link to="/xinyi/client/help">帮助</router-link>
			</nav>
		</header>
		<main><slot /></main>
	</div>
</template>

<script lang="ts" setup name="ClientLayout"></script>

<style scoped lang="scss">
.xinyi-client-layout {
	min-height: 100%;
	background: var(--el-fill-color-lighter);

	header {
		display: flex;
		align-items: center;
		justify-content: space-between;
		padding: 14px 24px;
		background: var(--el-bg-color);
		border-bottom: 1px solid var(--el-border-color-light);
	}

	nav {
		display: flex;
		flex-wrap: wrap;
		gap: 16px;
	}

	main {
		max-width: 1180px;
		margin: 0 auto;
		padding: 18px;
	}
}
</style>
