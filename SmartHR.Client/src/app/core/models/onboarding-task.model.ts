export interface OnboardingTask {
  onboardingTaskId: number;
  employeeId: number;
  title: string;
  category: string;
  isVerified: boolean;
  isMandatory: boolean;
  verifiedByAdminId?: number | null;
  verifiedByName?: string | null;
  verifiedAt?: string | null;
  sortOrder: number;
  notes?: string | null;
  createdAt: string;
}

export interface OnboardingSummary {
  employeeId: number;
  onboardingStatus: 'NotStarted' | 'InProgress' | 'Completed' | string;
  totalTasks: number;
  verifiedTasks: number;
  mandatoryTasks: number;
  verifiedMandatoryTasks: number;
  tasks: OnboardingTask[];
}

export interface OnboardingTaskCreate {
  title: string;
  category: string;
  isMandatory?: boolean;
  notes?: string | null;
  sortOrder?: number | null;
}
