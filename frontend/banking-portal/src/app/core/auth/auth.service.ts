import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Employee, LoginResponse } from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  readonly employee = signal<Employee | null>(this.readEmployee());
  readonly isAuthenticated = signal(!!sessionStorage.getItem('banking360.token'));

  login(email: string, password: string) {
    return this.http.post<LoginResponse>(`${environment.apiBaseUrl}/auth/login`, { email, password }).pipe(
      tap(response => {
        sessionStorage.setItem('banking360.token', response.accessToken);
        sessionStorage.setItem('banking360.employee', JSON.stringify(response.employee));
        this.employee.set(response.employee);
        this.isAuthenticated.set(true);
      })
    );
  }

  loadProfile() {
    return this.http.get<Employee>(`${environment.apiBaseUrl}/auth/me`).pipe(
      tap(employee => {
        sessionStorage.setItem('banking360.employee', JSON.stringify(employee));
        this.employee.set(employee);
        this.isAuthenticated.set(true);
      })
    );
  }

  changePassword(currentPassword: string, newPassword: string) {
    return this.http.post(`${environment.apiBaseUrl}/auth/change-password`, { currentPassword, newPassword });
  }

  logout() {
    sessionStorage.removeItem('banking360.token');
    sessionStorage.removeItem('banking360.employee');
    this.employee.set(null);
    this.isAuthenticated.set(false);
    void this.router.navigate(['/login']);
  }

  getToken() {
    return sessionStorage.getItem('banking360.token');
  }

  hasRole(roles: string[]) {
    const role = this.employee()?.role;
    return !!role && roles.includes(role);
  }

  private readEmployee(): Employee | null {
    const value = sessionStorage.getItem('banking360.employee');
    try {
      return value ? JSON.parse(value) as Employee : null;
    } catch {
      return null;
    }
  }
}
