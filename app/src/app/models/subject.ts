export interface SubjectItem {
  id: number;
  name: string;
  folder?: string | null;
  sync?: boolean;
  description?: string | null;
  createdAt: string;
}

export interface SubjectUpsert {
  name: string;
  folder?: string | null;
  sync?: boolean;
  description?: string | null;
}
