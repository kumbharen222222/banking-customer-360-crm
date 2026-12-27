export interface Employee {
  id: string;
  employeeCode: string;
  fullName: string;
  email: string;
  role: 'Admin' | 'RelationshipManager' | 'SupportAgent' | 'OperationsOfficer';
  isActive: boolean;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresIn: number;
  employee: Employee;
}
