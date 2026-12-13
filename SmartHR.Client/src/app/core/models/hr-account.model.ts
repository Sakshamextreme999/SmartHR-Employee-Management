export interface HrAccount {
  adminId: number;
  email: string;
  fullName: string;
  role: 'HR';
  isActive: boolean;
  createdAt: string;
  createdByAdminId: number | null;
  lastLoginAt: string | null;
  mustChangePassword: boolean;
  employeeCount: number;
}

export interface HrAccountCreate {
  email: string;
  fullName: string;
  password?: string | null;
  isActive: boolean;
}

export interface HrAccountUpdate {
  email: string;
  fullName: string;
}

export interface HrAccountCreated extends HrAccount {
  temporaryPassword: string | null;
}

export interface HrPasswordResetResult {
  message: string;
  temporaryPassword: string | null;
  mustChangePassword: boolean;
}
