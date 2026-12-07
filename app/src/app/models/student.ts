export interface Student {
  id: number;
  fullName: string;
  email: string;
  externalId?: string | null;
  createdAt: string;
}

export interface SubjectStudent {
  enrollmentId: number;
  studentId: number;
  fullName: string;
  email: string;
  externalId?: string | null;
  enrolledAt: string;
}

export interface EnrollStudent {
  fullName: string;
  email: string;
  externalId?: string | null;
  enrolledAt?: string | null;
}

export interface StudentUpsert {
  fullName: string;
  email: string;
  externalId?: string | null;
}
