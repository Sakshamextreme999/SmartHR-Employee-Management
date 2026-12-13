import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { DepartmentService } from '../../core/services/department.service';
import { EmployeeService } from '../../core/services/employee.service';
import { AuthService } from '../../core/services/auth.service';
import { Department, DepartmentCreate } from '../../core/models/department.model';
import { Employee } from '../../core/models/employee.model';

type ModalMode = 'add' | 'edit' | 'delete' | null;

@Component({
  selector: 'app-departments',
  imports: [CommonModule, FormsModule],
  templateUrl: './departments.html',
  styleUrl: './departments.css',
})
export class Departments implements OnInit {
  departments = signal<Department[]>([]);
  employees   = signal<Employee[]>([]);

  loading        = signal(true);
  saving         = signal(false);
  error          = signal('');
  successMessage = signal('');

  searchQuery = signal('');

  modalMode           = signal<ModalMode>(null);
  selectedDepartment  = signal<Department | null>(null);

  form: DepartmentCreate = this.emptyForm();
  formErrors: Partial<Record<keyof DepartmentCreate, string>> = {};

  filteredDepartments = computed(() => {
    const q = this.searchQuery().toLowerCase();
    if (!q) return this.departments();
    return this.departments().filter(
      (d) =>
        d.departmentName.toLowerCase().includes(q) ||
        (d.description ?? '').toLowerCase().includes(q),
    );
  });

  /** Stats bar: unassigned employees (no matching department) */
  get unassignedCount(): number {
    const depts = this.departments();
    return this.employees().filter(
      (e) => !depts.some((d) => d.departmentId === e.departmentId)
    ).length;
  }

  /** Array used to render skeleton cards */
  readonly skeletonCards = [1, 2, 3, 4, 5, 6];

  constructor(
    private departmentService: DepartmentService,
    private employeeService: EmployeeService,
    private authService: AuthService,
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      departments: this.departmentService.getAll(),
      employees:   this.employeeService.getAll(),
    }).subscribe({
      next: ({ departments, employees }) => {
        this.departments.set(departments);
        this.employees.set(employees);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load departments. Please try again.');
        this.loading.set(false);
      },
    });
  }

  /** Count employees belonging to a department */
  employeeCount(deptId: number): number {
    return this.employees().filter((e) => e.departmentId === deptId).length;
  }

  /* ---- Modals ---- */
  get isSuperAdmin(): boolean {
    return this.authService.isSuperAdmin();
  }

  openAdd(): void {
    if (this.isSuperAdmin) return;
    this.form = this.emptyForm();
    this.formErrors = {};
    this.successMessage.set('');
    this.error.set('');
    this.modalMode.set('add');
  }

  openEdit(dept: Department): void {
    if (this.isSuperAdmin) return;
    this.form = { departmentName: dept.departmentName, description: dept.description ?? '' };
    this.formErrors = {};
    this.successMessage.set('');
    this.error.set('');
    this.selectedDepartment.set(dept);
    this.modalMode.set('edit');
  }

  openDelete(dept: Department): void {
    if (this.isSuperAdmin) return;
    this.selectedDepartment.set(dept);
    this.successMessage.set('');
    this.error.set('');
    this.modalMode.set('delete');
  }

  closeModal(): void {
    this.modalMode.set(null);
    this.selectedDepartment.set(null);
  }

  /* ---- Validation ---- */
  private validate(): boolean {
    const errors: Partial<Record<keyof DepartmentCreate, string>> = {};
    if (!this.form.departmentName.trim()) {
      errors.departmentName = 'Department name is required.';
    }
    this.formErrors = errors;
    return Object.keys(errors).length === 0;
  }

  /* ---- Save ---- */
  save(): void {
    if (!this.validate()) return;
    this.saving.set(true);
    this.error.set('');

    if (this.modalMode() === 'add') {
      this.departmentService.create(this.form).subscribe({
        next: (created) => {
          this.departments.update((list) => [...list, created]);
          this.saving.set(false);
          this.closeModal();
          this.showSuccess('Department added successfully.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Failed to add department.');
        },
      });
    } else if (this.modalMode() === 'edit') {
      const dept = this.selectedDepartment()!;
      this.departmentService.update(dept.departmentId, this.form).subscribe({
        next: () => {
          this.departments.update((list) =>
            list.map((d) =>
              d.departmentId === dept.departmentId ? { ...d, ...this.form } : d,
            ),
          );
          this.saving.set(false);
          this.closeModal();
          this.showSuccess('Department updated successfully.');
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(err.error?.message ?? 'Failed to update department.');
        },
      });
    }
  }

  /* ---- Delete ---- */
  confirmDelete(): void {
    const dept = this.selectedDepartment();
    if (!dept) return;
    this.saving.set(true);

    this.departmentService.delete(dept.departmentId).subscribe({
      next: () => {
        this.departments.update((list) =>
          list.filter((d) => d.departmentId !== dept.departmentId),
        );
        this.saving.set(false);
        this.closeModal();
        this.showSuccess('Department deleted successfully.');
      },
      error: (err) => {
        this.saving.set(false);
        this.error.set(err.error?.message ?? 'Failed to delete department.');
      },
    });
  }

  private showSuccess(msg: string): void {
    this.successMessage.set(msg);
    setTimeout(() => this.successMessage.set(''), 3500);
  }

  private emptyForm(): DepartmentCreate {
    return { departmentName: '', description: '' };
  }
}
