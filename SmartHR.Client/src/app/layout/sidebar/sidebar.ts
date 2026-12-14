import { Component, EventEmitter, Input, OnInit, Output } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import type { UserRole } from '../../core/models/auth.model';
import { AuthService } from '../../core/services/auth.service';
import { ThemeService } from '../../core/services/theme.service';

interface NavItem {
  label: string;
  route: string;
  icon: string;
  roles: UserRole[];
}

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css',
})
export class Sidebar implements OnInit {
  @Input() mobileOpen = false;
  @Output() closeRequested = new EventEmitter<void>();

  readonly navItems: NavItem[] = [
    {
      label: 'Dashboard',
      route: '/dashboard',
      icon: 'M3 13h8V3H3v10zm0 8h8v-6H3v6zm10 0h8V11h-8v10zm0-18v6h8V3h-8z',
      roles: ['SuperAdmin', 'HR'],
    },
    {
      label: 'Employees',
      route: '/employees',
      icon: 'M16 11c1.66 0 2.99-1.34 2.99-3S17.66 5 16 5c-1.66 0-3 1.34-3 3s1.34 3 3 3zm-8 0c1.66 0 2.99-1.34 2.99-3S9.66 5 8 5C6.34 5 5 6.34 5 8s1.34 3 3 3zm0 2c-2.33 0-7 1.17-7 3.5V19h14v-2.5c0-2.33-4.67-3.5-7-3.5zm8 0c-.29 0-.62.02-.97.05 1.16.84 1.97 1.97 1.97 3.45V19h6v-2.5c0-2.33-4.67-3.5-7-3.5z',
      roles: ['SuperAdmin', 'HR'],
    },
    {
      label: 'Departments',
      route: '/departments',
      icon: 'M12 7V3H2v18h20V7H12zM6 19H4v-2h2v2zm0-4H4v-2h2v2zm0-4H4V9h2v2zm0-4H4V5h2v2zm4 12H8v-2h2v2zm0-4H8v-2h2v2zm0-4H8V9h2v2zm0-4H8V5h2v2zm10 12h-8v-2h2v-2h-2v-2h2v-2h-2V9h8v10zm-2-8h-2v2h2v-2zm0 4h-2v2h2v-2z',
      roles: ['SuperAdmin', 'HR'],
    },
    {
      label: 'HR Management',
      route: '/hr-accounts',
      icon: 'M12 1L3 5v6c0 5.55 3.84 10.74 9 12 5.16-1.26 9-6.45 9-12V5l-9-4zm0 10.99h7c-.53 4.12-3.28 7.79-7 8.94V12H5V6.3l7-3.11v8.8z',
      roles: ['SuperAdmin'],
    },
  ];

  constructor(
    private authService: AuthService,
    private router: Router,
    private themeService: ThemeService,
  ) {}

  ngOnInit(): void {
    if (this.authService.isLoggedIn() && !this.authService.getRole()) {
      this.authService.loadProfile().subscribe({
        error: () => this.logout(),
      });
    }
  }

  get visibleNavItems(): NavItem[] {
    const role = this.authService.getRole();

    if (!role) {
      return this.navItems.filter((item) => item.roles.includes('HR'));
    }

    return this.navItems.filter((item) => item.roles.includes(role));
  }

  get adminEmail(): string {
    return this.authService.getEmail() ?? 'Admin';
  }

  get fullName(): string {
    return (
      this.authService.getFullName() ??
      this.authService.getEmail() ??
      'Administrator'
    );
  }

  get roleLabel(): string {
    const role = this.authService.getRole();

    if (role === 'SuperAdmin') {
      return 'Super Admin';
    }

    if (role === 'HR') {
      return 'HR Manager';
    }

    return 'Administrator';
  }

  get initials(): string {
    const parts = this.fullName.trim().split(/\s+/);
    const first = parts[0]?.charAt(0) ?? 'A';
    const last =
      parts.length > 1 ? parts[parts.length - 1].charAt(0) : '';

    return `${first}${last}`.toUpperCase();
  }

  get isDark(): boolean {
    return this.themeService.isDark();
  }

  toggleTheme(): void {
    this.themeService.toggle();
  }

  closeMobileMenu(): void {
    this.closeRequested.emit();
  }

  logout(): void {
    this.closeMobileMenu();
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
