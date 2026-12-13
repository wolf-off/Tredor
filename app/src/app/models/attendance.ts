export interface AttendanceDay {
  id: number;
  day: string;
  hasPhoto: boolean;
}

export interface AttendanceStudent {
  studentId: number;
  fullName: string | null;
  email: string | null;
}

export interface AttendanceRecord {
  dayId: number;
  studentId: number;
  present: boolean;
}

export interface AttendanceTable {
  days: AttendanceDay[];
  students: AttendanceStudent[];
  records: AttendanceRecord[];
}

export interface AttendanceRecordInput {
  studentId: number;
  present: boolean;
}

export interface SaveAttendanceDay {
  day: string | null;
  records: AttendanceRecordInput[];
}

export interface AttendanceImportResult {
  dayId: number;
  day: string;
  present: number;
  absent: number;
  errors: string[];
}
