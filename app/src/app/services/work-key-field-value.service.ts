import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { KeyFieldValueMatrix, StudentKeyFieldValues, KeyFieldValueInput } from '../models/work-key-field-value';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class WorkKeyFieldValueService {
  private readonly http = inject(HttpClient);

  getMatrix(workId: number): Observable<KeyFieldValueMatrix> {
    return this.http.get<KeyFieldValueMatrix>(`${BASE}/works/${workId}/key-field-values`);
  }

  getForStudent(workId: number, studentId: number): Observable<StudentKeyFieldValues> {
    return this.http.get<StudentKeyFieldValues>(`${BASE}/works/${workId}/students/${studentId}/key-field-values`);
  }

  saveForStudent(workId: number, studentId: number, values: KeyFieldValueInput[]): Observable<void> {
    return this.http.put<void>(`${BASE}/works/${workId}/students/${studentId}/key-field-values`, values);
  }

  importValues(workId: number, text: string): Observable<{ imported: number; errors: string[] }> {
    return this.http.post<{ imported: number; errors: string[] }>(`${BASE}/works/${workId}/key-field-values/import`, { text });
  }
}
