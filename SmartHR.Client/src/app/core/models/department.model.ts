export interface Department {
  departmentId: number;
  departmentName: string;
  description?: string;
}

export interface DepartmentCreate {
  departmentName: string;
  description?: string;
}
