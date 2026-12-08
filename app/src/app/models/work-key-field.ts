export interface WorkKeyFieldItem {
  id: number;
  name: string;
  description?: string | null;
}

export interface WorkKeyFieldListItem extends WorkKeyFieldItem {
  assignedStudents: number;
  totalStudents: number;
}

export interface WorkKeyFieldUpsert {
  name: string;
  description?: string | null;
}
