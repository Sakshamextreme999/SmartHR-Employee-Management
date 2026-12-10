import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { EmployeeService } from '../../core/services/employee.service';
import { DepartmentService } from '../../core/services/department.service';
import { Employee, EmployeeCreate } from '../../core/models/employee.model';
import { Department } from '../../core/models/department.model';

type ModalMode = 'add' | 'edit' | 'delete' | null;

@Component({
  selector: 'app-employees',
  imports: [CommonModule, FormsModule],
  templateUrl: './employees.html',
  styleUrl: './employees.css',
})
export class Employees implements OnInit {
  employees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);

  loading = signal(true);
  saving = signal(false);
  error = signal('');
  successMessage = signal('');

  searchQuery = signal('');
  statusFilter = signal('');
  departmentFilter = signal(0);

  modalMode = signal<ModalMode>(null);
  selectedEmployee = signal<Employee | null>(null);

  form: EmployeeCreate = this.emptyForm();

  formErrors: Partial<Record<keyof EmployeeCreate, string>> = {};

  filteredEmployees = computed(() => {
    const query = this.searchQuery().toLowerCase();
    const status = this.statusFilter();
    const deptId = this.departmentFilter();

    return this.employees().filter((e) => {
      const matchesSearch =
        !query ||
        `${e.firstName} ${e.lastName}`.toLowerCase().includes(query) ||
        e.email.toLowerCase().includes(query) ||
        e.phone.includes(query);

      const matchesStatus = !status || e.status === status;
      const matchesDept = !deptId || e.departmentId === deptId;

      return matchesSearch && matchesStatus && matchesDept;
    });
  });

  constructor(
    private employeeService: EmployeeService,
    private departmentService: DepartmentService,
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  private loadAll(): void {
    this.loading.set(true);
    this.error.set('');

    this.departmentService.getAll().subscribe({
      next: (depts) => this.departments.set(depts),
      error: () => {},
    });

    this.employeeService.getAll().subscribe({
      next: (emps) => {
        this.employees.set(emps);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load employees. Please try again.');
        this.loading.set(false);
      },
    });
  }

  getDepartmentName(id: number): string {
    return (
      this.departments().find((d) => d.departmentId === id)?.departmentName ?? '—'
    );
  }

  /* ---- Modal helpers ---- */
  openAdd(): void {
    this.form = this.emptyForm();
    this.formErrors = {};
    this.successMessage.set('');
    this.modalMode.set('add');
  }

  openEdit(emp: Employee): void {
    this.form = {
      firstName: emp.firstName,
      lastName: emp.lastName,
      email: emp.email,
      phone: emp.phone,
      salary: emp.salary,
      status: emp.status,
      departmentId: emp.departmentId,
    };
    this.formErrors = {};
    this.successMessage.set('');
    this.selectedEmployee.set(emp);
    this.modalMode.set('edit');
  }

  openDelete(emp: Employee): void {
    this.selectedEmployee.set(emp);
    this.successMessage.set('');
    this.modalMode.set('delete');
  }

  closeModal(): void {
    this.modalMode.set(null);
    this.selectedEmployee.set(null);
  }

  /* ---- Validation ---- */
  private validate(): boolean {
    const errors: Partial<Record<keyof EmployeeCreate, string>> = {};

    if (!this.form.firstName.trim()) errors.firstName = 'First name is required.';
    if (!this.form.lastName.trim()) errors.lastName = 'Last name is required.';
    if (!this.form.email.trim()) {
      errors.email = 'Email is required.';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.form.email)) {
      errors.email = 'Enter a valid email address.';
    }
    if (!this.form.phone.trim()) errors.phone = 'Phone is required.';
    if (this.form.salary < 0) errors.salary = 'Salary cannot be negative.';
    if (!this.form.departmentId) errors.departmentId = 'Select a department.';

    this.formErrors = errors;
    return Object.keys(errors).length === 0;
  }

  /* ---- Save ---- */
  save(): void {
    if (!this.validate()) return;

    this.saving.set(true);
    this.error.set('');

    const mode = this.modalMode();

    if (mode === 'add') {
      this.employeeService.create(this.form).subscribe({
        next: (created) => {
          this.employees.update((list) => [...list, created]);
          this.saving.set(false);
          this.closeModal();
          this.showSuccess('Employee added successfully.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Failed to add employee.');
        },
      });
    } else if (mode === 'edit') {
      const emp = this.selectedEmployee()!;
      this.employeeService.update(emp.employeeId, this.form).subscribe({
        next: (updated) => {
          this.employees.update((list) =>
            list.map((e) => (e.employeeId === emp.employeeId ? updated : e)),
          );
          this.saving.set(false);
          this.closeModal();
          this.showSuccess('Employee updated successfully.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Failed to update employee.');
        },
      });
    }
  }

  /* ---- Delete ---- */
  confirmDelete(): void {
    const emp = this.selectedEmployee();
    if (!emp) return;

    this.saving.set(true);
    this.employeeService.delete(emp.employeeId).subscribe({
      next: () => {
        this.employees.update((list) =>
          list.filter((e) => e.employeeId !== emp.employeeId),
        );
        this.saving.set(false);
        this.closeModal();
        this.showSuccess('Employee deleted successfully.');
      },
      error: (err) => {
        this.saving.set(false);
        this.error.set(err.error?.message ?? 'Failed to delete employee.');
      },
    });
  }

  private showSuccess(msg: string): void {
    this.successMessage.set(msg);
    setTimeout(() => this.successMessage.set(''), 3500);
  }

  clearFilters(): void {
    this.searchQuery.set('');
    this.statusFilter.set('');
    this.departmentFilter.set(0);
  }

  private emptyForm(): EmployeeCreate {
    return {
      firstName: '',
      lastName: '',
      email: '',
      phone: '',
      salary: 0,
      status: 'Active',
      departmentId: 0,
    };
  }
}
