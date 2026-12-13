import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { EmployeeService } from '../../core/services/employee.service';
import { DashboardService } from '../../core/services/dashboard.service';
import { AuthService } from '../../core/services/auth.service';
import { Employee } from '../../core/models/employee.model';
import {
  DashboardSummary,
  DepartmentStat,
  HrDistribution,
  OnboardingOverview,
} from '../../core/models/dashboard.model';

@Component({
  selector: 'app-dashboard',
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  loading = signal(true);
  error = signal('');

  summary = signal<DashboardSummary | null>(null);
  recentEmployees = signal<Employee[]>([]);

  isSuperAdmin = computed(() => this.authService.isSuperAdmin());

  totalEmployees = computed(() => this.summary()?.totalEmployees ?? 0);
  totalDepartments = computed(() => this.summary()?.totalDepartments ?? 0);
  activeEmployees = computed(() => this.summary()?.activeEmployees ?? 0);
  inactiveEmployees = computed(() => this.summary()?.inactiveEmployees ?? 0);

  departmentStats = computed<DepartmentStat[]>(
    () => this.summary()?.departments ?? [],
  );

  hrDistribution = computed<HrDistribution[]>(
    () => this.summary()?.hrDistribution ?? [],
  );

  onboarding = computed<OnboardingOverview | null>(
    () => this.summary()?.onboarding ?? null,
  );

  /** Percent of mandatory tasks verified across the visible scope. */
  mandatoryProgress = computed(() => {
    const stats = this.onboarding();

    if (!stats || stats.mandatoryTasks === 0) return 0;

    return Math.round(
      (stats.verifiedMandatoryTasks / stats.mandatoryTasks) * 100,
    );
  });

  constructor(
    private employeeService: EmployeeService,
    private dashboardService: DashboardService,
    private authService: AuthService,
  ) {}

  ngOnInit(): void {
    this.loadData();
  }

  private loadData(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      summary: this.dashboardService.getSummary(),
      // The recent list stays on the employees endpoint: HR receives only
      // their own employees there, SuperAdmin receives all.
      employees: this.employeeService.getAll(),
    }).subscribe({
      next: ({ summary, employees }) => {
        this.summary.set(summary);
        this.recentEmployees.set(
          [...employees].slice(-5).reverse(),
        );
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load dashboard data. Please try again.');
        this.loading.set(false);
      },
    });
  }

  barPercent(count: number): number {
    const total = this.totalEmployees();

    return total === 0 ? 0 : Math.round((count / total) * 100);
  }

  refresh(): void {
    this.loadData();
  }
}
