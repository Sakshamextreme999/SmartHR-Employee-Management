export type UserRole = 'SuperAdmin' | 'HR';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  message: string;
  email: string;
  token: string;
  role: UserRole;
  fullName: string;
  adminId: number;
  mustChangePassword: boolean;
}

export interface AuthProfile {
  adminId: number;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  mustChangePassword: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface ChangePasswordResponse {
  message: string;
  token: string;
  mustChangePassword: boolean;
}
