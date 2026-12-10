export interface Employee {
  employeeId: number;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  salary: number;
  status: string;
  departmentId: number;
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
