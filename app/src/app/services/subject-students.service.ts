import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Student, SubjectStudent, EnrollStudent, StudentUpsert, ImportResult } from '../models/student';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class SubjectStudentsService {
  private readonly http = inject(HttpClient);

  getStudents(subjectId: number): Observable<SubjectStudent[]> {
    return this.http.get<SubjectStudent[]>(`${BASE}/subjects/${subjectId}/students`);
  }

  getStudent(studentId: number): Observable<Student> {
    return this.http.get<Student>(`${BASE}/students/${studentId}`);
  }

  enroll(subjectId: number, data: EnrollStudent): Observable<SubjectStudent> {
    return this.http.post<SubjectStudent>(`${BASE}/subjects/${subjectId}/students`, data);
  }

  importStudents(subjectId: number, text: string): Observable<ImportResult> {
    return this.http.post<ImportResult>(`${BASE}/subjects/${subjectId}/students/import`, { text });
  }

  updateStudent(studentId: number, data: StudentUpsert): Observable<void> {
    return this.http.put<void>(`${BASE}/students/${studentId}`, data);
  }

  unenroll(subjectId: number, studentId: number): Observable<void> {
    return this.http.delete<void>(`${BASE}/subjects/${subjectId}/students/${studentId}`);
  }
}
