import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BankingApiService } from '../../../core/services/banking-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-placeholder',
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard-placeholder.html',
  styleUrl: './dashboard-placeholder.scss',
})
export class DashboardPlaceholder {
  private readonly api = inject(BankingApiService);
  readonly summary = signal<any>(null);
  readonly error = signal('');
  readonly complaintSummary = signal<any>(null);
  readonly pendingCount = signal(0);
  readonly loading = signal(true);
  constructor() {
    this.api.loginSummary().subscribe({
      next: value => { this.summary.set(value); this.loading.set(false); },
      error: () => { this.error.set('Customer summary is unavailable.'); this.loading.set(false); }
    });
    this.api.complaintDashboard().subscribe({
      next: value => this.complaintSummary.set(value),
      error: () => undefined
    });
    this.api.pendingApprovals().subscribe({
      next: value => this.pendingCount.set(value.length),
      error: () => undefined
    });
  }
}
