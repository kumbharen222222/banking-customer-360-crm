import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { signal } from '@angular/core';

@Component({
  selector: 'app-header',
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  readonly pageTitle = signal('Dashboard');
  readonly showProfile = signal(false);
  readonly showPassword = signal(false);
  readonly changingPassword = signal(false);
  readonly passwordError = signal('');
  readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(12)]]
  });
  constructor() {
    this.updateTitle(this.router.url);
    this.router.events.pipe(filter(event => event instanceof NavigationEnd)).subscribe(event => this.updateTitle(event.urlAfterRedirects));
  }
  changePassword() {
    this.showProfile.set(false);
    this.passwordForm.reset();
    this.passwordError.set('');
    this.showPassword.set(true);
  }
  submitPassword() {
    if (this.passwordForm.invalid) { this.passwordForm.markAllAsTouched(); return; }
    this.changingPassword.set(true);
    const value = this.passwordForm.getRawValue();
    this.auth.changePassword(value.currentPassword, value.newPassword).subscribe({
      next: () => { this.changingPassword.set(false); this.showPassword.set(false); },
      error: (error) => {
        this.changingPassword.set(false);
        this.passwordError.set(error?.error?.title || 'Unable to change password.');
      }
    });
  }
  private updateTitle(url: string) {
    const title = url.split('?')[0].split('/').filter(Boolean)[0] || 'dashboard';
    const labels: Record<string, string> = {
      dashboard: 'Dashboard', customers: 'Customers', accounts: 'Accounts', transactions: 'Transactions',
      complaints: 'Complaints', 'service-requests': 'Service Requests', communications: 'Communications', employees: 'Employee Management'
    };
    this.pageTitle.set(labels[title] || 'Banking360');
  }
}
