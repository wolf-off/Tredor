export interface SubjectItem {
  id: number;
  name: string;
  code?: string | null;
  description?: string | null;
  createdAt: string;
}

export interface SubjectUpsert {
  name: string;
  code?: string | null;
  description?: string | null;
}
