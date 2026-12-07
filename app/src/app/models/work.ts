export type WorkType = 'homework' | 'lab';

export interface WorkItem {
  id: number;
  subjectId: number;
  type: WorkType;
  title: string;
  statement: string;
  howToCheck: string;
  dueAt: string;
  emailSubjectKeyword: string;
  description?: string | null;
  createdAt: string;
}

export interface WorkUpsert {
  type: WorkType;
  title: string;
  statement: string;
  howToCheck: string;
  dueAt: string;
  emailSubjectKeyword: string;
  description?: string | null;
}
