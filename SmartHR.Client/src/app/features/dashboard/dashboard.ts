import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { EmployeeService } from '../../core/services/employee.service';
import { DepartmentService } from '../../core/services/department.service';
import { Employee } from '../../core/models/employee.model';
import { Department } from '../../core/models/department.model';

@Component({
  selector: 'app-dashboard',
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  loading = signal(true);
  error = signal('');

  totalEmployees = signal(0);
  totalDepartments = signal(0);
  activeEmployees = signal(0);
  inactiveEmployees = signal(0);

  recentEmployees = signal<Employee[]>([]);
  departments = signal<Department[]>([]);

  constructor(
    private employeeService: EmployeeService,
    private departmentService: DepartmentService,
  ) {}

  ngOnInit(): void {
    this.loadData();
  }

  private loadData(): void {
    this.loading.set(true);
    this.error.set('');

    forkJoin({
      employees: this.employeeService.getAll(),
      departments: this.departmentService.getAll(),
    }).subscribe({
      next: ({ employees, departments }) => {
        this.totalEmployees.set(employees.length);
        this.totalDepartments.set(departments.length);
        this.activeEmployees.set(
          employees.filter((e) => e.status === 'Active').length,
        );
        this.inactiveEmployees.set(
          employees.filter((e) => e.status !== 'Active').length,
        );
        this.recentEmployees.set(employees.slice(-5).reverse());
        this.departments.set(departments);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Failed to load dashboard data. Please try again.');
        this.loading.set(false);
      },
    });
  }

  getDepartmentName(id: number): string {
    return (
      this.departments().find((d) => d.departmentId === id)?.departmentName ?? '—'
    );
  }

  refresh(): void {
    this.loadData();
  }
}
