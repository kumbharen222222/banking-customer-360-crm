import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { BankingApiService } from '../../../core/services/banking-api.service';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  standalone: true,
  selector: 'app-employees-placeholder',
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './employees-placeholder.html',
  styleUrl: './employees-placeholder.scss'
})
export class EmployeesPlaceholder {
  private readonly api = inject(BankingApiService);
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  readonly employees = signal<any[]>([]);
  readonly error = signal('');
  readonly toast = signal('');
  readonly showForm = signal(false);
  readonly editingId = signal<string | null>(null);
  readonly saving = signal(false);
  search = '';
  role = '';
  isActive = '';
  readonly form = this.fb.nonNullable.group({
    employeeCode: ['', [Validators.required, Validators.maxLength(30)]],
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    password: ['', [Validators.minLength(12), Validators.maxLength(256)]],
    role: ['SupportAgent', Validators.required]
  });
  constructor() {
    this.load();
  }
  load() {
    this.api.employees().subscribe({
      next: value => this.employees.set(value.items ?? value.data ?? []),
      error: () => this.error.set('Unable to load employees.')
    });
  }
  openCreate() {
    this.editingId.set(null);
    this.form.reset({ employeeCode: '', fullName: '', email: '', password: '', role: 'SupportAgent' });
    this.form.controls.password.setValidators([Validators.required, Validators.minLength(12), Validators.maxLength(256)]);
    this.form.controls.password.updateValueAndValidity();
    this.showForm.set(true);
  }
  openEdit(employee: any) {
    this.editingId.set(employee.id);
    this.form.reset({ employeeCode: employee.employeeCode, fullName: employee.fullName, email: employee.email, password: '', role: employee.role });
    this.form.controls.password.clearValidators();
    this.form.controls.password.updateValueAndValidity();
    this.showForm.set(true);
  }
  submit() {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    this.saving.set(true);
    const payload = this.form.getRawValue();
    const request = this.editingId()
      ? this.api.updateEmployee(this.editingId()!, { employeeCode: payload.employeeCode, fullName: payload.fullName, email: payload.email })
      : this.api.createEmployee(payload);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.showForm.set(false);
        this.toast.set(this.editingId() ? 'Employee updated.' : 'Employee created.');
        this.editingId.set(null);
        this.load();
      },
      error: (error) => { this.saving.set(false); this.error.set(error?.error?.title || 'Unable to save employee.'); }
    });
  }
  changeRole(employee: any, role: string) {
    if (employee.id === this.auth.employee()?.id && role !== 'Admin') {
      this.error.set('The current administrator cannot self-demote.');
      return;
    }
    this.api.updateEmployeeRole(employee.id, role).subscribe({
      next: () => { this.toast.set('Employee role updated.'); this.load(); },
      error: (error) => this.error.set(error?.error?.title || 'Unable to change employee role.')
    });
  }
  changeStatus(employee: any) {
    if (employee.id === this.auth.employee()?.id && employee.isActive) {
      this.error.set('The current administrator cannot self-deactivate.');
      return;
    }
    if (!confirm(`Change ${employee.fullName} to ${employee.isActive ? 'Inactive' : 'Active'}?`)) return;
    this.api.updateEmployeeStatus(employee.id, !employee.isActive).subscribe({
      next: () => { this.toast.set('Employee status updated.'); this.load(); },
      error: (error) => this.error.set(error?.error?.title || 'Unable to change employee status.')
    });
  }
}
