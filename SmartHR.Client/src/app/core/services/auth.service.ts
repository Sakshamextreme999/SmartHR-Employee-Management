import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import {
  Observable,
  finalize,
  of,
  shareReplay,
  tap,
} from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthProfile,
  ChangePasswordRequest,
  ChangePasswordResponse,
  LoginRequest,
  LoginResponse,
  UserRole,
} from '../models/auth.model';

const TOKEN_KEY = 'smarthr_token';
const EMAIL_KEY = 'smarthr_email';
const ROLE_KEY = 'smarthr_role';
const NAME_KEY = 'smarthr_name';
const ADMIN_ID_KEY = 'smarthr_admin_id';
const MUST_CHANGE_KEY = 'smarthr_must_change_password';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = environment.apiUrl;
  private profileRequest?: Observable<AuthProfile>;

  constructor(private http: HttpClient) {}

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${this.apiUrl}/api/Auth/login`, request)
      .pipe(
        tap((response) => {
          sessionStorage.setItem(TOKEN_KEY, response.token);
          sessionStorage.setItem(EMAIL_KEY, response.email);
          sessionStorage.setItem(ROLE_KEY, response.role);
          sessionStorage.setItem(NAME_KEY, response.fullName);
          sessionStorage.setItem(
            ADMIN_ID_KEY,
            response.adminId.toString(),
          );
          sessionStorage.setItem(
            MUST_CHANGE_KEY,
            response.mustChangePassword ? 'true' : 'false',
          );
        }),
      );
  }

  changePassword(
    request: ChangePasswordRequest,
  ): Observable<ChangePasswordResponse> {
    return this.http
      .post<ChangePasswordResponse>(
        `${this.apiUrl}/api/Auth/change-password`,
        request,
      )
      .pipe(
        tap((response) => {
          // The server revokes the old token and issues a fresh one; the
          // mandatory-password flag is cleared once the change succeeds.
          sessionStorage.setItem(TOKEN_KEY, response.token);
          sessionStorage.setItem(MUST_CHANGE_KEY, 'false');
        }),
      );
  }

  loadProfile(force = false): Observable<AuthProfile> {
    const cached = this.getStoredProfile();

    if (!force && cached) {
      return of(cached);
    }

    if (!this.profileRequest) {
      this.profileRequest = this.http
        .get<AuthProfile>(`${this.apiUrl}/api/Auth/me`)
        .pipe(
          tap((profile) => this.storeProfile(profile)),
          finalize(() => {
            this.profileRequest = undefined;
          }),
          shareReplay({ bufferSize: 1, refCount: true }),
        );
    }

    return this.profileRequest;
  }

  logout(): void {
    sessionStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(EMAIL_KEY);
    sessionStorage.removeItem(ROLE_KEY);
    sessionStorage.removeItem(NAME_KEY);
    sessionStorage.removeItem(ADMIN_ID_KEY);
    sessionStorage.removeItem(MUST_CHANGE_KEY);
  }

  getToken(): string | null {
    return sessionStorage.getItem(TOKEN_KEY);
  }

  getEmail(): string | null {
    return sessionStorage.getItem(EMAIL_KEY);
  }

  getFullName(): string | null {
    return sessionStorage.getItem(NAME_KEY);
  }

  getAdminId(): number | null {
    const value = sessionStorage.getItem(ADMIN_ID_KEY);

    if (!value) {
      return null;
    }

    const parsed = Number(value);
    return Number.isInteger(parsed) ? parsed : null;
  }

  getRole(): UserRole | null {
    const role = sessionStorage.getItem(ROLE_KEY);

    return role === 'SuperAdmin' || role === 'HR' ? role : null;
  }

  isSuperAdmin(): boolean {
    return this.getRole() === 'SuperAdmin';
  }

  isHr(): boolean {
    return this.getRole() === 'HR';
  }

  isLoggedIn(): boolean {
    return !!this.getToken();
  }

  /** True while the account must change its temporary password. */
  needsPasswordChange(): boolean {
    return sessionStorage.getItem(MUST_CHANGE_KEY) === 'true';
  }

  setNeedsPasswordChange(value: boolean): void {
    sessionStorage.setItem(MUST_CHANGE_KEY, value ? 'true' : 'false');
  }

  private storeProfile(profile: AuthProfile): void {
    sessionStorage.setItem(EMAIL_KEY, profile.email);
    sessionStorage.setItem(ROLE_KEY, profile.role);
    sessionStorage.setItem(NAME_KEY, profile.fullName);
    sessionStorage.setItem(
      ADMIN_ID_KEY,
      profile.adminId.toString(),
    );
    sessionStorage.setItem(
      MUST_CHANGE_KEY,
      profile.mustChangePassword ? 'true' : 'false',
    );
  }

  private getStoredProfile(): AuthProfile | null {
    const email = this.getEmail();
    const role = this.getRole();
    const adminId = this.getAdminId();

    if (!this.isLoggedIn() || !email || !role || adminId === null) {
      return null;
    }

    return {
      adminId,
      email,
      role,
      fullName: this.getFullName() ?? email,
      isActive: true,
      mustChangePassword: this.needsPasswordChange(),
    };
  }
}
