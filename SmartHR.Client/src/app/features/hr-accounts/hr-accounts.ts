import { Component, OnInit, computed, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  HrAccount,
  HrAccountCreate,
  HrAccountUpdate,
} from '../../core/models/hr-account.model';
import { HrAccountService } from '../../core/services/hr-account.service';

type ModalMode = 'add' | 'edit' | 'status' | 'reset' | null;
type StatusFilter = '' | 'active' | 'inactive';
type AccountFormField = 'email' | 'fullName' | 'password' | 'newPassword';

interface RevealedCredentials {
  title: string;
  email: string;
  password: string;
}

@Component({
  selector: 'app-hr-accounts',
  imports: [CommonModule, FormsModule],
  templateUrl: './hr-accounts.html',
  styleUrl: './hr-accounts.css',
})
export class HrAccounts implements OnInit {
  accounts = signal<HrAccount[]>([]);

  loading = signal(true);
  saving = signal(false);
  error = signal('');
  successMessage = signal('');

  searchQuery = signal('');
  statusFilter = signal<StatusFilter>('');

  modalMode = signal<ModalMode>(null);
  selectedAccount = signal<HrAccount | null>(null);
  reassignToHrAdminId = signal<number | null>(null);
  revealedCredentials = signal<RevealedCredentials | null>(null);

  form: HrAccountCreate = this.emptyForm();
  newPassword = '';
  formErrors: Partial<Record<AccountFormField, string>> = {};

  readonly skeletonRows = [1, 2, 3, 4, 5];

  activeCount = computed(
    () => this.accounts().filter((account) => account.isActive).length,
  );

  inactiveCount = computed(
    () => this.accounts().filter((account) => !account.isActive).length,
  );

  availableHrAccounts = computed(() => {
    const selected = this.selectedAccount();
    return this.accounts().filter(
      (account) => account.isActive && account.adminId !== selected?.adminId,
    );
  });

  totalEmployeeAssignments = computed(() =>
    this.accounts().reduce(
      (total, account) => total + account.employeeCount,
      0,
    ),
  );

  filteredAccounts = computed(() => {
    const query = this.searchQuery().trim().toLowerCase();
    const status = this.statusFilter();

    return this.accounts().filter((account) => {
      const matchesSearch =
        !query ||
        account.fullName.toLowerCase().includes(query) ||
        account.email.toLowerCase().includes(query);
      const matchesStatus =
        !status ||
        (status === 'active' && account.isActive) ||
        (status === 'inactive' && !account.isActive);

      return matchesSearch && matchesStatus;
    });
  });

  constructor(private hrAccountService: HrAccountService) {}

  ngOnInit(): void {
    this.loadAccounts();
  }

  loadAccounts(): void {
    this.loading.set(true);
    this.error.set('');

    this.hrAccountService.getAll().subscribe({
      next: (accounts) => {
        this.accounts.set(this.sortAccounts(accounts));
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.error.set(
          this.errorMessage(
            err,
            'Failed to load HR accounts. Please try again.',
          ),
        );
        this.loading.set(false);
      },
    });
  }

  get hasFilters(): boolean {
    return !!this.searchQuery().trim() || !!this.statusFilter();
  }

  getInitials(fullName: string): string {
    const parts = fullName.trim().split(/\s+/);
    const first = parts[0]?.charAt(0) ?? 'H';
    const last = parts.length > 1 ? parts[parts.length - 1].charAt(0) : '';

    return `${first}${last}`.toUpperCase();
  }

  clearFilters(): void {
    this.searchQuery.set('');
    this.statusFilter.set('');
  }

  /* ---- Modals ---- */
  openAdd(): void {
    this.form = this.emptyForm();
    this.formErrors = {};
    this.error.set('');
    this.selectedAccount.set(null);
    this.modalMode.set('add');
  }

  openEdit(account: HrAccount): void {
    this.form = {
      email: account.email,
      fullName: account.fullName,
      password: null,
      isActive: account.isActive,
    };
    this.formErrors = {};
    this.error.set('');
    this.selectedAccount.set(account);
    this.modalMode.set('edit');
  }

  openStatus(account: HrAccount): void {
    this.error.set('');
    this.reassignToHrAdminId.set(null);
    this.selectedAccount.set(account);
    this.modalMode.set('status');
  }

  openReset(account: HrAccount): void {
    this.newPassword = '';
    this.formErrors = {};
    this.error.set('');
    this.selectedAccount.set(account);
    this.modalMode.set('reset');
  }

  closeModal(): void {
    if (this.saving()) {
      return;
    }

    this.modalMode.set(null);
    this.selectedAccount.set(null);
    this.reassignToHrAdminId.set(null);
    this.error.set('');
  }

  dismissCredentials(): void {
    this.revealedCredentials.set(null);
  }

  /* ---- Validation ---- */
  private validateAccount(): boolean {
    const errors: Partial<Record<AccountFormField, string>> = {};
    const email = this.form.email.trim();

    if (!email) {
      errors.email = 'Email is required.';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      errors.email = 'Enter a valid email address.';
    }

    if (!this.form.fullName.trim()) {
      errors.fullName = 'Full name is required.';
    }

    if (this.form.password && this.form.password.length < 8) {
      errors.password = 'Password must be at least 8 characters.';
    }

    this.formErrors = errors;
    return Object.keys(errors).length === 0;
  }

  private validateReset(): boolean {
    const errors: Partial<Record<AccountFormField, string>> = {};

    if (this.newPassword && this.newPassword.length < 8) {
      errors.newPassword = 'Password must be at least 8 characters.';
    }

    this.formErrors = errors;
    return Object.keys(errors).length === 0;
  }

  /* ---- Save (add / edit / status / reset) ---- */
  save(): void {
    const mode = this.modalMode();

    if (mode === 'add') {
      this.createAccount();
    } else if (mode === 'edit') {
      this.updateAccount();
    } else if (mode === 'status') {
      this.updateStatus();
    } else if (mode === 'reset') {
      this.resetPassword();
    }
  }

  private createAccount(): void {
    if (!this.validateAccount()) {
      return;
    }

    this.saving.set(true);
    this.error.set('');

    const payload: HrAccountCreate = {
      email: this.form.email.trim(),
      fullName: this.form.fullName.trim(),
      password: this.form.password?.length ? this.form.password : null,
      isActive: this.form.isActive,
    };

    this.hrAccountService.create(payload).subscribe({
      next: (created) => {
        this.saving.set(false);
        this.accounts.update((list) =>
          this.sortAccounts([...list, created]),
        );
        this.closeModal();
        this.showSuccess('HR account created successfully.');

        if (created.temporaryPassword) {
          this.revealedCredentials.set({
            title: 'HR account created',
            email: created.email,
            password: created.temporaryPassword,
          });
        }
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.error.set(
          this.errorMessage(err, 'Failed to create the HR account.'),
        );
      },
    });
  }

  private updateAccount(): void {
    const account = this.selectedAccount();

    if (!account || !this.validateAccount()) {
      return;
    }

    this.saving.set(true);
    this.error.set('');

    const payload: HrAccountUpdate = {
      email: this.form.email.trim(),
      fullName: this.form.fullName.trim(),
    };

    this.hrAccountService.update(account.adminId, payload).subscribe({
      next: (updated) => {
        this.saving.set(false);
        this.accounts.update((list) =>
          this.sortAccounts(
            list.map((item) =>
              item.adminId === updated.adminId ? updated : item,
            ),
          ),
        );
        this.closeModal();
        this.showSuccess('HR account updated successfully.');
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.error.set(
          this.errorMessage(err, 'Failed to update the HR account.'),
        );
      },
    });
  }

  private updateStatus(): void {
    const account = this.selectedAccount();

    if (!account) {
      return;
    }

    const nextStatus = !account.isActive;
    const destinationHrId = this.reassignToHrAdminId();

    if (
      !nextStatus &&
      account.employeeCount > 0 &&
      destinationHrId === null
    ) {
      this.error.set('Select an active HR to receive this employee assignment.');
      return;
    }

    if (
      !nextStatus &&
      account.employeeCount > 0 &&
      !this.availableHrAccounts().some(
        (hr) => hr.adminId === destinationHrId,
      )
    ) {
      this.error.set('The selected destination HR is not available. Please select another active HR.');
      return;
    }

    this.saving.set(true);
    this.error.set('');

    this.hrAccountService
      .setStatus(
        account.adminId,
        nextStatus,
        nextStatus ? null : destinationHrId,
      )
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.closeModal();
          this.loadAccounts();
          this.showSuccess(
            nextStatus
              ? 'HR account activated successfully.'
              : account.employeeCount > 0
                ? 'Employees reassigned and HR account deactivated successfully.'
                : 'HR account deactivated successfully.',
          );
        },
        error: (err: unknown) => {
          this.saving.set(false);
          this.error.set(
            this.errorMessage(
              err,
              'Failed to change the HR account status.',
            ),
          );
        },
      });
  }

  private resetPassword(): void {
    const account = this.selectedAccount();

    if (!account || !this.validateReset()) {
      return;
    }

    this.saving.set(true);
    this.error.set('');

    const suppliedPassword = this.newPassword.length
      ? this.newPassword
      : null;

    this.hrAccountService
      .resetPassword(account.adminId, suppliedPassword)
      .subscribe({
        next: (result) => {
          this.saving.set(false);
          this.closeModal();
          this.showSuccess(result.message || 'Password reset successfully.');

          if (result.temporaryPassword) {
            this.revealedCredentials.set({
              title: 'HR password reset',
              email: account.email,
              password: result.temporaryPassword,
            });
          }
        },
        error: (err: unknown) => {
          this.saving.set(false);
          this.error.set(
            this.errorMessage(err, 'Failed to reset the password.'),
          );
        },
      });
  }

  async copyPassword(): Promise<void> {
    const credentials = this.revealedCredentials();

    if (!credentials) {
      return;
    }

    try {
      await navigator.clipboard.writeText(credentials.password);
      this.showSuccess('Temporary password copied to clipboard.');
    } catch {
      this.showSuccess('Select the password below and copy it manually.');
    }
  }

  private showSuccess(message: string): void {
    this.successMessage.set(message);
    setTimeout(() => {
      if (this.successMessage() === message) {
        this.successMessage.set('');
      }
    }, 4000);
  }

  private sortAccounts(accounts: HrAccount[]): HrAccount[] {
    return [...accounts].sort((a, b) => {
      const nameComparison = a.fullName.localeCompare(b.fullName);

      return nameComparison !== 0
        ? nameComparison
        : a.email.localeCompare(b.email);
    });
  }

  private emptyForm(): HrAccountCreate {
    return {
      email: '',
      fullName: '',
      password: '',
      isActive: true,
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
}
