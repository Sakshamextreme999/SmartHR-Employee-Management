import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { EmployeeService } from '../../core/services/employee.service';
import { DepartmentService } from '../../core/services/department.service';
import { AuthService } from '../../core/services/auth.service';
import { OnboardingService } from '../../core/services/onboarding.service';
import { Employee, EmployeeCreate } from '../../core/models/employee.model';
import { Department } from '../../core/models/department.model';
import {
  OnboardingSummary,
  OnboardingTask,
  OnboardingTaskCreate,
} from '../../core/models/onboarding-task.model';

type ModalMode = 'add' | 'edit' | 'delete' | null;
type SortField = 'name' | 'salary' | '';
type SortDir   = 'asc' | 'desc';
type TaskFormMode = 'add' | 'edit' | null;

@Component({
  selector: 'app-employees',
imports: [CommonModule, FormsModule],
  templateUrl: './employees.html',
  styleUrl: './employees.css',
})
export class Employees implements OnInit {
  employees   = signal<Employee[]>([]);
  departments = signal<Department[]>([]);

  loading        = signal(true);
  saving         = signal(false);
  error          = signal('');
  successMessage = signal('');

  searchQuery      = signal('');
  statusFilter     = signal('');
  departmentFilter = signal(0);
  sortField        = signal<SortField>('');
  sortDir          = signal<SortDir>('asc');

  modalMode        = signal<ModalMode>(null);
  selectedEmployee = signal<Employee | null>(null);

  /** Profile drawer */
  drawerEmployee = signal<Employee | null>(null);

  /** Onboarding checklist inside the profile drawer */
  onboarding         = signal<OnboardingSummary | null>(null);
  onboardingLoading  = signal(false);
  onboardingError    = signal('');
  taskSaving         = signal(false);
  taskFormMode       = signal<TaskFormMode>(null);
  editingTaskId      = signal<number | null>(null);
  taskForm: OnboardingTaskCreate = this.emptyTaskForm();
  taskFormErrors: Partial<Record<'title' | 'category' | 'notes', string>> = {};

  readonly taskCategories = [
    'Documents',
    'IT Setup',
    'Training',
    'Compliance',
    'Payroll',
    'Other',
  ];

  onboardingTasks = computed(() => this.onboarding()?.tasks ?? []);

  onboardingProgress = computed(() => {
    const summary = this.onboarding();

    if (!summary || summary.totalTasks === 0) {
      return 0;
    }

    return Math.round((summary.verifiedTasks / summary.totalTasks) * 100);
  });

  onboardingStatusLabel = computed(() => {
    switch (this.onboarding()?.onboardingStatus) {
      case 'Completed':
        return 'Completed';
      case 'InProgress':
        return 'In progress';
      default:
        return 'Not started';
    }
  });

  form: EmployeeCreate = this.emptyForm();
  formErrors: Partial<Record<keyof EmployeeCreate, string>> = {};

  activeCount = computed(() =>
    this.employees().filter((e) => e.status === 'Active').length,
  );

  filteredEmployees = computed(() => {
    const query  = this.searchQuery().toLowerCase();
    const status = this.statusFilter();
    const deptId = this.departmentFilter();
    const field  = this.sortField();
    const dir    = this.sortDir();

    let list = this.employees().filter((e) => {
      const matchSearch =
        !query ||
        `${e.firstName} ${e.lastName}`.toLowerCase().includes(query) ||
        e.email.toLowerCase().includes(query) ||
        e.phone.includes(query);
      const matchStatus = !status || e.status === status;
      const matchDept   = !deptId || e.departmentId === deptId;
      return matchSearch && matchStatus && matchDept;
    });

    if (field === 'name') {
      list = [...list].sort((a, b) => {
        const cmp = `${a.firstName} ${a.lastName}`.localeCompare(
                    `${b.firstName} ${b.lastName}`);
        return dir === 'asc' ? cmp : -cmp;
      });
    } else if (field === 'salary') {
      list = [...list].sort((a, b) =>
        dir === 'asc' ? a.salary - b.salary : b.salary - a.salary,
      );
    }

    return list;
  });

  constructor(
    private employeeService: EmployeeService,
    private departmentService: DepartmentService,
    private authService: AuthService,
    private onboardingService: OnboardingService,
  ) {}

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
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


formatSalaryLPA(salary: number): string {
  if (salary == null || !Number.isFinite(salary)) {
    return '—';
  }

  return `₹${(salary / 100000).toFixed(2)} LPA`;
}



  /* ---- Sort ---- */
  toggleSort(field: SortField): void {
    if (this.sortField() === field) {
      this.sortDir.set(this.sortDir() === 'asc' ? 'desc' : 'asc');
    } else {
      this.sortField.set(field);
      this.sortDir.set('asc');
    }
  }

  sortIcon(field: SortField): string {
    if (this.sortField() !== field) return '↕';
    return this.sortDir() === 'asc' ? '↑' : '↓';
  }

  /* ---- Profile Drawer ---- */
  openDrawer(emp: Employee): void {
    this.drawerEmployee.set(emp);
    this.resetTaskForm();
    this.onboarding.set(null);
    this.onboardingError.set('');
    this.loadOnboarding(emp.employeeId);
  }

  closeDrawer(): void {
    this.drawerEmployee.set(null);
    this.onboarding.set(null);
    this.onboardingError.set('');
    this.resetTaskForm();
  }

  /* ---- Onboarding checklist ---- */
  loadOnboarding(employeeId: number): void {
    this.onboardingLoading.set(true);
    this.onboardingError.set('');

    this.onboardingService.getForEmployee(employeeId).subscribe({
      next: (summary) => {
        this.applyOnboarding(summary);
        this.onboardingLoading.set(false);
      },
      error: (err) => {
        this.onboardingError.set(
          this.errorMessage(err, 'Failed to load onboarding tasks.'),
        );
        this.onboardingLoading.set(false);
      },
    });
  }

  openAddTask(): void {
    if (this.isSuperAdmin) return;
    this.resetTaskForm();
    this.taskFormMode.set('add');
  }

  openEditTask(task: OnboardingTask): void {
    if (this.isSuperAdmin) return;
    this.taskFormMode.set('edit');
    this.editingTaskId.set(task.onboardingTaskId);
    this.taskForm = {
      title: task.title,
      category: task.category,
      isMandatory: task.isMandatory,
      notes: task.notes ?? '',
      sortOrder: task.sortOrder,
    };
    this.taskFormErrors = {};
  }

  cancelTaskForm(): void {
    this.resetTaskForm();
  }

  saveTask(): void {
    const employee = this.drawerEmployee();

    if (this.isSuperAdmin || !employee || !this.validateTask()) return;

    const isEdit = this.taskFormMode() === 'edit';
    const taskId = this.editingTaskId();
    const payload: OnboardingTaskCreate = {
      title: this.taskForm.title.trim(),
      category: this.taskForm.category.trim(),
      isMandatory: this.taskForm.isMandatory ?? false,
      notes: this.taskForm.notes?.trim() || null,
      sortOrder: this.taskForm.sortOrder ?? null,
    };

    this.taskSaving.set(true);
    this.onboardingError.set('');

    const request =
      isEdit && taskId !== null
        ? this.onboardingService.update(employee.employeeId, taskId, payload)
        : this.onboardingService.create(employee.employeeId, payload);

    request.subscribe({
      next: (summary) => {
        this.applyOnboarding(summary);
        this.taskSaving.set(false);
        this.resetTaskForm();
        this.showSuccess(
          isEdit ? 'Onboarding task updated.' : 'Onboarding task added.',
        );
      },
      error: (err) => {
        this.taskSaving.set(false);
        this.onboardingError.set(
          this.errorMessage(err, 'Failed to save onboarding task.'),
        );
      },
    });
  }

  toggleTaskVerified(task: OnboardingTask): void {
    const employee = this.drawerEmployee();

    if (this.isSuperAdmin || !employee || this.taskSaving()) return;

    this.taskSaving.set(true);
    this.onboardingError.set('');

    this.onboardingService
      .setVerified(employee.employeeId, task.onboardingTaskId, !task.isVerified)
      .subscribe({
        next: (summary) => {
          this.applyOnboarding(summary);
          this.taskSaving.set(false);
          this.showSuccess(
            task.isVerified
              ? 'Verification removed.'
              : 'Onboarding task verified.',
          );
        },
        error: (err) => {
          this.taskSaving.set(false);
          this.onboardingError.set(
            this.errorMessage(err, 'Failed to update verification.'),
          );
        },
      });
  }

  deleteTask(task: OnboardingTask): void {
    const employee = this.drawerEmployee();

    if (this.isSuperAdmin || !employee || this.taskSaving()) return;

    this.taskSaving.set(true);
    this.onboardingError.set('');

    this.onboardingService
      .delete(employee.employeeId, task.onboardingTaskId)
      .subscribe({
        next: (summary) => {
          this.applyOnboarding(summary);
          this.taskSaving.set(false);

          if (this.editingTaskId() === task.onboardingTaskId) {
            this.resetTaskForm();
          }

          this.showSuccess('Onboarding task deleted.');
        },
        error: (err) => {
          this.taskSaving.set(false);
          this.onboardingError.set(
            this.errorMessage(err, 'Failed to delete onboarding task.'),
          );
        },
      });
  }

  private applyOnboarding(summary: OnboardingSummary): void {
    this.onboarding.set(summary);

    this.employees.update((list) =>
      list.map((e) =>
        e.employeeId === summary.employeeId
          ? { ...e, onboardingStatus: summary.onboardingStatus }
          : e,
      ),
    );

    const drawer = this.drawerEmployee();

    if (drawer && drawer.employeeId === summary.employeeId) {
      this.drawerEmployee.set({
        ...drawer,
        onboardingStatus: summary.onboardingStatus,
      });
    }
  }

  private validateTask(): boolean {
    const errors: Partial<Record<'title' | 'category' | 'notes', string>> = {};
    const title = this.taskForm.title.trim();
    const notes = this.taskForm.notes?.trim() ?? '';

    if (!title) {
      errors.title = 'Task title is required.';
    } else if (title.length > 150) {
      errors.title = 'Task title must be 150 characters or fewer.';
    }

    if (!this.taskForm.category.trim()) {
      errors.category = 'Select a category.';
    }

    if (notes.length > 500) {
      errors.notes = 'Notes must be 500 characters or fewer.';
    }

    this.taskFormErrors = errors;
    return Object.keys(errors).length === 0;
  }

  private resetTaskForm(): void {
    this.taskFormMode.set(null);
    this.editingTaskId.set(null);
    this.taskForm = this.emptyTaskForm();
    this.taskFormErrors = {};
  }

  private emptyTaskForm(): OnboardingTaskCreate {
    return { title: '', category: 'Documents', isMandatory: false, notes: '', sortOrder: null };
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

  openEdit(emp: Employee): void {
    if (this.isSuperAdmin) return;
    this.form = {
      firstName:    emp.firstName,
      lastName:     emp.lastName,
      email:        emp.email,
      phone:        emp.phone,
      salary:       emp.salary,
      status:       emp.status,
      departmentId: emp.departmentId,
    };
    this.formErrors = {};
    this.successMessage.set('');
    this.error.set('');
    this.selectedEmployee.set(emp);
    this.modalMode.set('edit');
  }

  openDelete(emp: Employee): void {
    if (this.isSuperAdmin) return;
    this.selectedEmployee.set(emp);
    this.successMessage.set('');
    this.error.set('');
    this.modalMode.set('delete');
  }

  closeModal(): void {
    this.modalMode.set(null);
    this.selectedEmployee.set(null);
  }

  /* ---- Validation ---- */
  private validate(): boolean {
    const errors: Partial<Record<keyof EmployeeCreate, string>> = {};
    if (!this.form.firstName.trim())  errors.firstName    = 'First name is required.';
    if (!this.form.lastName.trim())   errors.lastName     = 'Last name is required.';
    if (!this.form.email.trim()) {
      errors.email = 'Email is required.';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(this.form.email)) {
      errors.email = 'Enter a valid email address.';
    }
    if (!this.form.phone.trim())     errors.phone       = 'Phone is required.';
    if (this.form.salary < 0)        errors.salary      = 'Salary cannot be negative.';
    if (!this.form.departmentId)     errors.departmentId = 'Select a department.';
    this.formErrors = errors;
    return Object.keys(errors).length === 0;
  }

  /* ---- Save (add / edit) ---- */
  save(): void {
    if (!this.validate()) return;
    this.saving.set(true);
    this.error.set('');

    if (this.modalMode() === 'add') {
      this.employeeService.create(this.form).subscribe({
        next: (created) => {
          this.employees.update((list) => [...list, created]);
          this.saving.set(false);
          this.closeModal();
          this.showSuccess(
            'Employee added with a standard onboarding checklist. New hires stay Inactive until all mandatory tasks are verified.',
          );
        },
        error: (err) => {
          this.saving.set(false);
          this.error.set(this.errorMessage(err, 'Failed to add employee.'));
        },
      });
    } else if (this.modalMode() === 'edit') {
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
          this.error.set(this.errorMessage(err, 'Failed to update employee.'));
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
        this.error.set(this.errorMessage(err, 'Failed to delete employee.'));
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
      firstName: '', lastName: '', email: '',
      phone: '', salary: 0, status: 'Inactive', departmentId: 0,
    };
  }

  private errorMessage(err: unknown, fallback: string): string {
    const body = (err as { error?: unknown } | null)?.error;

    if (body && typeof body === 'object') {
      const record = body as {
        message?: unknown;
        title?: unknown;
        errors?: Record<string, string[] | string>;
      };

      if (typeof record.message === 'string' && record.message) {
        return record.message;
      }

      if (record.errors) {
        for (const value of Object.values(record.errors)) {
          const first = Array.isArray(value) ? value[0] : value;

          if (typeof first === 'string' && first) {
            return first;
          }
        }
      }

      if (typeof record.title === 'string' && record.title) {
        return record.title;
      }
    }

    return fallback;
  }

  /** Array of 5 items used to render skeleton rows */
  readonly skeletonRows = [1, 2, 3, 4, 5];

  /** Array of 3 items used to render onboarding skeleton rows */
  readonly taskSkeletonRows = [1, 2, 3];
}
