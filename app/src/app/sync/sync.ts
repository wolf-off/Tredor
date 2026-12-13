import { Component, inject, OnInit } from '@angular/core';
import { DatePipe } from '@angular/common';
import { SyncService } from '../services/sync.service';
import { SyncSubject } from '../models/sync';

@Component({
  selector: 'app-sync',
  imports: [DatePipe],
  templateUrl: './sync.html',
  styleUrl: './sync.css'
})
export class SyncPage implements OnInit {
  readonly sync = inject(SyncService);

  tree: SyncSubject[] = [];
  loading = true;
  error: string | null = null;

  ngOnInit(): void {
    this.sync.refresh();
    this.sync.getTree().subscribe({
      next: (tree) => {
        this.tree = tree;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось загрузить дерево синхронизации';
        this.loading = false;
      }
    });
  }

  start(): void {
    this.error = null;
    this.sync.start().subscribe({
      next: () => this.sync.refresh(),
      error: (err) => {
        this.error = err?.error?.message ?? err?.message ?? 'Не удалось запустить синхронизацию';
      }
    });
  }
}
