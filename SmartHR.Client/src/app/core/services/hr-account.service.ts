import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  HrAccount,
  HrAccountCreate,
  HrAccountCreated,
  HrAccountUpdate,
  HrPasswordResetResult,
} from '../models/hr-account.model';

@Injectable({ providedIn: 'root' })
export class HrAccountService {
  private readonly baseUrl = `${environment.apiUrl}/api/HrAccounts`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<HrAccount[]> {
    return this.http.get<HrAccount[]>(this.baseUrl);
  }

  getById(id: number): Observable<HrAccount> {
    return this.http.get<HrAccount>(`${this.baseUrl}/${id}`);
  }

  create(account: HrAccountCreate): Observable<HrAccountCreated> {
    return this.http.post<HrAccountCreated>(this.baseUrl, account);
  }

  update(id: number, account: HrAccountUpdate): Observable<HrAccount> {
    return this.http.put<HrAccount>(`${this.baseUrl}/${id}`, account);
  }

  setStatus(
    id: number,
    isActive: boolean,
    reassignToHrAdminId?: number | null,
  ): Observable<HrAccount> {
    return this.http.put<HrAccount>(`${this.baseUrl}/${id}/status`, {
      isActive,
      reassignToHrAdminId: reassignToHrAdminId ?? null,
    });
  }

  resetPassword(
    id: number,
    newPassword?: string | null,
  ): Observable<HrPasswordResetResult> {
    return this.http.post<HrPasswordResetResult>(
      `${this.baseUrl}/${id}/reset-password`,
      { newPassword: newPassword ?? null },
    );
  }
}