import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { SyncStatus, SyncSubject } from '../models/sync';

const BASE = 'http://localhost:5180/api';

@Injectable({ providedIn: 'root' })
export class SyncService {
  private readonly http = inject(HttpClient);

  private pollTimer: ReturnType<typeof setInterval> | undefined;

  private readonly _running = signal(false);
  private readonly _status = signal<SyncStatus | null>(null);

  readonly running = this._running.asReadonly();
  readonly status = this._status.asReadonly();

  refresh(): void {
    this.getStatus().subscribe({
      next: (status) => {
        this._running.set(status.running);
        this._status.set(status);
        this.syncPolling(status.running);
      },
      error: () => {
        /* сервер недоступен — состояние не меняем */
      }
    });
  }

  getTree(): Observable<SyncSubject[]> {
    return this.http.get<SyncSubject[]>(`${BASE}/sync/tree`);
  }

  getStatus(): Observable<SyncStatus> {
    return this.http.get<SyncStatus>(`${BASE}/sync/status`);
  }

  start(): Observable<SyncStatus> {
    return this.http.post<SyncStatus>(`${BASE}/sync/start`, {}).pipe(
      tap((status) => {
        this._running.set(status.running);
        this._status.set(status);
        this.syncPolling(status.running);
      })
    );
  }

  private syncPolling(running: boolean): void {
    if (running) {
      if (!this.pollTimer) {
        this.pollTimer = setInterval(() => this.refresh(), 3000);
      }
    } else {
      this.stopPolling();
    }
  }

  private stopPolling(): void {
    if (this.pollTimer) {
      clearInterval(this.pollTimer);
      this.pollTimer = undefined;
    }
  }
}
