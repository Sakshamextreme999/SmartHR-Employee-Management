import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  OnboardingSummary,
  OnboardingTaskCreate,
} from '../models/onboarding-task.model';

@Injectable({ providedIn: 'root' })
export class OnboardingService {
  constructor(private http: HttpClient) {}

  private baseUrl(employeeId: number): string {
    return `${environment.apiUrl}/api/employees/${employeeId}/onboarding`;
  }

  getForEmployee(employeeId: number): Observable<OnboardingSummary> {
    return this.http.get<OnboardingSummary>(this.baseUrl(employeeId));
  }

  create(
    employeeId: number,
    task: OnboardingTaskCreate,
  ): Observable<OnboardingSummary> {
    return this.http.post<OnboardingSummary>(
      this.baseUrl(employeeId),
      task,
    );
  }

  update(
    employeeId: number,
    taskId: number,
    task: OnboardingTaskCreate,
  ): Observable<OnboardingSummary> {
    return this.http.put<OnboardingSummary>(
      `${this.baseUrl(employeeId)}/${taskId}`,
      task,
    );
  }

  delete(employeeId: number, taskId: number): Observable<OnboardingSummary> {
    return this.http.delete<OnboardingSummary>(
      `${this.baseUrl(employeeId)}/${taskId}`,
    );
  }

  setVerified(
    employeeId: number,
    taskId: number,
    isVerified: boolean,
  ): Observable<OnboardingSummary> {
    return this.http.put<OnboardingSummary>(
      `${this.baseUrl(employeeId)}/${taskId}/verify`,
      { isVerified },
    );
  }
}
