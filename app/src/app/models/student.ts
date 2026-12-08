export interface Student {
  id: number;
  fullName: string | null;
  email: string | null;
  externalId?: string | null;
  createdAt: string;
}

export interface SubjectStudent {
  enrollmentId: number;
  studentId: number;
  fullName: string | null;
  email: string | null;
  externalId?: string | null;
  enrolledAt: string;
}

export interface EnrollStudent {
  fullName?: string | null;
  email?: string | null;
  externalId?: string | null;
  enrolledAt?: string | null;
}

export interface StudentUpsert {
  fullName?: string | null;
  email?: string | null;
  externalId?: string | null;
}

export interface ImportResult {
  imported: number;
  errors: string[];
}
