import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  AttendanceDay,
  AttendanceImportResult,
  AttendanceTable,
  SaveAttendanceDay
} from '../models/attendance';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class AttendanceService {
  private readonly http = inject(HttpClient);

  getTable(subjectId: number): Observable<AttendanceTable> {
    return this.http.get<AttendanceTable>(`${BASE}/subjects/${subjectId}/attendance`);
  }

  addDay(subjectId: number, data: SaveAttendanceDay): Observable<AttendanceDay> {
    return this.http.post<AttendanceDay>(`${BASE}/subjects/${subjectId}/attendance/days`, data);
  }

  updateDay(subjectId: number, dayId: number, data: SaveAttendanceDay): Observable<void> {
    return this.http.put<void>(`${BASE}/subjects/${subjectId}/attendance/days/${dayId}`, data);
  }

  deleteDay(subjectId: number, dayId: number): Observable<void> {
    return this.http.delete<void>(`${BASE}/subjects/${subjectId}/attendance/days/${dayId}`);
  }

  setRecord(subjectId: number, dayId: number, studentId: number, present: boolean): Observable<void> {
    return this.http.put<void>(`${BASE}/subjects/${subjectId}/attendance/days/${dayId}/records/${studentId}`, { present });
  }

  importAttendance(subjectId: number, text: string, day: string | null, photoBase64: string | null): Observable<AttendanceImportResult> {
    return this.http.post<AttendanceImportResult>(`${BASE}/subjects/${subjectId}/attendance/import`, { text, day, photoBase64 });
  }

  recognize(subjectId: number, photoBase64: string): Observable<{ lines: string[] }> {
    return this.http.post<{ lines: string[] }>(`${BASE}/subjects/${subjectId}/attendance/recognize`, { photoBase64 });
  }
}
