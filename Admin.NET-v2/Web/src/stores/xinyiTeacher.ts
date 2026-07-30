import { defineStore } from 'pinia';
import { teacherApi, type XinyiId, type XinyiTeacherClassOption } from '/@/api/xinyi';

export const useXinyiTeacher = defineStore('xinyiTeacher', {
	state: () => ({
		schoolIds: [] as XinyiId[],
		classIds: [] as XinyiId[],
		classOptions: [] as XinyiTeacherClassOption[],
		selectedClassId: undefined as XinyiId | undefined,
	}),
	actions: {
		setScope(schoolIds: XinyiId[], classIds: XinyiId[]) {
			this.schoolIds = schoolIds;
			this.classIds = classIds;
		},
		setSelectedClass(classId?: XinyiId) {
			this.selectedClassId = classId;
		},
		async loadClassOptions() {
			this.classOptions = await teacherApi.classOptions();
			if (!this.selectedClassId && this.classOptions.length > 0) this.selectedClassId = this.classOptions[0].classId;
			this.setScope([...new Set(this.classOptions.map((item) => item.schoolId))], this.classOptions.map((item) => item.classId));
		},
	},
});
