import type { XinyiId } from '../types';

/** 学生端个人数据申请进度。文件路径不下发，下载能力以 canDownload 为准。 */
export interface XinyiClientDataRequest {
	id: XinyiId;
	requestType: number;
	reason: string;
	status: number;
	createTime: string;
	reviewTime?: string | null;
	reviewRemark?: string | null;
	exportStatus?: number | null;
	expireTime?: string | null;
	canDownload: boolean;
}
