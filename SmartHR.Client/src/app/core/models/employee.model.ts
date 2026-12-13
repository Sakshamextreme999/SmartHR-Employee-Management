export interface Employee {
  employeeId: number;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  salary: number;
  status: string;
  departmentId: number;
  onboardingStatus?: string;
  hrAdminId?: number | null;
  hrManagerName?: string | null;
}

export interface EmployeeCreate {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  salary: number;
  status: string;
  departmentId: number;
}
