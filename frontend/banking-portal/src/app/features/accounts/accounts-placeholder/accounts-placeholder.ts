import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { BankingApiService } from '../../../core/services/banking-api.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-accounts-placeholder',
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './accounts-placeholder.html',
  styleUrl: './accounts-placeholder.scss',
})
export class AccountsPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  customerId = '';
  readonly accounts = signal<any[]>([]);
  readonly transactions = signal<any[]>([]);
  readonly customers = signal<any[]>([]);
  readonly error = signal('');
  readonly toast = signal('');
  readonly showCreate = signal(false);
  readonly saving = signal(false);
  readonly form = this.fb.nonNullable.group({
    customerId: ['', Validators.required],
    accountType: ['Savings', Validators.required],
    branchName: ['Nagpur Main', Validators.required],
    ifscCode: ['HCLB0000123', Validators.required],
    initialBalance: [0, [Validators.required, Validators.min(0)]],
    currency: ['INR', Validators.required]
  });
  selectedAccountId = '';
  constructor() { this.api.customers(1, 100).subscribe({ next: value => this.customers.set(value.items ?? []) }); }
  load() {
    if (!this.customerId) return;
    this.api.accountsByCustomer(this.customerId).subscribe({
      next: value => { this.accounts.set(value); this.error.set(''); },
      error: () => this.error.set('Unable to load accounts for this customer.')
    });
  }
  openCreate() {
    this.form.reset({ customerId: this.customerId || '', accountType: 'Savings', branchName: 'Nagpur Main', ifscCode: 'HCLB0000123', initialBalance: 0, currency: 'INR' });
    this.showCreate.set(true);
  }
  submitCreate() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    this.api.createAccount(this.form.getRawValue()).subscribe({
      next: value => {
        this.saving.set(false);
        this.showCreate.set(false);
        this.customerId = value.customerId;
        this.toast.set('Account created.');
        this.load();
      },
      error: (error) => { this.saving.set(false); this.error.set(error?.error?.title || error?.error?.detail || 'Unable to create account.'); }
    });
  }
  loadTransactions(accountId: string) {
    this.selectedAccountId = accountId;
    this.api.accountTransactions(accountId, { page: 1, pageSize: 20 }).subscribe({
      next: value => this.transactions.set(value.items ?? []),
      error: () => this.error.set('Unable to load transactions.')
    });
  }
}
