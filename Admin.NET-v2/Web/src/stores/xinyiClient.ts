import { defineStore } from 'pinia';
import type { XinyiRecord } from '/@/api/xinyi';

export const useXinyiClient = defineStore('xinyiClient', {
	state: () => ({
		today: undefined as XinyiRecord | undefined,
		me: undefined as XinyiRecord | undefined,
		deviceCheck: undefined as XinyiRecord | undefined,
	}),
	actions: {
		setToday(data: XinyiRecord) {
			this.today = data;
		},
		setMe(data: XinyiRecord) {
			this.me = data;
		},
		setDeviceCheck(data: XinyiRecord) {
			this.deviceCheck = data;
		},
	},
});
