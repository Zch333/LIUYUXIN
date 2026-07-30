/**
 * 心忆教师端风险预警 SignalR 订阅（工程化共享，避免各页直接耦合 system/onlineUser）。
 * 底层仍复用既有全局 connection，不重复建连。
 */
import { onBeforeUnmount, onMounted } from 'vue';
import { signalR } from '/@/views/system/onlineUser/signalR';

export type XinyiHubMessage = Record<string, unknown>;

/**
 * 订阅 `ReceiveMessage`，组件卸载自动 off。
 * @param handler 收到消息时的回调（建议过滤 title 含「心忆轻训」+「风险预警」）
 */
export function useXinyiRiskHub(handler: (message: XinyiHubMessage) => void | Promise<void>) {
	const onMessage = (message: XinyiHubMessage) => {
		void handler(message);
	};

	onMounted(() => {
		signalR.on('ReceiveMessage', onMessage);
	});

	onBeforeUnmount(() => {
		signalR.off('ReceiveMessage', onMessage);
	});

	return { signalR };
}

/** 是否心忆风险预警推送标题 */
export function isXinyiRiskNotificationTitle(title: string): boolean {
	return title.includes('心忆轻训') && title.includes('风险预警');
}
