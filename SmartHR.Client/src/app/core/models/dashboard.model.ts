export interface DashboardSummary {
  scope: 'SuperAdmin' | 'HR' | string;
  totalEmployees: number;
  activeEmployees: number;
  inactiveEmployees: number;
  totalDepartments: number;
  departments: DepartmentStat[];
  hrAccounts: HrAccountStats | null;
  hrDistribution: HrDistribution[] | null;
  onboarding: OnboardingOverview;
}

export interface DepartmentStat {
  name: string;
  count: number;
  percent: number;
}

export interface HrAccountStats {
  total: number;
  active: number;
  inactive: number;
}

export interface HrDistribution {
  hrAdminId: number | null;
  name: string;
  total: number;
  active: number;
}

export interface OnboardingOverview {
  notStarted: number;
  inProgress: number;
  completed: number;
  mandatoryTasks: number;
  verifiedMandatoryTasks: number;
}
