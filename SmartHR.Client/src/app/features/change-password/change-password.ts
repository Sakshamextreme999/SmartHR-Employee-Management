import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-change-password',
  imports: [FormsModule, CommonModule],
  templateUrl: './change-password.html',
  styleUrl: './change-password.css',
})
export class ChangePassword {
  currentPassword = '';
  newPassword = '';
  confirmPassword = '';

  errorMessage = '';
  successMessage = '';
  loading = false;

  showCurrent = false;
  showNew = false;

  constructor(
    private authService: AuthService,
    private router: Router,
  ) {}

  toggleCurrent(): void {
    this.showCurrent = !this.showCurrent;
  }

  toggleNew(): void {
    this.showNew = !this.showNew;
  }

  onSubmit(): void {
    this.errorMessage = '';
    this.successMessage = '';

    if (
      !this.currentPassword ||
      !this.newPassword ||
      !this.confirmPassword
    ) {
      this.errorMessage = 'Please fill in all password fields.';
      return;
    }

    if (this.newPassword.length < 8) {
      this.errorMessage = 'Password must be at least 8 characters.';
      return;
    }

    if (this.newPassword !== this.confirmPassword) {
      this.errorMessage = 'The new passwords do not match.';
      return;
    }

    if (this.newPassword === this.currentPassword) {
      this.errorMessage =
        'The new password must be different from the current password.';
      return;
    }

    this.loading = true;

    this.authService
      .changePassword({
        currentPassword: this.currentPassword,
        newPassword: this.newPassword,
      })
      .subscribe({
        next: () => {
          this.loading = false;
          this.successMessage =
            'Password changed successfully. Redirecting…';

          setTimeout(() => this.router.navigate(['/dashboard']), 900);
        },
        error: (err) => {
          this.loading = false;

          if (err.status === 401) {
            // The server revoked this session; fall back to login.
            this.authService.logout();
            this.router.navigate(['/login']);
            return;
          }

          this.errorMessage =
            err.error?.message ??
            'Failed to change the password. Please try again.';
        },
      });
  }

  signOut(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
