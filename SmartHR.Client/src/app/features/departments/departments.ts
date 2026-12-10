import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DepartmentService } from '../../core/services/department.service';
import { Department, DepartmentCreate } from '../../core/models/department.model';

type ModalMode = 'add' | 'edit' | 'delete' | null;

@Component({
  selector: 'app-departments',
  imports: [CommonModule, FormsModule],
  templateUrl: './departments.html',
  styleUrl: './departments.css',
})
export class Departments implements OnInit {
  departments = signal<Department[]>([]);

  loading = signal(true);
  saving = signal(false);
  error = signal('');
  successMessage = signal('');

  searchQuery = signal('');

  modalMode = signal<ModalMode>(null);
  selectedDepartment = signal<Department | null>(null);

  form: DepartmentCreate = this.emptyForm();
  formErrors: Partial<Record<keyof DepartmentCreate, string>> = {};

  filteredDepartments = computed(() => {
    const query = this.searchQuery().toLowerCase();
    if (!query) return this.departments();
    return this.departments().filter(
      (d) =>
        d.departmentName.toLowerCase().includes(query) ||
        (d.description ?? '').toLowerCase().includes(query),
    );
  });

  constructor(private departmentService: DepartmentService) {}

  ngOnInit(): void {
    this.loadAll();
  }

  private loadAll(): void {
    this.loading.set(true);
    this.error.set('');

    this.departmentService.getAll().subscribe({
      next: (depts) => {
        this.departments.set(depts);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load departments. Please try again.');
        this.loading.set(false);
      },
    });
  }

  /* ---- Modal helpers ---- */
  openAdd(): void {
    this.form = this.emptyForm();
    this.formErrors = {};
    this.successMessage.set('');
    this.modalMode.set('add');
  }

  openEdit(dept: Department): void {
    this.form = {
      departmentName: dept.departmentName,
      description: dept.description ?? '',
    };
    this.formErrors = {};
    this.successMessage.set('');
    this.selectedDepartment.set(dept);
    this.modalMode.set('edit');
  }

  openDelete(dept: Department): void {
    this.selectedDepartment.set(dept);
    this.successMessage.set('');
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

    const mode = this.modalMode();

    if (mode === 'add') {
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
    } else if (mode === 'edit') {
      const dept = this.selectedDepartment()!;
      this.departmentService.update(dept.departmentId, this.form).subscribe({
        next: () => {
          this.departments.update((list) =>
            list.map((d) =>
              d.departmentId === dept.departmentId
                ? { ...d, ...this.form }
                : d,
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
