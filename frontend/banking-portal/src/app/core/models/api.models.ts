export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CustomerSummary {
  totalCustomers: number;
  activeCustomers: number;
  inactiveCustomers: number;
}

export interface Customer {
  id: string;
  customerNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  status: 'Active' | 'Inactive';
  dateOfBirth?: string;
  primaryAddress?: unknown;
  currentRelationshipManagerId?: string;
}

export interface Account {
  accountId: string;
  customerId: string;
  accountNumber: string;
  maskedAccountNumber: string;
  accountType: string;
  branchName: string;
  ifscCode: string;
  balance: number;
  currency: string;
  status: string;
  openedDate: string;
}
