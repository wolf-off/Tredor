export interface PendingResponse {
  id: number;
  subjectId: number;
  subjectName: string;
  studentName: string | null;
  preview: string;
  errorStatus: string;
  receivedAt: string;
  hasStudent: boolean;
}

export interface PendingSubjectGroup {
  subjectId: number;
  subjectName: string;
  responses: PendingResponse[];
}

export interface ArtifactDto {
  id: number;
  requiredBlockName: string;
  type: 'text' | 'chart' | 'code';
  source?: string | null;
  textContent?: string | null;
  attachmentName?: string | null;
  zipName?: string | null;
  zipInnerPath?: string | null;
  repoUrl?: string | null;
  repoFilePath?: string | null;
  commitRef?: string | null;
  language?: string | null;
  parseStatus: string;
  parseError?: string | null;
}

export interface ResponseKeyField {
  id: number;
  name: string;
  value: string | null;
}

export interface ResponseDetail {
  id: number;
  studentName: string | null;
  studentEmail: string | null;
  emailSubject: string;
  receivedAt: string;
  remarks?: string | null;
  agentRemarks?: string | null;
  notes?: string | null;
  errorStatus: string;
  parseError?: string | null;
  formationError?: string | null;
  sendingError?: string | null;
  sendStatus: string;
  workId: number;
  subjectId: number;
  workTitle: string;
  keyFields: ResponseKeyField[];
  artifacts: ArtifactDto[];
}

export interface ReplyUpsert {
  remarks: string;
  notes?: string | null;
}

export interface EmailAttachment {
  fileName: string;
  contentType: string;
  size: number;
}

export interface ResponseEmail {
  text: string;
  attachments: EmailAttachment[];
}

export interface ProcessResult {
  agentRemarks: string;
}
