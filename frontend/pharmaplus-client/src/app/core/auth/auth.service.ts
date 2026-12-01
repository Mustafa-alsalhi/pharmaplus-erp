import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';

export interface AuthUser {
  userId: string;
  email: string;
  tenantId: string | null;
  branchId: string | null;
  roles: string[];
  permissions: string[];
}

export interface AuthResponse extends AuthUser {
  accessToken: string;
  expiresAtUtc: string;
  refreshToken: string;
}

const ACCESS_TOKEN_KEY = 'pharmaplus_access_token';
const REFRESH_TOKEN_KEY = 'pharmaplus_refresh_token';
const USER_KEY = 'pharmaplus_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly _user = signal<AuthUser | null>(this.loadStoredUser());
  private readonly _accessToken = signal<string | null>(localStorage.getItem(ACCESS_TOKEN_KEY));

  readonly currentUser = this._user.asReadonly();
  readonly accessToken = this._accessToken.asReadonly();
  readonly isAuthenticated = computed(() => !!this._accessToken() && !!this._user());

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${API_BASE_URL}/api/v1/auth/login`, { email, password })
      .pipe(tap(res => this.persistSession(res)));
  }

  logout(): void {
    const refreshToken = localStorage.getItem(REFRESH_TOKEN_KEY);
    if (refreshToken && this._accessToken()) {
      this.http.post(`${API_BASE_URL}/api/v1/auth/logout`, { refreshToken }).subscribe({ error: () => {} });
    }
    this.clearSession();
    void this.router.navigate(['/login']);
  }

  hasPermission(permission: string): boolean {
    const user = this._user();
    if (!user) return false;
    return user.roles.includes('PlatformSuperAdmin') || user.permissions.includes(permission);
  }

  private persistSession(res: AuthResponse): void {
    const user: AuthUser = {
      userId: res.userId,
      email: res.email,
      tenantId: res.tenantId,
      branchId: res.branchId,
      roles: res.roles,
      permissions: res.permissions
    };
    localStorage.setItem(ACCESS_TOKEN_KEY, res.accessToken);
    localStorage.setItem(REFRESH_TOKEN_KEY, res.refreshToken);
    localStorage.setItem(USER_KEY, JSON.stringify(user));
    this._accessToken.set(res.accessToken);
    this._user.set(user);
  }

  private clearSession(): void {
    localStorage.removeItem(ACCESS_TOKEN_KEY);
    localStorage.removeItem(REFRESH_TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._accessToken.set(null);
    this._user.set(null);
  }

  private loadStoredUser(): AuthUser | null {
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthUser;
    } catch {
      return null;
    }
  }
}

