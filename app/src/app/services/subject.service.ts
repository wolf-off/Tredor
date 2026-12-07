import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { SubjectItem, SubjectUpsert } from '../models/subject';

const API_URL = 'http://localhost:5180/api/subjects';

@Injectable({ providedIn: 'root' })
export class SubjectService {
  private readonly http = inject(HttpClient);

  getAll(): Observable<SubjectItem[]> {
    return this.http.get<SubjectItem[]>(API_URL);
  }

  getById(id: number): Observable<SubjectItem> {
    return this.http.get<SubjectItem>(`${API_URL}/${id}`);
  }

  create(data: SubjectUpsert): Observable<SubjectItem> {
    return this.http.post<SubjectItem>(API_URL, data);
  }

  update(id: number, data: SubjectUpsert): Observable<void> {
    return this.http.put<void>(`${API_URL}/${id}`, data);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${API_URL}/${id}`);
  }
}
