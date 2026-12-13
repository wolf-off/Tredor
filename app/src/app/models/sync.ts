export interface SyncWork {
  id: number;
  title: string;
  emailSubjectKeyword: string;
}

export interface SyncSubject {
  id: number;
  name: string;
  folder: string | null;
  works: SyncWork[];
}

export interface SyncStatus {
  running: boolean;
  startedAt: string | null;
  finishedAt: string | null;
  createdCount: number;
  notCreatedCount: number;
  error: string | null;
}
