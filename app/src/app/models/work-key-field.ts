export interface WorkKeyFieldItem {
  id: number;
  name: string;
  description?: string | null;
  sortOrder: number;
}

export interface WorkKeyFieldUpsert {
  name: string;
  description?: string | null;
  sortOrder: number;
}
